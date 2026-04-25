# Project Status MCP Server — Design Spec

**Date:** 2026-04-24
**Author:** Louis Lou (with Claude)
**Status:** Draft — pending approval

## 1. Goal

Add a **Model Context Protocol (MCP) server** to the existing Project Status Report system so external LLM agents — initially a Hermes-based agent on each user's machine — can **query, create, and update** status reports through structured tool calls. The MCP server reuses the existing Business layer and DTOs; it is **not** a separate data store and **not** a separate deployment artifact.

## 2. Scope

### In scope
- A new `/api/mcp` HTTP endpoint hosted **in-process** with `ProjectStatus.Web`, speaking MCP Streamable HTTP.
- Seven LLM-facing tools: `search_reports`, `get_report`, `create_report`, `update_report` (PATCH semantics), `change_report_status`, `list_options`, `whoami`.
- Per-user **API key** authentication (separate from the existing Azure AD path on `/api/external/reports`); roles `Reports.Read` / `Reports.Write` mirror the existing policy names.
- CLI commands to issue and revoke API keys.
- HTML ↔ Markdown round-trip for the `Summary` rich-text field, plus HTML sanitization on every write (closes the stored-XSS gap noted in the project README).
- Optimistic concurrency on `update_report` via `expectedUpdatedAt` (MCP-only — REST stays last-write-wins).
- Manager / `LastModifiedBy` derived from the API key owner on MCP writes (and from the Entra ID identity on `/api/external/reports` writes). The unauthenticated `/api/reports` keeps its existing placeholder for now — the Business layer change makes the right actor surface available the moment auth is added there.
- Per-key rate limiting and structured per-call audit logs.
- A kill switch (`Mcp:Enabled=false`) to disable the endpoint without redeploying.

### Out of scope
- Any change to `/api/reports` or `/api/external/reports` request/response shapes.
- A web UI for API key management (CLI is sufficient for now).
- Distributed tracing / OpenTelemetry / Prometheus metrics.
- Persisting LLM input / output transcripts to a database.
- Soft-delete or `delete_report` MCP tool (the user's stated requirements are query / create / update only; this matches the existing external API's "no DELETE" policy).
- A standalone MCP executable, Docker image, or systemd unit.

## 3. Deployment topology

```
[N user machines]                 [Web server]                     [DB server]
┌──────────────┐                  ┌──────────────────────────┐     ┌──────────┐
│ Hermes agent │                  │ ProjectStatus.Web        │     │ SQLite   │
│              │   HTTPS          │  ├─ /api/reports         │     │ (→ SQL   │
│  MCP client  │ ───────────────▶ │  ├─ /api/external/reports│ EF  │  Server) │
│              │  Bearer api-key  │  └─ /api/mcp  (NEW)      │ ──▶ │          │
└──────────────┘                  │      ↓ in-process        │     │          │
                                  │     IReportService       │     │          │
                                  └──────────────────────────┘     └──────────┘
```

- Hermes agents on user machines connect via MCP-over-HTTPS.
- MCP server is **co-located with the Web app in a single .NET process** on the Web server. It calls `IReportService` directly — no internal HTTP self-call.
- The DB server is reached via EF Core; future migration to SQL Server is a connection-string change and does not affect MCP.

## 4. Authentication

### 4.1 Why API keys instead of Azure AD

Hermes' MCP client supports static `Authorization` headers and OAuth 2.1 authorization-code + PKCE flows, but **does not** natively support OAuth 2.0 client_credentials. Working around that (per-machine token-refresher scripts or an internal proxy) is operationally heavy. With N users on N machines, a per-user API key is also a better fit semantically: it gives per-user audit (who created/modified which report) which a shared service-principal cannot.

The existing `/api/external/reports` Azure AD path stays untouched for true machine-to-machine integrations.

### 4.2 Key format

```
ps_live_<32 char base32>           e.g.  ps_live_a7f2k9pq8m4xb3n6q5w8r3t9y2u4i7o1
└─prefix─┘└────entropy────┘
```

- ~160 bits of entropy.
- Prefix `ps_live_` is grep-friendly and unmistakable.
- Issued once, returned in plaintext to the admin once, **never stored** in plaintext server-side.

### 4.3 Storage

Add `ApiKey` entity in `ProjectStatus.Data/Entities/`:

```csharp
public class ApiKey
{
    public int Id { get; set; }
    public string KeyHash { get; set; }       // SHA-256(raw key), hex, unique index
    public string Prefix { get; set; }        // first 16 chars of plaintext (e.g. "ps_live_a7f2k9pq"), for UI/log correlation — the 8-char `ps_live_` static prefix alone wouldn't identify a key
    public string OwnerName { get; set; }     // also used as Manager / LastModifiedBy on writes
    public string Roles { get; set; }         // CSV: "Reports.Read,Reports.Write"
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }
}
```

EF migration adds the `ApiKeys` table with a unique index on `KeyHash`.

### 4.4 Issuing and revoking

CLI sub-commands wired into `ProjectStatus.Web`:

```bash
# issue
dotnet run --project src/ProjectStatus.Web -- issue-key \
    --owner "张三" --roles "Reports.Read,Reports.Write"
# → prints the plaintext key once

# revoke
dotnet run --project src/ProjectStatus.Web -- revoke-key --prefix ps_live_a7f2k9pq
```

These are out-of-band admin operations. No web UI in this phase.

### 4.5 Authentication handler

`ApiKeyAuthenticationHandler : AuthenticationHandler<ApiKeyAuthenticationOptions>` registered as scheme `ApiKey`:

1. Read `Authorization: Bearer <key>` header (fall back to `X-Api-Key` for clients that disallow `Authorization`).
2. Compute SHA-256 hex of the raw key.
3. Look up `ApiKeys` row; require `RevokedAt IS NULL`.
4. On success, build `ClaimsPrincipal` with `Name=OwnerName` and one `Role` claim per CSV entry.
5. Asynchronously update `LastUsedAt` (rate-limited to once per minute per key to avoid write amplification).

A 30-second `IMemoryCache` caches positive results — revocation takes effect within 30 seconds. Key comparison uses constant-time comparison to defend against timing attacks.

### 4.6 Authorization policies

```csharp
options.AddPolicy("mcp.read",  p => p.RequireRole("Reports.Read", "Reports.Write"));
options.AddPolicy("mcp.write", p => p.RequireRole("Reports.Write"));
```

Read tools (`search_reports`, `get_report`, `list_options`, `whoami`) require `mcp.read`. Write tools (`create_report`, `update_report`, `change_report_status`) require `mcp.write`.

### 4.7 Rate limiting

Using the built-in .NET `RateLimiter` middleware (no new NuGet dependency):

- Write operations: **30 / minute per key**.
- Read operations: **120 / minute per key**.
- Per-IP backstop: **1000 / minute**.
- Triggered limit returns HTTP 429 with `Retry-After`. Hermes does **not** auto-retry 429 — the LLM observes a `RateLimited` tool error and naturally backs off.

## 5. Tool surface

### 5.1 search_reports (read)

```jsonc
// input
{
  "q":         "string?",   // free-text on Title/ProjectName/Code
  "manager":   "string?",   // value from list_options.managers
  "week":      "string?",   // e.g. "2026 16 (2026-04-12 - 2026-04-18)"
  "status":    "string?",   // e.g. "Draft", "PendingProjectManagerReview"
  "reviewer":  "string?",
  "area":      "string?",
  "page":      "int = 1",
  "pageSize":  "int = 10"   // server clamps to [1, 50]
}
// output
{
  "items":    [ McpReportSummary ],   // compact card; no Summary, no children
  "total":    123,
  "page":     1,
  "pageSize": 10
}
```

`McpReportSummary` fields: `code`, `title`, `projectName`, `manager`, `status`, `week`, `updatedAt`.

### 5.2 get_report (read)

```jsonc
{ "code": "RPT-2087" }
// → McpReport (full DTO; Summary already converted to Markdown; all children populated)
```

### 5.3 create_report (write)

```jsonc
// input — `manager` is intentionally absent; server fills it from API key owner.
{
  "title":            "string",     // required
  "projectName":      "string",     // required
  "week":             "string",     // required, must be in list_options.weeks
  "status":           "string?",    // default "Draft"
  "summaryMarkdown":  "string?",    // optional Markdown
  "children":         { ... }?      // optional; omitted ⇒ empty
}
// → McpReport (full DTO of the new report)
```

### 5.4 update_report (write, PATCH semantics)

```jsonc
{
  "code":              "RPT-2087",
  "expectedUpdatedAt": "2026-04-24T10:15:30Z",   // required — drives optimistic concurrency
  "patch": {
    "title?":           "string",
    "projectName?":     "string",
    "week?":            "string",
    "reviewer?":        "string",
    "area?":            "string",
    "summaryMarkdown?": "string",
    "children?":        { ... }      // entire children block replaced (matches REST PUT semantics)
  }
}
// → McpReport (post-update)
```

`null` means "field not provided — leave alone". The schema does not currently need an "explicit clear" tri-state; if that need arises later, a wrapper type can be introduced. `manager` is rejected by schema (LLM cannot impersonate).

On stale `expectedUpdatedAt` the call returns a `ConcurrencyConflict` error whose `details.currentReport` carries the latest full DTO so the LLM can merge and retry without an extra `get_report` round-trip (see §7).

### 5.5 change_report_status (write)

```jsonc
{ "code": "RPT-2087", "newStatus": "PendingProjectManagerReview" }
// → McpReport
```

The tool schema enumerates **all** valid status values; the **business layer** enforces which transitions are legal from the current state and returns `InvalidStatusTransition` otherwise.

### 5.6 list_options (read)

```jsonc
// input: {}
// output
{
  "managers":  [...],
  "weeks":     [...],
  "statuses":  ["Draft", "PendingTeamMemberSubmission", "PendingProjectManagerReview", "Approved"],
  "reviewers": [...],
  "areas":     [...]
}
```

Cached server-side for **60 seconds** via `IMemoryCache`.

### 5.7 whoami (read)

```jsonc
// input: {}
// output
{ "owner": "张三", "roles": ["Reports.Read", "Reports.Write"] }
```

Cheap, useful for LLM self-orientation and operator debugging. Zero implementation cost.

### 5.8 Tool descriptions

Each tool's `[Description("...")]` in the C# attribute states purpose, required fields, default values, the relationship to other tools (e.g. `update_report` reminds the LLM to call `get_report` first to obtain `expectedUpdatedAt`), and likely error scenarios. Description quality directly drives LLM tool-selection accuracy and is the single highest-leverage piece of polish in the implementation phase.

## 6. Data flow

### 6.1 Read path

```
HTTP /api/mcp
  → MCP dispatcher (ModelContextProtocol.AspNetCore)
    → ReportTools.GetReportAsync(code)
      → IReportService.GetByCodeAsync(code)         // existing service, unchanged
      → HtmlMarkdownConverter.HtmlToMarkdown(dto.Summary)
    → McpReport (Summary now Markdown)
```

`search_reports` skips the converter — `McpReportSummary` does not include `Summary`.

### 6.2 Write path (create / update)

```
McpReportCreateInput (Markdown summary)
  → Markdig: Markdown → HTML
  → HtmlSanitizer: whitelist clean
       (allow p / h1-h6 / ul / ol / li / strong / em / a / code / pre / br / span;
        forbid script / iframe / style / on*; img only with https://)
  → IReportService.CreateAsync(dto, actor: caller, ct)
       (Business layer change: add a non-default `actor` parameter on Create / Update / Patch.
        Per call surface:
          - MCP path → User.Identity.Name from the ApiKey scheme (the API key owner).
          - /api/external/reports → User.Identity.Name from the Entra ID identity.
          - /api/reports (no auth) → the existing "Louis Lou" placeholder, until auth is added.
        This makes the actor wiring complete the moment a principal is available, without
        widening scope to add auth on /api/reports in this change.)
  → returns full ReportDto
  → HtmlMarkdownConverter: Summary HTML → Markdown
  → McpReport
```

The double layer (Markdig with `DisableHtml` + HtmlSanitizer) means even a malicious Markdown payload that smuggles raw HTML cannot land unsanitized HTML in the database.

### 6.3 Update path (PATCH + optimistic concurrency)

A new method on `IReportService`:

```csharp
Task<ReportDto> PatchAsync(
    string code,
    ReportPatchDto patch,
    DateTimeOffset expectedUpdatedAt,
    string actor,
    CancellationToken ct);
```

Behaviour:

1. Load entity with children. If missing → `NotFoundException`.
2. Compare `entity.UpdatedAt` to `expectedUpdatedAt`, both truncated to whole seconds (avoids precision mismatch between SQLite and SQL Server). On mismatch → `ConcurrencyConflictException(currentEntity)`.
3. For each non-null field in `patch`, assign onto entity. `null` ⇒ leave alone.
4. If `patch.Children` is present, replace the entire children graph (matches existing REST PUT semantics).
5. Set `entity.UpdatedAt = UtcNow`, `entity.LastModifiedBy = actor`.
6. Save.

REST `PUT /api/reports/{code}` is **not** changed — it stays last-write-wins. The new `PatchAsync` is consumed only by MCP.

### 6.4 HTML / Markdown converter

Singleton service `HtmlMarkdownConverter`:

```csharp
private readonly MarkdownPipeline _md = new MarkdownPipelineBuilder()
    .UseAdvancedExtensions()
    .DisableHtml()                  // do not allow raw HTML inside Markdown
    .Build();

private readonly Converter _reverse = new(new ReverseMarkdown.Config
{
    UnknownTags     = ReverseMarkdown.Config.UnknownTagsOption.Drop,
    GithubFlavored  = true,
    SmartHrefHandling = true,
});

public string MarkdownToSanitizedHtml(string md)
    => _sanitizer.Sanitize(Markdown.ToHtml(md ?? string.Empty, _md));

public string HtmlToMarkdown(string html)
    => _reverse.Convert(html ?? string.Empty);
```

Round-trip is **not** identity. It preserves semantics — headings, lists, bold, links, code blocks. Inline style attributes are intentionally dropped.

## 7. Error contract

### 7.1 Shape

Every tool error returns the same envelope:

```jsonc
{
  "isError": true,
  "content": [{ "type": "text", "text": "<human-readable explanation>" }],
  "structuredContent": {
    "errorCode": "<enum>",
    "details":   { ... }
  }
}
```

`text` is the LLM-readable summary; `structuredContent` is the machine-readable branch logic.

### 7.2 Error codes

| `errorCode` | When | `details` |
|---|---|---|
| `Validation` | Missing required field, value not in option set, etc. | `{ "fields": [{ "name", "issue" }] }` |
| `NotFound` | Code does not exist | `{ "code" }` |
| `ConcurrencyConflict` | `expectedUpdatedAt` stale | `{ "currentUpdatedAt", "currentReport" }` |
| `InvalidStatusTransition` | Status change rejected by business rules | `{ "from", "to", "allowed" }` |
| `Forbidden` | Read-only key attempted a write | `{ "requiredRole" }` |
| `RateLimited` | Per-key or per-IP cap hit | `{ "retryAfterSeconds" }` |
| `Internal` | Unhandled exception | `{ "requestId" }` (no stack, no SQL, no internal paths) |

### 7.3 Exception → error mapping

```
NotFoundException             → NotFound
ConcurrencyConflictException  → ConcurrencyConflict
InvalidStatusTransition*      → InvalidStatusTransition
ValidationException           → Validation (field-level details)
UnauthorizedAccessException   → Forbidden
otherwise                     → Internal
```

`Internal` never leaks stack traces to the LLM. The full exception, request id, owner, and tool name go to the structured log for operator triage.

## 8. Observability

Per tool call, one structured log entry:

```jsonc
{
  "ts": "...", "level": "Information", "category": "ProjectStatus.Mcp.Tool",
  "tool": "update_report",
  "owner": "张三",
  "keyPrefix": "ps_live_a7f2k9pq",
  "code": "RPT-2087",
  "durationMs": 45,
  "outcome": "success",
  "errorCode": null,
  "requestId": "<asp-net-request-id>"
}
```

Format follows whatever `ProjectStatus.Web` is already configured to emit (default ASP.NET console logger today; if Serilog/OpenTelemetry is added later the MCP path inherits it for free).

No dedicated audit table. No metrics endpoint. No tracing. Re-evaluate after the system has been in use.

## 9. Hermes interaction notes

Confirmed Hermes behaviour relevant to the design:

- **Static `Authorization` header is supported** with `${ENV_VAR}` substitution from `~/.hermes/.env`. ✓
- **`ssl_verify` accepts a custom CA bundle path** — internal CA usage works without disabling TLS verification.
- **Auto-injects `mcp-protocol-version: 2025-03-26`** unless the user sets it explicitly. The C# MCP SDK accepts this.
- **No automatic retry on 401 / 429** with static Bearer. This is desirable: revocation effective within the cache window; rate-limit feedback is observable to the LLM.
- **Reconnect after 5xx**: up to 5 attempts with exponential backoff (1s → 60s).
- **Circuit breaker**: 3 consecutive failures ⇒ 60-second short-circuit on that MCP server. Friendly behaviour — protects us from agent hammering.

The error contract in §7 is designed so all non-success outcomes are LLM-decidable from `errorCode` alone, never relying on Hermes-side retry logic.

## 10. Project layout

```
src/
├── ProjectStatus.Data/                # +1 entity (ApiKey), +1 migration
├── ProjectStatus.Business/            # +1 method on IReportService (PatchAsync); add `actor` param
├── ProjectStatus.Web/                 # Program.cs: register MCP, ApiKey auth, map /api/mcp;
│                                       # Cli/IssueKeyCommand.cs and Cli/RevokeKeyCommand.cs
│                                       # invoked when args[0] is `issue-key` / `revoke-key`
└── ProjectStatus.Mcp/                 # NEW class library
    ├── ProjectStatus.Mcp.csproj
    ├── Tools/
    │   └── ReportTools.cs             # 7 [McpServerTool] methods
    ├── Auth/
    │   ├── ApiKeyAuthenticationHandler.cs
    │   ├── ApiKeyAuthenticationOptions.cs
    │   └── ApiKeyService.cs           # issue / verify / revoke
    ├── Conversion/
    │   ├── HtmlMarkdownConverter.cs
    │   └── McpHtmlSanitizer.cs        # wraps HtmlSanitizer with our whitelist
    ├── Models/
    │   ├── McpReport.cs
    │   ├── McpReportSummary.cs
    │   ├── McpReportCreateInput.cs
    │   └── McpReportPatch.cs
    ├── Errors/
    │   ├── McpToolException.cs        # base + per-code subclasses
    │   └── McpErrorMapper.cs          # Exception → MCP error envelope
    └── Extensions/
        └── ServiceCollectionExtensions.cs   // AddProjectStatusMcp(...)

tests/
└── ProjectStatus.Tests/
    └── Mcp/                           # added under existing project; no new test project
        ├── HtmlMarkdownConverterTests.cs
        ├── ApiKeyServiceTests.cs
        ├── ReportToolsTests.cs        # tool methods directly (no HTTP)
        └── McpEndpointTests.cs        # WebApplicationFactory + MCP JSON-RPC client
```

NuGet additions:

| Package | Purpose |
|---|---|
| `ModelContextProtocol` | C# MCP SDK core (Microsoft-maintained, attribute-based tool registration) |
| `ModelContextProtocol.AspNetCore` | MCP-over-HTTP transport for ASP.NET Core |
| `Markdig` | Markdown → HTML |
| `ReverseMarkdown` | HTML → Markdown |
| `HtmlSanitizer` | OWASP-recommended whitelist HTML sanitizer |

## 11. Configuration

```jsonc
// appsettings.json (additions)
"Mcp": {
  "Enabled": true,
  "Path": "/api/mcp",
  "RateLimit": {
    "WritePerKeyPerMinute": 30,
    "ReadPerKeyPerMinute":  120,
    "PerIpPerMinute":       1000
  },
  "ApiKeyCacheSeconds":  30,
  "OptionsCacheSeconds": 60
}
```

`Mcp:Enabled=false` is the kill switch — the endpoint is not mapped at all, REST and Web UI are unaffected.

## 12. Test plan

### Unit (fast)

- `HtmlMarkdownConverterTests`: headings, lists, bold, links, code blocks; `<script>` smuggled in Markdown is stripped by sanitizer; null/empty inputs return empty strings.
- `ApiKeyServiceTests`: issue → plaintext returned + hash stored; verify success path; revoked key fails; wrong key fails (constant-time compare); cache hit short-circuits the DB query.

### Tool layer (medium)

`ReportToolsTests` calls tool methods directly with in-memory SQLite + DI:

- `search_reports`: paging, filtering, `pageSize > 50` clamped.
- `get_report`: returns Markdown summary, full children; missing code → `NotFound`.
- `create_report`: minimal-required input succeeds with `Manager == caller`; missing `title` → `Validation` with `fields[0].name == "title"`; LLM-supplied `manager` is ignored (not in schema).
- `update_report`: PATCH single field leaves others alone; stale `expectedUpdatedAt` → `ConcurrencyConflict` with `details.currentReport` populated; children block fully replaced.
- `change_report_status`: legal transition succeeds; illegal → `InvalidStatusTransition`.
- `whoami`: returns owner + roles.
- `list_options`: 60-second cache hit verified.

### Endpoint / integration (slow, few)

`McpEndpointTests` uses `WebApplicationFactory<Program>` + the C# MCP SDK's client:

- `tools/list` returns all 7 tools with descriptions and schemas.
- Auth: missing header → 401; bad key → 401; read-only key calling `create_report` → tool error `Forbidden`; full-access key → success.
- Rate limit: 31st write within a minute returns `RateLimited`.
- End-to-end: `create_report` → `get_report` → `update_report` works as a chain.

### Out of scope for tests

- Library-internal correctness of Markdig / ReverseMarkdown / HtmlSanitizer.
- Performance / load.
- Hermes client compatibility (manual smoke test, see §13).

## 13. Smoke test (post-deploy checklist)

1. `curl https://web/api/mcp` without `Authorization` → 401.
2. With a freshly issued key, MCP `tools/list` returns 7 tools.
3. `tools/call list_options` returns expected enums.
4. `tools/call whoami` returns the right `owner`.
5. `tools/call search_reports` returns seeded data.
6. Add the server to `~/.hermes/config.yaml`, run `/reload-mcp`, ask the agent to create `RPT-TEST`, confirm it appears in the Web UI.
7. Revoke the key. Within 30 seconds, the next call returns 401 (auth cache window).

## 14. Rollout

- One EF migration adds the `ApiKeys` table.
- Single deploy unit: `dotnet publish src/ProjectStatus.Web` to the existing Web server.
- Rollback: set `Mcp:Enabled=false` and restart. REST and Web UI are unaffected.

## 15. Open questions

None at design time. Items deferred to implementation:

- Exact whitelist passed to `HtmlSanitizer` (start with the list in §6.2; refine if Markdig output requires).
- Wording of each tool `[Description]` (drives LLM tool-selection quality).
- Whether `Authorization` or `X-Api-Key` should be the **primary** header name. Plan: accept both, document `Authorization: Bearer ...` as the recommended one (matches the example Hermes config).

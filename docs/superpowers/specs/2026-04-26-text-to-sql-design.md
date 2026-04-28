# Text-to-SQL / Natural Language Chat — Design Spec

**Date:** 2026-04-26  
**Author:** Louis Lou (with Claude)  
**Status:** Approved

---

## 1. Goal

Add a natural-language query and action interface to the Project Status Report system, surfaced in three places:

1. **Frontend floating chat widget** — global, available on every page
2. **REST API endpoint** `POST /api/chat` — usable by any HTTP client or the frontend
3. **MCP tool** `project_status_chat` — for LLM agents connecting via the existing MCP server

Users (human or AI) can ask questions answered by SQL queries ("how many draft reports this week?") and trigger write operations ("approve RPT-2090") using natural language. The backend runs a Claude agent loop that decides whether to execute SQL or call existing REST API endpoints.

---

## 2. Scope

### In scope
- `POST /api/chat` endpoint in the .NET API, supporting both **SSE streaming** (browser) and **full-response JSON** (MCP / non-browser clients).
- Agent loop backed by **claude-sonnet-4-6**, with two built-in tools:
  - `execute_sql` — read-only SELECT against the local SQLite database
  - `report_action` — forwards `{ method, path, body }` triples to existing REST endpoints
- **ChatWidget** React component: fixed bottom-right floating bubble, expands to a 380×500 chat panel, implemented as inline JSX in `index.html` (no new libraries).
- **MCP tool** `project_status_chat` in `mcp/server.py`, wrapping `/api/chat` (non-streaming).
- **Pluggable tool interface** `IChatTool` as an extension point for future cross-system integrations.

### Out of scope (this iteration)
- Azure DevOps, Outlook, or any other external system integrations (extension point reserved).
- Persistent server-side chat history / sessions (frontend holds conversation state).
- Authentication on `/api/chat` (follows existing unauthenticated local-API pattern).
- Speech input, file upload, image attachments.

---

## 3. Architecture

```
┌─────────────────────────────────────────────────────────────┐
│  Browser (index.html)                                        │
│  ┌───────────────────────┐   ┌───────────────────────────┐  │
│  │  Browse / Editor      │   │  ChatWidget (floating)    │  │
│  └───────────────────────┘   └─────────────┬─────────────┘  │
└────────────────────────────────────────────┼────────────────┘
                                             │ fetch + ReadableStream (SSE)
                              ┌──────────────▼──────────────┐
                              │  POST /api/chat              │
                              │  ChatController (.NET)        │
                              │  IChatService / ChatService   │
                              └──────────────┬──────────────┘
                                             │ Anthropic.SDK (HTTP)
                              ┌──────────────▼──────────────┐
                              │  claude-sonnet-4-6           │
                              │  tool-use agent loop         │
                              └──┬──────────────────┬───────┘
                                 │                  │
               ┌─────────────────▼──┐    ┌──────────▼──────────┐
               │  ExecuteSqlTool    │    │  ReportActionTool    │
               │  read-only SELECT  │    │  IHttpClientFactory  │
               │  AppDbContext conn  │    │  → /api/reports/...  │
               └────────────────────┘    └──────────────────────┘
```

**MCP path:**

```
Claude Code / LLM agent
  → project_status_chat (mcp/server.py)
  → POST /api/chat  { Accept: application/json }
  → same agent loop as above
  → returns { "text": "..." }
```

---

## 4. .NET Components

### New files

```
src/ProjectStatus.Business/
├── Services/
│   ├── IChatService.cs
│   └── ChatService.cs
├── Dtos/
│   └── ChatDto.cs
├── Tools/
│   ├── IChatTool.cs
│   ├── ExecuteSqlTool.cs
│   └── ReportActionTool.cs

src/ProjectStatus.Web/
└── Controllers/
    └── ChatController.cs
```

### DTOs (`ChatDto.cs`)

```csharp
public record ChatRequest(
    IReadOnlyList<ChatMessage> Messages,
    string? SessionId = null);

public record ChatMessage(string Role, string Content);
// Role: "user" | "assistant"
```

### `IChatService`

```csharp
public interface IChatService
{
    // Streaming: yields token chunks, then "[DONE]"
    IAsyncEnumerable<string> StreamAsync(ChatRequest request, CancellationToken ct);

    // Non-streaming: returns complete response text
    Task<string> CompleteAsync(ChatRequest request, CancellationToken ct);
}
```

### `ChatController`

Detects `Accept: text/event-stream` and responds accordingly:

```
POST /api/chat
  Accept: text/event-stream  → SSE: data: <token>\n\n  …  data: [DONE]\n\n
  Accept: application/json   → { "text": "<full response>" }
```

Both paths share the same `ChatService` — streaming uses `StreamAsync`, JSON uses `CompleteAsync` (which internally calls `StreamAsync` and concatenates).

### `IChatTool` (extension point)

```csharp
public interface IChatTool
{
    Anthropic.SDK.Common.Tool Definition { get; }
    Task<string> ExecuteAsync(JsonElement input, CancellationToken ct);
}
```

`ChatService` accepts `IEnumerable<IChatTool>` via constructor injection. All registered implementations are automatically included in the agent's tool list. Future integrations (Azure DevOps, Outlook) only need to implement `IChatTool` and register in DI — no changes to `ChatService`.

### Agent Loop (`ChatService`)

1. Build system prompt (schema summary + today's date + tool guidance).
2. Call `AnthropicClient.Messages.StreamAsync` with `claude-sonnet-4-6`, `max_tokens: 4096`, tools from all `IChatTool` instances.
3. If response contains `tool_use` blocks, execute each tool and append `tool_result` to the message list.
4. Repeat up to **5 iterations** (prevents infinite loops on edge cases).
5. Stream final text tokens via `IAsyncEnumerable<string>`.

### NuGet dependency

One new package: **`Anthropic.SDK`** (official C# SDK). Registered in DI via `builder.Services.AddAnthropicClient(...)` with API key from `appsettings.json` / environment variable `Anthropic__ApiKey`.

---

## 5. `execute_sql` Tool

### Safety guardrails

Checked **before** the query reaches the database:

```csharp
private static readonly string[] Forbidden =
    ["insert","update","delete","drop","alter","create","truncate","attach","pragma"];

static void GuardSql(string sql)
{
    var lower = sql.ToLowerInvariant();
    foreach (var kw in Forbidden)
        if (lower.Contains(kw))
            throw new InvalidOperationException($"Forbidden keyword: {kw}");
    if (!lower.TrimStart().StartsWith("select"))
        throw new InvalidOperationException("Only SELECT statements are allowed.");
}
```

Execution uses `DbConnection` (raw ADO.NET reader via the existing `AppDbContext` connection), **not** EF change tracking. Results are serialized as a JSON array of objects, capped at **200 rows**.

### Schema injected into system prompt (static string)

```
Database: SQLite. All column names are PascalCase.

Reports(Id INTEGER PK, Code TEXT UNIQUE, Project TEXT, Name TEXT, Week TEXT,
        Manager TEXT, Status TEXT, CreatedAt TEXT, UpdatedAt TEXT,
        ProjectName TEXT, ProjectManager TEXT, ProjectStart TEXT, ProjectEnd TEXT,
        ClientName TEXT, Summary TEXT, OverviewStatus TEXT,
        ApprovedBudget REAL, CurrentBudget REAL, TotalHours REAL,
        OverrunHours REAL, ProgressPercent INTEGER,
        SprintStatus TEXT, SprintCapacity REAL, SprintEstimate REAL,
        SprintActual REAL, SprintStart TEXT, SprintEnd TEXT)

Epics(Id, ReportId FK→Reports, SortOrder, EpicId TEXT, Title TEXT,
      Status TEXT, Effort REAL, Actual REAL, Remaining REAL)

Pbis(Id, ReportId FK→Reports, SortOrder, PbiId TEXT, Name TEXT,
     Status TEXT, Est REAL, Actual REAL, Remaining REAL)

TimesheetEntries(Id, ReportId FK→Reports, SortOrder,
                 Task TEXT, Resource TEXT, Hours REAL, Description TEXT)

WeeklyGroups(Id, ReportId FK→Reports, SortOrder, Title TEXT, Total REAL)

WeeklyItems(Id, GroupId FK→WeeklyGroups, SortOrder, Name TEXT, Hours REAL)

Status values: 'Draft' | 'PendingTeamMember' | 'PendingPmReview' | 'Approved'
OverviewStatus values: 'Active' | 'On Hold' | 'At Risk' | 'Closed'
```

---

## 6. `report_action` Tool

Accepts a JSON object `{ "method": "PATCH", "path": "/api/reports/RPT-2090/status", "body": {...} }` and forwards it to the local REST API via `IHttpClientFactory`. The existing business-layer validation, status machine, and error handling all apply automatically.

Tool description provided to Claude includes the full REST API surface (paths, methods, payload shapes) so Claude can construct correct requests.

---

## 7. Frontend Chat Widget

### Component: `ChatWidget`

Inline JSX in `index.html`, loaded after existing app scripts. Rendered as a sibling inside the React root alongside `<App />`.

**State:**
- `open: bool` — panel visible
- `messages: [{role, content}]` — conversation history (user + assistant)
- `streaming: bool` — typing indicator
- `input: string` — current draft text

**Layout (fixed, `z-index: 9999`):**

```
Collapsed:  [💬]  — 48×48 px circle, bottom-right
Expanded:   380×500 px panel, bottom-right, shadow
  ┌─ Title bar ─────────────── [─] [×] ─┐
  │  scrollable message list             │
  ├──────────────────────────────────────┤
  │  [textarea]              [Send ▶]    │
  └──────────────────────────────────────┘
```

**SSE streaming:** `fetch` + `ReadableStream` + `TextDecoder`, appending chunks to the last assistant message in real time.

**Message history:** Full `messages[]` array sent on every request. Server is stateless.

**Markdown rendering:** ~50-line regex-based renderer (bold, italic, inline code, fenced code blocks, unordered lists) — no external library.

**Send shortcut:** `Ctrl+Enter` or `Cmd+Enter` submits; `Enter` inserts newline.

---

## 8. MCP Tool Addition

In `mcp/server.py`, append `project_status_chat`:

```python
class ChatInput(BaseModel):
    model_config = ConfigDict(str_strip_whitespace=True, extra="forbid")
    message: str = Field(..., min_length=1,
        description="Natural language question or instruction")
    history: list[dict] = Field(default_factory=list,
        description="Prior turns: [{role, content}, ...]")

@mcp.tool(name="project_status_chat", annotations={
    "readOnlyHint": False, "destructiveHint": False,
    "idempotentHint": False, "openWorldHint": False,
})
async def project_status_chat(params: ChatInput) -> str:
    """Ask a natural language question or give an instruction.
    The agent can query data (Text-to-SQL) or trigger write operations.
    """
    messages = params.history + [{"role": "user", "content": params.message}]
    try:
        data = await _post("/api/chat", {"messages": messages})
        return data.get("text", "")
    except Exception as e:
        return _err(e)
```

`_post` already exists; the MCP tool uses `Accept: application/json` implicitly.

---

## 9. Configuration

`appsettings.json` additions:

```json
{
  "Anthropic": {
    "ApiKey": "",
    "Model": "claude-sonnet-4-6",
    "MaxTokens": 4096,
    "MaxToolIterations": 5
  }
}
```

`ApiKey` should be set via environment variable `Anthropic__ApiKey` or `appsettings.Development.json` (not committed). `appsettings.json` leaves it blank.

---

## 10. Error Handling

| Scenario | Behaviour |
|---|---|
| SQL contains forbidden keyword | `execute_sql` returns `"Error: Only SELECT statements are allowed."` to Claude; Claude rephrases |
| SQL syntax error | ADO.NET exception caught, message returned as tool result |
| Anthropic API key missing | `ChatService` throws on first call; `ExceptionMiddleware` returns `500` |
| Anthropic rate limit / 5xx | Exception bubbles to controller → `500` with message |
| Tool loop exceeds 5 iterations | Final assistant message returned as-is |
| REST action returns 4xx | `ReportActionTool` returns the error body as a string; Claude explains to user |

---

## 11. DI Registration (`Program.cs` additions)

```csharp
builder.Services.AddHttpClient("internal",
    c => c.BaseAddress = new Uri("http://localhost:5000"));

builder.Services.AddScoped<IChatTool, ExecuteSqlTool>();
builder.Services.AddScoped<IChatTool, ReportActionTool>();
builder.Services.AddScoped<IChatService, ChatService>();

builder.Services.Configure<AnthropicOptions>(
    builder.Configuration.GetSection("Anthropic"));
```

---

## 12. Cross-System Extension (future)

To add a new integration (e.g., Azure DevOps):

1. Create `src/ProjectStatus.Business/Tools/AzureDevOpsTool.cs` implementing `IChatTool`.
2. Register: `services.AddScoped<IChatTool, AzureDevOpsTool>();`
3. No other files need changing.

---

## 13. Risks & Mitigations

| Risk | Mitigation |
|---|---|
| Claude generates invalid SQL | `GuardSql` blocks dangerous statements; syntax errors returned as tool results (Claude retries) |
| Agent loop runs indefinitely | Hard cap of 5 tool iterations |
| Anthropic API key accidentally committed | `ApiKey` is blank in `appsettings.json`; README documents env-var approach |
| SSE connection dropped mid-stream | Frontend retries on `fetch` error; partial response discarded cleanly |
| `report_action` triggers unintended writes | Claude's tool description emphasises confirmation for destructive actions; user sees intent in chat before action completes |
| Babel-standalone JSX for ChatWidget hits parse limits | Widget is self-contained; can be precompiled if needed |

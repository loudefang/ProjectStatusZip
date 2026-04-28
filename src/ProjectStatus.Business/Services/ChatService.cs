using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using ProjectStatus.Business.Dtos;
using ProjectStatus.Business.Tools;

namespace ProjectStatus.Business.Services;

public sealed class ChatService : IChatService
{
    private readonly IEnumerable<IChatTool> _tools;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ChatOptions _opts;

    private static string BuildSystemPrompt() => $"""
        You are an AI assistant for the Project Status Report system. Today is {DateTime.UtcNow:yyyy-MM-dd}.

        You can query the database using the execute_sql tool (read-only SELECT only).
        You can read or modify reports using the report_action tool.
        Always explain what you found or did in clear, concise language after using tools.

        Database schema (SQLite, PascalCase column names):

        Reports(Id INTEGER PK, Code TEXT UNIQUE, Project TEXT, Name TEXT, Week TEXT,
                Manager TEXT, Status TEXT, CreatedAt TEXT, UpdatedAt TEXT,
                ProjectName TEXT, ProjectManager TEXT, ProjectStart TEXT, ProjectEnd TEXT,
                ClientName TEXT, Summary TEXT, OverviewStatus TEXT,
                ApprovedBudget REAL, CurrentBudget REAL, TotalHours REAL,
                OverrunHours REAL, ProgressPercent INTEGER,
                SprintStatus TEXT, SprintCapacity REAL, SprintEstimate REAL,
                SprintActual REAL, SprintStart TEXT, SprintEnd TEXT)

        Epics(Id, ReportId FK->Reports.Id, SortOrder, EpicId TEXT, Title TEXT,
              Status TEXT, Effort REAL, Actual REAL, Remaining REAL)

        Pbis(Id, ReportId FK->Reports.Id, SortOrder, PbiId TEXT, Name TEXT,
             Status TEXT, Est REAL, Actual REAL, Remaining REAL)

        TimesheetEntries(Id, ReportId FK->Reports.Id, SortOrder,
                         Task TEXT, Resource TEXT, Hours REAL, Description TEXT)

        WeeklyGroups(Id, ReportId FK->Reports.Id, SortOrder, Title TEXT, Total REAL)

        WeeklyItems(Id, GroupId FK->WeeklyGroups.Id, SortOrder, Name TEXT, Hours REAL)

        Status values: 'Draft' | 'PendingTeamMember' | 'PendingPmReview' | 'Approved'
        OverviewStatus values: 'Active' | 'On Hold' | 'At Risk' | 'Closed'
        """;

    public ChatService(
        IEnumerable<IChatTool> tools,
        IHttpClientFactory httpClientFactory,
        IOptions<ChatOptions> opts)
    {
        _tools = tools;
        _httpClientFactory = httpClientFactory;
        _opts = opts.Value;
    }

    public async IAsyncEnumerable<string> StreamAsync(
        ChatRequest request,
        [EnumeratorCancellation] CancellationToken ct)
    {
        var messages = new JsonArray();
        foreach (var m in request.Messages)
            messages.Add(new JsonObject { ["role"] = m.Role, ["content"] = m.Content });

        var toolDefs = _tools.Select(t => t.Definition).ToArray();
        var toolDefsNode = JsonSerializer.SerializeToNode(toolDefs, new JsonSerializerOptions
        {
            PropertyNamingPolicy = null // keep PascalCase from record property names → JsonPropertyName attrs handle it
        });

        for (var iteration = 0; iteration < _opts.MaxToolIterations; iteration++)
        {
            var requestBody = new JsonObject
            {
                ["model"]      = _opts.Model,
                ["max_tokens"] = _opts.MaxTokens,
                ["system"]     = BuildSystemPrompt(),
                ["messages"]   = messages.DeepClone(),
                ["tools"]      = toolDefsNode?.DeepClone()
            };

            using var client = _httpClientFactory.CreateClient("anthropic");
            var httpReq = new HttpRequestMessage(HttpMethod.Post, "/v1/messages")
            {
                Content = new StringContent(requestBody.ToJsonString(), Encoding.UTF8, "application/json")
            };
            httpReq.Headers.Add("x-api-key", _opts.ApiKey);
            httpReq.Headers.Add("anthropic-version", "2023-06-01");

            HttpResponseMessage? httpResp = null;
            string? earlyError = null;
            try
            {
                httpResp = await client.SendAsync(httpReq, ct);
                if (!httpResp.IsSuccessStatusCode)
                    earlyError = $"AI service error {(int)httpResp.StatusCode}: {await httpResp.Content.ReadAsStringAsync(ct)}";
            }
            catch (Exception ex)
            {
                earlyError = $"Error connecting to AI service: {ex.Message}";
            }

            if (earlyError != null)
            {
                yield return earlyError;
                yield break;
            }

            using var doc = await JsonDocument.ParseAsync(
                await httpResp!.Content.ReadAsStreamAsync(ct), cancellationToken: ct);

            var root       = doc.RootElement;
            var stopReason = root.GetProperty("stop_reason").GetString();
            var contentArr = root.GetProperty("content");

            var toolUses = contentArr.EnumerateArray()
                .Where(c => c.GetProperty("type").GetString() == "tool_use")
                .ToList();

            if (toolUses.Count == 0 || stopReason == "end_turn")
            {
                var text = contentArr.EnumerateArray()
                    .Where(c => c.GetProperty("type").GetString() == "text")
                    .Select(c => c.GetProperty("text").GetString() ?? "")
                    .FirstOrDefault() ?? "";
                yield return text;
                yield break;
            }

            // Append assistant message (preserve raw content array)
            messages.Add(new JsonObject
            {
                ["role"]    = "assistant",
                ["content"] = contentArr.Deserialize<JsonNode>()
            });

            // Execute tools and collect results
            var toolResults = new JsonArray();
            foreach (var toolUse in toolUses)
            {
                var toolName  = toolUse.GetProperty("name").GetString()!;
                var toolId    = toolUse.GetProperty("id").GetString()!;
                var toolInput = toolUse.GetProperty("input");

                var tool = _tools.FirstOrDefault(t => t.Name == toolName);
                string result;
                try
                {
                    result = tool != null
                        ? await tool.ExecuteAsync(toolInput, ct)
                        : $"Unknown tool: {toolName}";
                }
                catch (Exception ex)
                {
                    result = $"Tool error: {ex.Message}";
                }

                toolResults.Add(new JsonObject
                {
                    ["type"]        = "tool_result",
                    ["tool_use_id"] = toolId,
                    ["content"]     = result
                });
            }

            messages.Add(new JsonObject
            {
                ["role"]    = "user",
                ["content"] = toolResults
            });
        }

        yield return "I was unable to complete this request after multiple attempts. Please try rephrasing your question.";
    }

    public async Task<string> CompleteAsync(ChatRequest request, CancellationToken ct)
    {
        var sb = new StringBuilder();
        await foreach (var chunk in StreamAsync(request, ct))
            sb.Append(chunk);
        return sb.ToString();
    }
}

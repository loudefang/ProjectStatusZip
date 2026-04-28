using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ProjectStatus.Business.Tools;

public sealed class ReportActionTool : IChatTool
{
    private readonly IHttpClientFactory _httpClientFactory;

    public ReportActionTool(IHttpClientFactory httpClientFactory)
        => _httpClientFactory = httpClientFactory;

    public string Name => "report_action";

    public ToolDefinition Definition => new(
        "report_action",
        """
        Call the Project Status REST API to read or modify reports.
        Available endpoints:
          GET    /api/reports?q=&project=&week=&status=&manager=&page=1&pageSize=20
          GET    /api/reports/{code}
          POST   /api/reports  body: {"project":"...","name":"...","week":"..."}
          PUT    /api/reports/{code}  body: full ReportDto object
          PATCH  /api/reports/{code}/status  body: {"status":"Approved"}
          DELETE /api/reports/{code}
          GET    /api/options  (returns valid project names, weeks, statuses)
        Status values: Draft | PendingTeamMember | PendingPmReview | Approved
        """,
        new JsonObject
        {
            ["type"] = "object",
            ["properties"] = new JsonObject
            {
                ["method"] = new JsonObject
                {
                    ["type"] = "string",
                    ["enum"] = new JsonArray("GET", "POST", "PUT", "PATCH", "DELETE"),
                    ["description"] = "HTTP method"
                },
                ["path"] = new JsonObject
                {
                    ["type"] = "string",
                    ["description"] = "API path, e.g. /api/reports/RPT-2090/status"
                },
                ["body"] = new JsonObject
                {
                    ["type"] = "object",
                    ["description"] = "Request body for POST/PUT/PATCH (omit for GET/DELETE)"
                }
            },
            ["required"] = new JsonArray("method", "path")
        });

    public async Task<string> ExecuteAsync(JsonElement input, CancellationToken ct)
    {
        if (!input.TryGetProperty("method", out var methodElem) ||
            !input.TryGetProperty("path", out var pathElem))
            return "Error: 'method' and 'path' are required.";

        var method = methodElem.GetString()!;
        var path   = pathElem.GetString()!;

        HttpContent? content = null;
        if (input.TryGetProperty("body", out var bodyElem) && bodyElem.ValueKind == JsonValueKind.Object)
            content = new StringContent(bodyElem.GetRawText(), Encoding.UTF8, "application/json");

        using var client = _httpClientFactory.CreateClient("internal");
        var request = new HttpRequestMessage(new HttpMethod(method), path) { Content = content };

        try
        {
            using var resp = await client.SendAsync(request, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);

            if (resp.StatusCode == System.Net.HttpStatusCode.NoContent)
                return "Success (204 No Content)";

            if (!resp.IsSuccessStatusCode)
                return $"Error {(int)resp.StatusCode}: {body}";

            return body;
        }
        catch (Exception ex)
        {
            return $"Request error: {ex.Message}";
        }
    }
}

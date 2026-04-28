using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace ProjectStatus.Business.Tools;

public record ToolDefinition(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("input_schema")] JsonObject InputSchema
);

public interface IChatTool
{
    string Name { get; }
    ToolDefinition Definition { get; }
    Task<string> ExecuteAsync(JsonElement input, CancellationToken ct);
}

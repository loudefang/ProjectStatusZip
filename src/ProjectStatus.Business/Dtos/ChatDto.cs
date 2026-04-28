namespace ProjectStatus.Business.Dtos;

public record ChatRequest(IReadOnlyList<ChatMessage> Messages, string? SessionId = null);

public record ChatMessage(string Role, string Content);

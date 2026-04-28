using ProjectStatus.Business.Dtos;

namespace ProjectStatus.Business.Services;

public interface IChatService
{
    IAsyncEnumerable<string> StreamAsync(ChatRequest request, CancellationToken ct);
    Task<string> CompleteAsync(ChatRequest request, CancellationToken ct);
}

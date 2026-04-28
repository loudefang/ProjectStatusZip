using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using ProjectStatus.Business.Dtos;
using ProjectStatus.Business.Services;

namespace ProjectStatus.Web.Controllers;

[ApiController]
public sealed class ChatController : ControllerBase
{
    private readonly IChatService _chat;

    public ChatController(IChatService chat) => _chat = chat;

    [HttpPost("/api/chat")]
    public async Task Chat([FromBody] ChatRequest request, CancellationToken ct)
    {
        var acceptsSse = Request.Headers.Accept.ToString().Contains("text/event-stream");

        if (acceptsSse)
        {
            Response.Headers.ContentType  = "text/event-stream";
            Response.Headers.CacheControl = "no-cache";
            Response.Headers.Connection   = "keep-alive";

            await foreach (var chunk in _chat.StreamAsync(request, ct))
            {
                // Encode chunk as JSON string so newlines / special chars are safe in SSE data field
                var encoded = JsonSerializer.Serialize(chunk);
                await Response.WriteAsync($"data: {encoded}\n\n", ct);
                await Response.Body.FlushAsync(ct);
            }

            await Response.WriteAsync("data: [DONE]\n\n", ct);
            await Response.Body.FlushAsync(ct);
        }
        else
        {
            var sb = new StringBuilder();
            await foreach (var chunk in _chat.StreamAsync(request, ct))
                sb.Append(chunk);

            await Response.WriteAsJsonAsync(new { text = sb.ToString() }, cancellationToken: ct);
        }
    }
}

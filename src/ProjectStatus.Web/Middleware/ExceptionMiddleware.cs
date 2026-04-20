using System.Text.Json;
using ProjectStatus.Business.Exceptions;

namespace ProjectStatus.Web.Middleware;

public class ExceptionMiddleware
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _log;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> log)
    {
        _next = next;
        _log = log;
    }

    public async Task Invoke(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (NotFoundException ex)
        {
            await Write(ctx, StatusCodes.Status404NotFound, new { error = ex.Message });
        }
        catch (ValidationException ex)
        {
            await Write(ctx, StatusCodes.Status400BadRequest, new
            {
                error = "Validation failed",
                errors = ex.Errors.Select(e => new { field = e.Field, message = e.Message }),
            });
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Unhandled exception");
            var traceId = ctx.TraceIdentifier;
            await Write(ctx, StatusCodes.Status500InternalServerError, new { error = "Server error.", traceId });
        }
    }

    private static async Task Write(HttpContext ctx, int status, object body)
    {
        ctx.Response.StatusCode = status;
        ctx.Response.ContentType = "application/json; charset=utf-8";
        await ctx.Response.WriteAsync(JsonSerializer.Serialize(body, Json));
    }
}

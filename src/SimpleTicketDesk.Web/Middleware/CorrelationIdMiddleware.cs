using Serilog.Context;

namespace SimpleTicketDesk.Web.Middleware;

// Reuses an incoming X-Correlation-ID (when safe) or generates one, returns it on the response, and enriches request logs.
public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-ID";

    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var incoming = context.Request.Headers[HeaderName].ToString();
        var correlationId = IsSafeCorrelationId(incoming)
            ? incoming
            : Guid.NewGuid().ToString("N");

        // TraceIdentifier also appears on the error page, so displayed request ids match the Serilog entries.
        context.TraceIdentifier = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await _next(context);
        }
    }

    private static bool IsSafeCorrelationId(string value)
    {
        // Bounded and character-restricted so a caller cannot inject newlines or huge values into log lines and headers.
        return !string.IsNullOrWhiteSpace(value)
               && value.Length <= 64
               && value.All(character => char.IsLetterOrDigit(character) || character is '-' or '_' or '.');
    }
}
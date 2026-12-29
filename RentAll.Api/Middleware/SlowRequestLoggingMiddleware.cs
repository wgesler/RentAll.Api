using Microsoft.Extensions.Options;
using RentAll.Api.Logging;
using System.Diagnostics;

namespace RentAll.Api.Middleware;

/// <summary>
/// Writes a Warning to the Application Log for every API call that takes longer than ApplicationLogging:SlowRequestSeconds.
/// It goes straight to the log queue because ApplicationLogging:MinimumLevel (Error) drops ILogger warnings.
/// </summary>
public class SlowRequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IApplicationLogQueue _queue;
    private readonly ApplicationLoggingSettings _settings;

    public SlowRequestLoggingMiddleware(RequestDelegate next, IApplicationLogQueue queue, IOptions<ApplicationLoggingSettings> settings)
    {
        _next = next;
        _queue = queue;
        _settings = settings.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!_settings.Enabled || _settings.SlowRequestSeconds <= 0)
        {
            await _next(context);
            return;
        }

        var startedOn = DateTimeOffset.UtcNow;
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            if (stopwatch.Elapsed.TotalSeconds > _settings.SlowRequestSeconds)
                LogSlowRequest(context, startedOn, stopwatch.Elapsed);
        }
    }

    private void LogSlowRequest(HttpContext context, DateTimeOffset startedOn, TimeSpan elapsed)
    {
        // The route pattern (api/reservation/{id}), not the full address, so IDs and link tokens stay out of the log.
        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        if (string.IsNullOrWhiteSpace(route))
            return;

        _queue.TryEnqueue(new ApplicationLog
        {
            Level = nameof(LogLevel.Warning),
            Category = nameof(SlowRequestLoggingMiddleware),
            OrganizationId = ApplicationLogLogger.ResolveOrganizationId(context),
            OfficeId = ApplicationLogLogger.ResolveInt(context, "officeId"),
            TraceId = context.TraceIdentifier,
            Message = $"[SlowRequest] {context.Request.Method} {route} took {elapsed.TotalSeconds:0.0} seconds. Started {startedOn:yyyy-MM-dd HH:mm:ss} UTC. Status {context.Response.StatusCode}."
        });
    }
}

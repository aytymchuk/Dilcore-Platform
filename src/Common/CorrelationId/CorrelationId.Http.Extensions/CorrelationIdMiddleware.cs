using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Dilcore.CorrelationId.Http.Extensions;

/// <summary>
/// Middleware that extracts or generates correlation ID for request tracking.
/// </summary>
public class CorrelationIdMiddleware : IMiddleware
{
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public CorrelationIdMiddleware(ILogger<CorrelationIdMiddleware> logger)
    {
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var correlationId = ResolveCorrelationId(context);

        // Store correlation ID in HttpContext.Items for access by provider
        context.Items[CorrelationIdConstants.HeaderName] = correlationId;

        // Add correlation ID to Activity baggage for Orleans/messaging propagation
        System.Diagnostics.Activity.Current?.SetBaggage(CorrelationIdConstants.HeaderName, correlationId);

        // Add correlation ID to response headers for client tracking
        context.Response.Headers[CorrelationIdConstants.HeaderName] = correlationId;

        await next(context);
    }

    private string ResolveCorrelationId(HttpContext context)
    {
        // Try to get correlation ID from header
        if (TryGetCorrelationIdFromHeader(context, out var headerCorrelationId))
        {
            _logger.LogCorrelationIdExtracted(headerCorrelationId);
            return headerCorrelationId;
        }

        // Generate new correlation ID if not provided
        var correlationId = Guid.CreateVersion7().ToString();
        _logger.LogCorrelationIdGenerated(correlationId);
        return correlationId;
    }

    private static bool TryGetCorrelationIdFromHeader(HttpContext context, out string correlationId)
    {
        if (context.Request.Headers.TryGetValue(CorrelationIdConstants.HeaderName, out var headerValue)
            && !string.IsNullOrWhiteSpace(headerValue.ToString()))
        {
            correlationId = headerValue.ToString()!;
            return true;
        }

        correlationId = string.Empty;
        return false;
    }
}

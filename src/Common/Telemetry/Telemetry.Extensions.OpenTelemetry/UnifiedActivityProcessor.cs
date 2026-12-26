using System.Diagnostics;

namespace Dilcore.Telemetry.Extensions.OpenTelemetry;

/// <summary>
/// Unified processor that enriches OpenTelemetry activities (traces) with attributes from all registered providers.
/// </summary>
public class UnifiedActivityProcessor : BaseProcessor<Activity>
{
    private readonly IEnumerable<ITelemetryAttributeProvider> _attributeProviders;
    private readonly ILogger<UnifiedActivityProcessor> _logger;

    public UnifiedActivityProcessor(
        IEnumerable<ITelemetryAttributeProvider> attributeProviders,
        ILogger<UnifiedActivityProcessor> logger)
    {
        _attributeProviders = attributeProviders;
        _logger = logger;
    }

    public override void OnEnd(Activity data)
    {
        try
        {
            Enrich(data);
        }
        finally
        {
            base.OnEnd(data);
        }
    }

    private void Enrich(Activity data)
    {
        foreach (var provider in _attributeProviders)
        {
            ApplyProvider(data, provider);
        }
    }

    private void ApplyProvider(Activity data, ITelemetryAttributeProvider provider)
    {
        try
        {
            ApplyAttributes(data, provider.GetAttributes());
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to get attributes from provider {ProviderName}", provider.GetType().Name);
        }
    }

    private static void ApplyAttributes(Activity data, IEnumerable<KeyValuePair<string, object?>> attributes)
    {
        foreach (var attribute in attributes)
        {
            data.SetTag(attribute.Key, attribute.Value);
        }
    }
}

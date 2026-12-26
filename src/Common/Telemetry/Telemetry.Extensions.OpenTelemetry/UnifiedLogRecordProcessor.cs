namespace Dilcore.Telemetry.Extensions.OpenTelemetry;

/// <summary>
/// Unified processor that enriches OpenTelemetry logs with attributes from all registered providers.
/// </summary>
public class UnifiedLogRecordProcessor : BaseProcessor<LogRecord>
{
    private readonly IEnumerable<ITelemetryAttributeProvider> _attributeProviders;
    private readonly ILogger<UnifiedLogRecordProcessor> _logger;

    public UnifiedLogRecordProcessor(
        IEnumerable<ITelemetryAttributeProvider> attributeProviders,
        ILogger<UnifiedLogRecordProcessor> logger)
    {
        _attributeProviders = attributeProviders;
        _logger = logger;
    }

    public override void OnEnd(LogRecord data)
    {
        var attributes = data.Attributes?.ToList() ?? [];

        try
        {
            Enrich(data, attributes);
        }
        finally
        {
            base.OnEnd(data);
        }
    }

    private void Enrich(LogRecord data, List<KeyValuePair<string, object?>> attributes)
    {
        foreach (var provider in _attributeProviders)
        {
            ApplyProvider(attributes, provider);
        }

        data.Attributes = attributes;
    }

    private void ApplyProvider(List<KeyValuePair<string, object?>> attributes, ITelemetryAttributeProvider provider)
    {
        try
        {
            ApplyAttributes(attributes, provider.GetAttributes());
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to get attributes from provider {ProviderName}", provider.GetType().Name);
        }
    }

    private static void ApplyAttributes(
        List<KeyValuePair<string, object?>> attributes,
        IEnumerable<KeyValuePair<string, object?>> providerAttributes)
    {
        foreach (var attribute in providerAttributes)
        {
            attributes.RemoveAll(kv => kv.Key == attribute.Key);
            attributes.Add(attribute);
        }
    }
}

using Dilcore.Data.Actors.Abstractions;
using Dilcore.Results.Abstractions;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Links;

/// <summary>The relationship fields of a write, as validated.</summary>
public class RecordLinksContext
{
    /// <summary>The links that the record keeps itself, as values to store.</summary>
    public JObject Own { get; set; } = [];

    /// <summary>The links that related records keep.</summary>
    public InboundLinkSet[] Inbound { get; set; } = [];

    public IReadOnlyList<ValidationError> Errors { get; set; } = [];

    /// <summary>Adds the record's own links to its other values.</summary>
    public void AddOwnTo(JObject data)
    {
        foreach (var link in Own.Properties())
        {
            data[link.Name] = link.Value.DeepClone();
        }
    }
}
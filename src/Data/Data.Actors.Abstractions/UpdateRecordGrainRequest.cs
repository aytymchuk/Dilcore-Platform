using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Actors.Abstractions;

[GenerateSerializer]
[Immutable]
[Alias("Dilcore.Data.Actors.Abstractions.UpdateRecordGrainRequest")]
public sealed record UpdateRecordGrainRequest
{
    [Id(0)]
    public required string EntitySchemaName { get; init; }

    /// <summary>The <c>eTag</c> the caller read the record with.</summary>
    [Id(1)]
    public required long ETag { get; init; }

    /// <summary>Only the values to change, as <see cref="CreateRecordGrainRequest.Record"/> has them.</summary>
    [Id(2)]
    public required JObject Changes { get; init; }

    [Id(3)]
    public InboundLinkSet[] Links { get; init; } = [];
}
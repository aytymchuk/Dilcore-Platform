using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Actors.Abstractions;

[GenerateSerializer]
[Immutable]
[Alias("Dilcore.Data.Actors.Abstractions.CreateRecordGrainRequest")]
public sealed record CreateRecordGrainRequest
{
    [Id(0)]
    public required string EntitySchemaName { get; init; }

    /// <summary>The values, with Extended JSON markers where the database has a type of its own.</summary>
    [Id(1)]
    public required JObject Record { get; init; }

    [Id(2)]
    public InboundLinkSet[] Links { get; init; } = [];
}
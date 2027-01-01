using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Actors.Abstractions;

[GenerateSerializer]
[Alias("Dilcore.Data.Actors.Abstractions.RecordGrainResult")]
public sealed record RecordGrainResult
{
    [Id(0)]
    public long ETag { get; init; }

    [Id(1)]
    public DateTimeOffset CreatedAt { get; init; }

    [Id(2)]
    public DateTimeOffset UpdatedAt { get; init; }

    /// <summary>The values with their id, as <see cref="CreateRecordGrainResult.Record"/> has them.</summary>
    [Id(3)]
    public required JObject Record { get; init; }
}
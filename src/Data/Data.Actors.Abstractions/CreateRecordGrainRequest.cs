namespace Dilcore.Data.Actors.Abstractions;

[GenerateSerializer]
[Immutable]
[Alias("Dilcore.Data.Actors.Abstractions.CreateRecordGrainRequest")]
public sealed record CreateRecordGrainRequest
{
    /// <summary>The values as Extended JSON, so that their types are known to the database.</summary>
    [Id(0)]
    public required string DataJson { get; init; }
}
namespace Dilcore.Data.Actors.Abstractions;

[GenerateSerializer]
[Immutable]
[Alias("Dilcore.Data.Actors.Abstractions.CreateRecordGrainRequest")]
public sealed record CreateRecordGrainRequest
{
    [Id(0)]
    public required string DataJson { get; init; }

    [Id(1)]
    public RecordFieldSchema[] Fields { get; init; } = [];
}
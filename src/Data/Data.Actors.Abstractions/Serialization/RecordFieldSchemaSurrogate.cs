namespace Dilcore.Data.Actors.Abstractions.Serialization;

[GenerateSerializer]
[Immutable]
[Alias("Dilcore.Data.Actors.Abstractions.Serialization.RecordFieldSchemaSurrogate")]
public readonly record struct RecordFieldSchemaSurrogate
{
    [Id(0)]
    public required string SchemaName { get; init; }

    [Id(1)]
    public RecordFieldType Type { get; init; }

    [Id(2)]
    public RecordFieldSchema[] Fields { get; init; }
}
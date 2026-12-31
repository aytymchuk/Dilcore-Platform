namespace Dilcore.Data.Actors.Abstractions;

[GenerateSerializer]
[Immutable]
[Alias("Dilcore.Data.Actors.Abstractions.CreateRecordGrainResult")]
public sealed record CreateRecordGrainResult
{
    /// <summary>False when a record with this id is already stored.</summary>
    [Id(0)]
    public bool Succeeded { get; init; }

    [Id(1)]
    public long ETag { get; init; }

    [Id(2)]
    public DateTimeOffset CreatedAt { get; init; }

    public static CreateRecordGrainResult Success(long eTag, DateTimeOffset createdAt) =>
        new() { Succeeded = true, ETag = eTag, CreatedAt = createdAt };

    public static CreateRecordGrainResult AlreadyExists() => new();
}
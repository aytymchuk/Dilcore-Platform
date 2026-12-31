namespace Dilcore.Data.Actors.Abstractions;

[GenerateSerializer]
[Immutable]
[Alias("Dilcore.Data.Actors.Abstractions.CreateRecordGrainResult")]
public sealed record CreateRecordGrainResult
{
    public const string AlreadyExistsCode = "ALREADY_EXISTS";

    [Id(0)]
    public bool Succeeded { get; init; }

    [Id(1)]
    public string? ErrorCode { get; init; }

    [Id(2)]
    public Guid Id { get; init; }

    [Id(3)]
    public long ETag { get; init; }

    [Id(4)]
    public DateTimeOffset CreatedAt { get; init; }

    [Id(5)]
    public DateTimeOffset UpdatedAt { get; init; }

    [Id(6)]
    public string? DataJson { get; init; }

    public static CreateRecordGrainResult Success(
        Guid id,
        long eTag,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt,
        string dataJson) =>
        new()
        {
            Succeeded = true,
            Id = id,
            ETag = eTag,
            CreatedAt = createdAt,
            UpdatedAt = updatedAt,
            DataJson = dataJson
        };

    public static CreateRecordGrainResult AlreadyExists() =>
        new() { Succeeded = false, ErrorCode = AlreadyExistsCode };
}
using Newtonsoft.Json.Linq;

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

    /// <summary>The stored record with its id. Null when nothing was stored.</summary>
    [Id(3)]
    public JObject? Record { get; init; }

    /// <summary>The other records that the write changed.</summary>
    [Id(4)]
    public Guid[] ChangedRecords { get; init; } = [];

    [Id(5)]
    public LinkRefusal? Refusal { get; init; }

    public static CreateRecordGrainResult Refused(LinkRefusal refusal) => new() { Refusal = refusal };

    public static CreateRecordGrainResult Success(long eTag, DateTimeOffset createdAt, JObject record) =>
        new() { Succeeded = true, ETag = eTag, CreatedAt = createdAt, Record = record };

    public static CreateRecordGrainResult AlreadyExists() => new();
}
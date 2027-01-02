namespace Dilcore.Data.Actors.Abstractions;

[GenerateSerializer]
[Alias("Dilcore.Data.Actors.Abstractions.UpdateRecordGrainResult")]
public sealed record UpdateRecordGrainResult
{
    /// <summary>True when the record was changed since the caller read it.</summary>
    [Id(0)]
    public bool IsOutdated { get; init; }

    /// <summary>The record as stored now. Null when nothing was changed.</summary>
    [Id(1)]
    public RecordGrainResult? Record { get; init; }

    /// <summary>The other records that the write changed.</summary>
    [Id(2)]
    public Guid[] ChangedRecords { get; init; } = [];

    [Id(3)]
    public LinkRefusal? Refusal { get; init; }

    public static UpdateRecordGrainResult Refused(LinkRefusal refusal) => new() { Refusal = refusal };

    public static UpdateRecordGrainResult Success(RecordGrainResult record) => new() { Record = record };

    public static UpdateRecordGrainResult Outdated() => new() { IsOutdated = true };

    public static UpdateRecordGrainResult NotFound() => new();
}
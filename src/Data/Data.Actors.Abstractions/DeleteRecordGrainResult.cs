namespace Dilcore.Data.Actors.Abstractions;

[GenerateSerializer]
[Alias("Dilcore.Data.Actors.Abstractions.DeleteRecordGrainResult")]
public sealed record DeleteRecordGrainResult
{
    [Id(0)]
    public bool IsDeleted { get; init; }

    /// <summary>True when the record was changed since the caller read it.</summary>
    [Id(1)]
    public bool IsOutdated { get; init; }

    public static DeleteRecordGrainResult Success() => new() { IsDeleted = true };

    public static DeleteRecordGrainResult Outdated() => new() { IsOutdated = true };

    public static DeleteRecordGrainResult NotFound() => new();
}
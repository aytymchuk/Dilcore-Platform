namespace Dilcore.Data.Actors.Abstractions;

/// <summary>Why the records could not be linked. Nothing was saved.</summary>
[GenerateSerializer]
[Immutable]
[Alias("Dilcore.Data.Actors.Abstractions.LinkRefusal")]
public sealed record LinkRefusal
{
    /// <summary>The name the request used. Empty when the database does not say which.</summary>
    [Id(0)]
    public string Field { get; init; } = string.Empty;

    /// <summary>True when a record is linked elsewhere. Otherwise it does not exist.</summary>
    [Id(1)]
    public bool IsTaken { get; init; }

    /// <summary>The missing record.</summary>
    [Id(2)]
    public Guid Id { get; init; }
}
namespace Dilcore.Results.Abstractions;

/// <summary>A conflict that lists what is in the way. The list may be shorter than the total.</summary>
public class BlockedError : ConflictError
{
    public BlockedError(string message, IReadOnlyList<Blocker> items, int total)
        : base(message)
    {
        Items = items;
        Total = total;
    }

    public IReadOnlyList<Blocker> Items { get; }

    public int Total { get; }
}
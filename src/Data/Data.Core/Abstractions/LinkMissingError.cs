using Dilcore.Results.Abstractions;

namespace Dilcore.Data.Core.Abstractions;

/// <summary>A record that is to be linked does not exist.</summary>
public class LinkMissingError : ValidationError
{
    public LinkMissingError(string field, Guid id)
        : base($"Record '{id:D}' was not found.")
    {
        Field = field;
        Id = id;
    }

    public string Field { get; }

    public Guid Id { get; }
}
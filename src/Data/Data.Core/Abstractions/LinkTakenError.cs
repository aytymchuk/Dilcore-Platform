using Dilcore.Results.Abstractions;

namespace Dilcore.Data.Core.Abstractions;

/// <summary>A record that is to be linked is already linked elsewhere.</summary>
public class LinkTakenError : ConflictError
{
    public LinkTakenError(string field = "")
        : base("A selected record is already linked to another record.")
    {
        Field = field;
    }

    public string Field { get; }
}
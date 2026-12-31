using FluentResults;

namespace Dilcore.Tenancy.Core.Abstractions;

/// <summary>
/// Returned when storing a tenant violates the unique storage identifier constraint.
/// </summary>
public sealed class DuplicateStorageIdentifierError : Error
{
    public DuplicateStorageIdentifierError(string message = "A tenant with this storage identifier already exists.")
        : base(message)
    {
    }
}
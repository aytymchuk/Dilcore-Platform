namespace Dilcore.Tenancy.Actors.Storage;

/// <summary>
/// Thrown by <see cref="TenantGrainStorage"/> when MongoDB rejects a write due to a duplicate storage identifier.
/// </summary>
[GenerateSerializer]
public sealed class DuplicateStorageIdentifierException : Exception
{
    public DuplicateStorageIdentifierException(string message)
        : base(message)
    {
    }

    public DuplicateStorageIdentifierException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
namespace Dilcore.Data.Domain;

public record StoredRecord(
    Guid Id,
    long ETag,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string DataJson);
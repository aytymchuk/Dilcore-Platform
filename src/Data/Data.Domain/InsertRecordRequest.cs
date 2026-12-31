namespace Dilcore.Data.Domain;

public record InsertRecordRequest(
    string EntitySchemaName,
    Guid Id,
    long ETag,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string DataJson,
    IReadOnlyList<RecordFieldSchema> Fields);
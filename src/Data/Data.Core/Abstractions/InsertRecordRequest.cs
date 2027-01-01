using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Abstractions;

public record InsertRecordRequest(
    string EntitySchemaName,
    Guid Id,
    long ETag,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    JObject Record);
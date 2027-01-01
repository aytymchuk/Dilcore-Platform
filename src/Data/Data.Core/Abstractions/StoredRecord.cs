using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Abstractions;

/// <summary>A record as the database keeps it. <c>Record</c> has its <c>id</c> and Extended JSON markers.</summary>
public record StoredRecord(long ETag, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, JObject Record);
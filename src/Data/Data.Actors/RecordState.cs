using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Actors;

public class RecordState
{
    /// <summary>The <c>eTag</c> of a record that is not stored.</summary>
    public const long NoETag = 0;

    public string EntitySchemaName { get; set; } = string.Empty;

    public long ETag { get; set; }

    /// <summary>The <c>eTag</c> the database has, which a write replaces.</summary>
    public long StoredETag { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public JObject Record { get; set; } = [];
}
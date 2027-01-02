using Dilcore.Data.Core.Abstractions;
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

    /// <summary>The links to write with the record. Not stored on it.</summary>
    public IReadOnlyList<InboundLinks> Links { get; set; } = [];

    /// <summary>The other records that the last write changed.</summary>
    public IReadOnlyList<Guid> ChangedRecords { get; set; } = [];
}
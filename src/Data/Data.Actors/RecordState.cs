using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Actors;

public class RecordState
{
    public const long FirstETag = 1;

    public string EntitySchemaName { get; set; } = string.Empty;

    public long ETag { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public JObject Record { get; set; } = [];
}
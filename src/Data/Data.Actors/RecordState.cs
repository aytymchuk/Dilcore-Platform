using Dilcore.Data.Domain;

namespace Dilcore.Data.Actors;

public class RecordState
{
    public StoredRecord? Record { get; set; }

    /// <summary>The shape the values are stored by. Set for a write and never read back.</summary>
    public IReadOnlyList<RecordFieldSchema> Fields { get; set; } = [];
}
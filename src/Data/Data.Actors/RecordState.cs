namespace Dilcore.Data.Actors;

public class RecordState
{
    public long ETag { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public string DataJson { get; set; } = string.Empty;
}
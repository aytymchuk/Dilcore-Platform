using Dilcore.Data.Domain;

namespace Dilcore.Data.Store;

internal static class RecordDocumentFields
{
    public const string Id = "_id";
    public const string ETag = RecordSystemFields.ETag;
    public const string CreatedAt = RecordSystemFields.CreatedAt;
    public const string UpdatedAt = RecordSystemFields.UpdatedAt;
    public const string Data = "data";
}
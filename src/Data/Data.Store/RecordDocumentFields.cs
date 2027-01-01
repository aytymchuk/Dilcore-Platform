namespace Dilcore.Data.Store;

internal static class RecordDocumentFields
{
    /// <summary>Where the database keeps a record's <c>id</c>.</summary>
    public const string Id = "_id";

    /// <summary>In the registry of record ids: the schema name of the entity that has the id.</summary>
    public const string Entity = "entity";
}
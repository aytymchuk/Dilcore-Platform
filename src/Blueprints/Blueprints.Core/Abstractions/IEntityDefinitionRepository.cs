namespace Dilcore.Blueprints.Core.Abstractions;

public interface IEntityDefinitionRepository
{
    Task<Result<EntityDefinition>> StoreAsync(EntityDefinition entity, CancellationToken cancellationToken = default);
    Task<Result<EntityDefinition?>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    /// <summary>The definition with this schema name, ignoring case, or null.</summary>
    Task<Result<EntityDefinition?>> GetBySchemaNameAsync(string schemaName, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<EntityDefinition>>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<EntityDefinition>>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
    /// <summary>The definitions that are based on the given one.</summary>
    Task<Result<IReadOnlyList<EntityDefinition>>> GetByExtendsEntityIdAsync(
        Guid entityId, CancellationToken cancellationToken = default);

    /// <summary>The definitions that are based on any of the given ones.</summary>
    Task<Result<IReadOnlyList<EntityDefinition>>> GetByExtendsEntityIdsAsync(
        IReadOnlyCollection<Guid> entityIds, CancellationToken cancellationToken = default);

    /// <summary>The tags of every definition, repeated as often as they are used.</summary>
    Task<Result<IReadOnlyList<string>>> GetTagsAsync(CancellationToken cancellationToken = default);

    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<bool>> ExistsBySchemaNameAsync(string schemaName, CancellationToken cancellationToken = default);

    /// <summary>
    /// A page of the definitions, ordered by name and then id. The term is looked for in the display name,
    /// the description and the schema name, and a definition has to have any of the tags. Case is ignored.
    /// </summary>
    Task<Result<(IReadOnlyList<EntityDefinition> Items, long TotalCount)>> GetPagedAsync(
        int skip,
        int take,
        string? searchTerm = null,
        bool? isAbstract = null,
        IReadOnlyList<string>? tags = null,
        CancellationToken cancellationToken = default);
}
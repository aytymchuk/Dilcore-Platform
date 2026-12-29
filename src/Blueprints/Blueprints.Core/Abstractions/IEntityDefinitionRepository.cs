namespace Dilcore.Blueprints.Core.Abstractions;

public interface IEntityDefinitionRepository
{
    Task<Result<EntityDefinition>> StoreAsync(EntityDefinition entity, CancellationToken cancellationToken = default);
    Task<Result<EntityDefinition?>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<EntityDefinition>>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<EntityDefinition>>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
    /// <summary>The definitions that are based on the given one.</summary>
    Task<Result<IReadOnlyList<EntityDefinition>>> GetByExtendsEntityIdAsync(
        Guid entityId, CancellationToken cancellationToken = default);

    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<bool>> ExistsBySchemaNameAsync(string schemaName, CancellationToken cancellationToken = default);

    Task<Result<(IReadOnlyList<EntityDefinition> Items, long TotalCount)>> GetPagedAsync(
        int skip,
        int take,
        string? searchTerm = null,
        bool? isAbstract = null,
        IReadOnlyList<string>? tags = null,
        CancellationToken cancellationToken = default);
}
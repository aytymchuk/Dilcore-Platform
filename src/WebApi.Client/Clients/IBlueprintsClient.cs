using Dilcore.Blueprints.Contracts;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Create;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Update;

namespace Dilcore.WebApi.Client.Clients;

/// <summary>
/// Refit client interface for Blueprints module endpoints.
/// </summary>
public interface IBlueprintsClient
{
    /// <summary>
    /// Gets a paginated list of entity definitions.
    /// </summary>
    /// <param name="skip">Number of items to skip.</param>
    /// <param name="take">Number of items to return.</param>
    /// <param name="search">Optional term found in the display name, description or schema name.</param>
    /// <param name="isAbstract">Optional filter by abstract flag.</param>
    /// <param name="tags">Optional comma-separated list of tags to filter by (e.g. "crm,billing"). Case is ignored.</param>
    /// <param name="ct">Cancellation token.</param>
    [Get("/blueprints/entity-definitions")]
    Task<PagedResult<EntityDefinitionDto>> GetEntityDefinitionsAsync(
        [Query] int? skip = null,
        [Query] int? take = null,
        [Query] string? search = null,
        [Query] bool? isAbstract = null,
        [Query] string? tags = null,
        CancellationToken ct = default);

    /// <summary>
    /// Gets the tags of the workspace's entity definitions.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    [Get("/blueprints/entity-definitions/tags")]
    Task<EntityTagsDto> GetEntityTagsAsync(CancellationToken ct = default);

    /// <summary>
    /// Gets an entity definition by its identifier.
    /// </summary>
    /// <param name="id">The entity definition identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The entity definition details.</returns>
    [Get("/blueprints/entity-definitions/{id}")]
    Task<EntityDefinitionDto> GetEntityDefinitionAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Creates a new entity definition.
    /// </summary>
    /// <param name="request">Entity definition creation request.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The created entity definition details.</returns>
    [Post("/blueprints/entity-definitions")]
    Task<EntityDefinitionDto> CreateEntityDefinitionAsync([Body] CreateEntityDefinitionDto request, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing entity definition.
    /// </summary>
    /// <param name="id">The entity definition identifier.</param>
    /// <param name="request">Entity definition update request.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The updated entity definition details.</returns>
    [Put("/blueprints/entity-definitions/{id}")]
    Task<EntityDefinitionDto> UpdateEntityDefinitionAsync(Guid id, [Body] UpdateEntityDefinitionDto request, CancellationToken ct = default);

    /// <summary>
    /// Deletes an entity definition by its identifier.
    /// </summary>
    /// <param name="id">The entity definition identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    [Delete("/blueprints/entity-definitions/{id}")]
    Task DeleteEntityDefinitionAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Adds a reference from an entity definition to another.
    /// </summary>
    /// <param name="id">The source entity definition identifier.</param>
    /// <param name="request">The reference creation request.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The updated entity definition with the new reference.</returns>
    [Post("/blueprints/entity-definitions/{id}/references")]
    Task<EntityDefinitionDto> AddEntityReferenceAsync(Guid id, [Body] CreateEntityReferenceDto request, CancellationToken ct = default);

    /// <summary>
    /// Removes a reference from an entity definition by schema name.
    /// </summary>
    /// <param name="id">The entity definition identifier.</param>
    /// <param name="schemaName">The schema name of the reference to remove.</param>
    /// <param name="ct">Cancellation token.</param>
    [Delete("/blueprints/entity-definitions/{id}/references/{schemaName}")]
    Task RemoveEntityReferenceAsync(Guid id, string schemaName, CancellationToken ct = default);

    /// <summary>
    /// Changes the names and descriptions of both sides of a relationship.
    /// </summary>
    /// <param name="id">The entity definition identifier.</param>
    /// <param name="schemaName">The schema name of the reference on that entity.</param>
    /// <param name="request">The new texts and the ETag of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The updated entity definition.</returns>
    [Put("/blueprints/entity-definitions/{id}/references/{schemaName}")]
    Task<EntityDefinitionDto> UpdateEntityReferenceAsync(
        Guid id, string schemaName, [Body] UpdateEntityReferenceDto request, CancellationToken ct = default);
}
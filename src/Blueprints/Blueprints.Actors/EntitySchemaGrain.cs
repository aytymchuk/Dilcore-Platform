using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Domain;
using Dilcore.Blueprints.Domain.Entities;
using Dilcore.Blueprints.Domain.Entities.Fields;
using Dilcore.MultiTenant.Abstractions;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Concurrency;

namespace Dilcore.Blueprints.Actors;

[StatelessWorker]
public class EntitySchemaGrain : Grain, IEntitySchemaGrain
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ITenantContextResolver _tenantContextResolver;

    public EntitySchemaGrain(
        IServiceScopeFactory scopeFactory,
        ITenantContextResolver tenantContextResolver)
    {
        _scopeFactory = scopeFactory;
        _tenantContextResolver = tenantContextResolver;
    }

    public async Task<EntitySchemaGrainResult> GetBySchemaNameAsync(string schemaName)
    {
        EnsureTenantMatches();

        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IEntityDefinitionRepository>();
        return await ReadSchemaAsync(repository, schemaName);
    }

    private void EnsureTenantMatches()
    {
        var keyTenantId = TenantGrainKey.ParseTenantId(this.GetPrimaryKeyString());
        if (_tenantContextResolver.TryResolve(out var tenantContext) && tenantContext is { } resolved)
        {
            EnsureSameTenant(keyTenantId, resolved.Id);
            return;
        }

        throw new InvalidOperationException("Tenant context is required to read an entity schema.");
    }

    private static void EnsureSameTenant(Guid keyTenantId, Guid contextTenantId)
    {
        if (keyTenantId == contextTenantId)
        {
            return;
        }

        throw new InvalidOperationException("Grain tenant does not match the current tenant.");
    }

    private static async Task<EntitySchemaGrainResult> ReadSchemaAsync(
        IEntityDefinitionRepository repository, string schemaName)
    {
        var read = await repository.GetBySchemaNameAsync(schemaName);
        if (read.IsFailed)
        {
            return EntitySchemaGrainResult.Failed(FirstError(read));
        }

        if (read.Value is { } entity)
        {
            return await BuildSchemaAsync(repository, entity);
        }

        return EntitySchemaGrainResult.NotFound($"Entity definition '{schemaName}' was not found.");
    }

    private static async Task<EntitySchemaGrainResult> BuildSchemaAsync(
        IEntityDefinitionRepository repository, EntityDefinition entity)
    {
        var (chain, storage) = await ReadBasesAsync(repository, entity);
        if (storage.IsFailed)
        {
            return EntitySchemaGrainResult.Failed(FirstError(storage));
        }

        if (chain.IsIncomplete)
        {
            return EntitySchemaGrainResult.Failed(
                $"Base chain for entity definition '{entity.SchemaName}' is incomplete.");
        }

        return EntitySchemaGrainResult.Found(ToSchemaDto(entity, chain.Bases));
    }

    private static async Task<(BaseChain Chain, Result Storage)> ReadBasesAsync(
        IEntityDefinitionRepository repository, EntityDefinition entity)
    {
        var storage = new Result();
        var chain = await BaseChainWalker.WalkAsync(entity.Id, entity.ExtendsEntityId, FindAsync);
        return (chain, storage);

        async Task<EntityDefinition?> FindAsync(Guid id)
        {
            var read = await repository.GetByIdAsync(id);
            storage.WithReasons(read.Reasons);
            return read.ValueOrDefault;
        }
    }

    private static EntitySchemaGrainDto ToSchemaDto(
        EntityDefinition entity, IReadOnlyList<EntityDefinition> bases) =>
        new()
        {
            Id = entity.Id,
            SchemaName = entity.SchemaName,
            DisplayName = entity.DisplayName,
            IsAbstract = entity.IsAbstract,
            Fields = CombineFields(entity, bases),
            References = CombineReferences(entity, bases)
        };

    private static EntityReferenceGrainDto[] CombineReferences(
        EntityDefinition entity, IReadOnlyList<EntityDefinition> bases) =>
        bases.Prepend(entity)
            .SelectMany(EntityReferenceMapper.ToResolvedGrainDtos)
            .DistinctBy(SideSchemaName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static FieldDefinitionGrainDto[] CombineFields(
        EntityDefinition entity, IReadOnlyList<EntityDefinition> bases) =>
        entity.Fields
            .Concat(bases.SelectMany(FieldsOf))
            .DistinctBy(FieldSchemaName, StringComparer.OrdinalIgnoreCase)
            .Select(FieldDefinitionMapper.ToGrainDto)
            .ToArray();

    private static IReadOnlyList<FieldDefinition> FieldsOf(EntityDefinition definition) => definition.Fields;

    private static string FieldSchemaName(FieldDefinition field) => field.SchemaName;

    private static string SideSchemaName(EntityReferenceGrainDto side) => side.SchemaName;

    private static string FirstError(ResultBase result) =>
        result.Errors.Count > 0 ? result.Errors[0].Message : "Failed to read entity schema.";
}
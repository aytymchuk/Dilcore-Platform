using Dilcore.Blueprints.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Concurrency;

namespace Dilcore.Blueprints.Actors;

/// <summary>Looks the id up by schema name and asks the definition grains for the rest.</summary>
[StatelessWorker]
public class EntitySchemaGrain : Grain, IEntitySchemaGrain
{
    private readonly IServiceScopeFactory _scopeFactory;

    public EntitySchemaGrain(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task<EntityDefinitionGrainDto?> GetBySchemaNameAsync(string schemaName)
    {
        if (await FindIdAsync(schemaName) is { } id && await GetDefinitionAsync(id) is { } entity)
        {
            return await InheritAsync(entity);
        }

        return null;
    }

    public async Task<RelationshipFieldGrainDto[]> GetRelationshipFieldsAsync(string schemaName)
    {
        if (await FindIdAsync(schemaName) is { } id && await GetDefinitionAsync(id) is { } entity)
        {
            return await DescribeSidesAsync(entity);
        }

        return [];
    }

    private async Task<RelationshipFieldGrainDto[]> DescribeSidesAsync(EntityDefinitionGrainDto entity)
    {
        var fields = new List<RelationshipFieldGrainDto>();
        foreach (var side in entity.References)
        {
            var related = await GetDefinitionAsync(side.RelatedEntityDefinitionId);
            fields.Add(RelationshipFields.Describe(entity, side, related));
        }

        return fields.Where(RelationshipFields.IsUsable).ToArray();
    }

    private async Task<Guid?> FindIdAsync(string schemaName)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IEntityDefinitionRepository>();
        var read = await repository.GetBySchemaNameAsync(schemaName);
        if (read.IsSuccess)
        {
            return read.Value?.Id;
        }

        throw new InvalidOperationException($"Failed to find entity definition '{schemaName}'.");
    }

    private Task<EntityDefinitionGrainDto?> GetDefinitionAsync(Guid id) =>
        GrainFactory.GetGrain<IEntityDefinitionGrain>(id, this.GetPrimaryKeyString()).GetAsync();

    // No base is asked twice, so a chain that loops ends.
    private async Task<EntityDefinitionGrainDto> InheritAsync(EntityDefinitionGrainDto entity)
    {
        var asked = new HashSet<Guid> { entity.Id };
        var result = entity;
        var baseId = entity.ExtendsEntityId;
        while (baseId is { } id && asked.Add(id))
        {
            var found = await GetBaseAsync(entity, id);
            result = Merge(result, found);
            baseId = found.ExtendsEntityId;
        }

        return result;
    }

    private async Task<EntityDefinitionGrainDto> GetBaseAsync(EntityDefinitionGrainDto entity, Guid id) =>
        await GetDefinitionAsync(id)
        ?? throw new InvalidOperationException($"Base chain for entity definition '{entity.SchemaName}' is incomplete.");

    private static EntityDefinitionGrainDto Merge(EntityDefinitionGrainDto own, EntityDefinitionGrainDto inherited) =>
        own with
        {
            Fields = own.Fields.UnionBy(inherited.Fields, FieldName, StringComparer.OrdinalIgnoreCase).ToArray(),
            References = own.References.UnionBy(inherited.References, SideName, StringComparer.OrdinalIgnoreCase).ToArray()
        };

    private static string FieldName(FieldDefinitionGrainDto field) => field.SchemaName;

    private static string SideName(EntityReferenceGrainDto side) => side.SchemaName;
}
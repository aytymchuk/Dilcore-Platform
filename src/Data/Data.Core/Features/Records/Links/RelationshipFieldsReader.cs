using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.MultiTenant.Abstractions;

namespace Dilcore.Data.Core.Features.Records.Links;

/// <summary>The relationship fields of the request's entity. A field of the same name wins over one.</summary>
public class RelationshipFieldsReader
{
    private readonly IGrainFactory _grainFactory;
    private readonly ITenantContext _tenant;
    private readonly EntitySchemaContext _entity;
    private RelationshipFieldGrainDto[]? _fields;

    public RelationshipFieldsReader(IGrainFactory grainFactory, ITenantContext tenant, EntitySchemaContext entity)
    {
        _grainFactory = grainFactory;
        _tenant = tenant;
        _entity = entity;
    }

    public async Task<IReadOnlyList<RelationshipFieldGrainDto>> ReadAsync()
    {
        return _fields ??= await LoadAsync();
    }

    /// <summary>Whether the entity has a field of the name, inherited ones included.</summary>
    public async Task<bool> IsFieldAsync(string entitySchemaName, string name)
    {
        var entity = await Grain().GetBySchemaNameAsync(entitySchemaName);
        return entity is { } && entity.Fields.Any(field => field.SchemaName == name);
    }

    private IEntitySchemaGrain Grain() =>
        _grainFactory.GetGrain<IEntitySchemaGrain>(TenantGrainKey.Format(_tenant.Id));

    private async Task<RelationshipFieldGrainDto[]> LoadAsync()
    {
        var schema = _entity.Schema ?? throw new InvalidOperationException("Entity schema was not loaded.");
        var fields = await Grain().GetRelationshipFieldsAsync(schema.SchemaName);
        var taken = schema.Fields.Select(NameOf).ToHashSet(StringComparer.Ordinal);

        return fields.Where(IsFree).ToArray();

        bool IsFree(RelationshipFieldGrainDto field) => taken.Contains(field.Name) is false;
    }

    private static string NameOf(FieldDefinitionGrainDto field) => field.SchemaName;
}
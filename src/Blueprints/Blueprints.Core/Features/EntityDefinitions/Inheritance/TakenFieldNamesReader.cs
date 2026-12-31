using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Blueprints.Domain.Entities.Fields;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Inheritance;

/// <summary>The top-level field names that a new field of a definition cannot take.</summary>
public class TakenFieldNamesReader
{
    private readonly InheritanceReader _inheritance;

    public TakenFieldNamesReader(InheritanceReader inheritance)
    {
        _inheritance = inheritance;
    }

    public async Task<Result<TakenFieldName[]>> ReadForCreateAsync(Guid? baseId, CancellationToken cancellationToken)
    {
        var family = await _inheritance.ReadNewFamilyAsync(baseId, cancellationToken);
        return ToNames(family);
    }

    /// <summary>The names of the bases, then those of the entities based on the entity.</summary>
    public async Task<Result<TakenFieldName[]>> ReadForUpdateAsync(Guid entityId, CancellationToken cancellationToken)
    {
        var family = await _inheritance.ReadFamilyAsync(entityId, cancellationToken);
        return ToNames(family);
    }

    private static Result<TakenFieldName[]> ToNames(Result<EntityFamily> family)
    {
        if (family.IsFailed)
        {
            return family.ToResult<TakenFieldName[]>();
        }

        var (bases, derived) = family.Value;
        return Result.Ok(bases.SelectMany(BaseNames).Concat(derived.SelectMany(DerivedNames)).ToArray());
    }

    private static IEnumerable<TakenFieldName> BaseNames(EntityDefinition owner) => NamesOf(owner, isDerived: false);

    private static IEnumerable<TakenFieldName> DerivedNames(EntityDefinition owner) => NamesOf(owner, isDerived: true);

    private static IEnumerable<TakenFieldName> NamesOf(EntityDefinition owner, bool isDerived)
    {
        var activeNames = owner.Fields.Select(SchemaNameOf).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var active = owner.Fields.Select(ToActive);
        var retired = owner.RetiredFieldPaths.Where(IsTopLevelRetired).Select(ToRetired);

        return active.Concat(retired);

        bool IsTopLevelRetired(string path) => !path.Contains('.') && !activeNames.Contains(path);
        TakenFieldName ToActive(FieldDefinition field) => ToTakenName(owner, field.SchemaName, isDerived, false);
        TakenFieldName ToRetired(string schemaName) => ToTakenName(owner, schemaName, isDerived, true);
    }

    private static TakenFieldName ToTakenName(
        EntityDefinition owner, string schemaName, bool isDerived, bool isRetired) =>
        new()
        {
            SchemaName = schemaName,
            OwnerDisplayName = owner.DisplayName,
            IsOwnerDerived = isDerived,
            IsRetired = isRetired
        };

    private static string SchemaNameOf(FieldDefinition field) => field.SchemaName;
}
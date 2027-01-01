using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Blueprints.Domain.Entities.Fields;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Inheritance;

/// <summary>The top-level schema names that a new field of a definition cannot take.</summary>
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

    /// <summary>The field names of the bases, then those of the entities based on the entity.</summary>
    internal static IEnumerable<TakenFieldName> FieldNames(EntityFamily family)
    {
        var (bases, derived) = family;
        return bases.SelectMany(BaseFields).Concat(derived.SelectMany(DerivedFields));
    }

    /// <summary>The field names along the chain, and those of removed relationship sides.</summary>
    internal static IEnumerable<TakenFieldName> FieldAndRemovedSideNames(EntityFamily family) =>
        FieldNames(family).Concat(SideNames(family).Where(IsRemoved));

    private static IEnumerable<TakenFieldName> SideNames(EntityFamily family)
    {
        var (bases, derived) = family;
        return bases.SelectMany(BaseSides).Concat(derived.SelectMany(DerivedSides));
    }

    private static bool IsRemoved(TakenFieldName name) => name.IsRetired;

    private static Result<TakenFieldName[]> ToNames(Result<EntityFamily> family)
    {
        if (family.IsFailed)
        {
            return family.ToResult<TakenFieldName[]>();
        }

        return Result.Ok(FieldNames(family.Value).Concat(SideNames(family.Value)).ToArray());
    }

    private static IEnumerable<TakenFieldName> BaseFields(EntityDefinition owner) => FieldsOf(owner, isDerived: false);

    private static IEnumerable<TakenFieldName> DerivedFields(EntityDefinition owner) => FieldsOf(owner, isDerived: true);

    private static IEnumerable<TakenFieldName> BaseSides(EntityDefinition owner) => SidesOf(owner, isDerived: false);

    private static IEnumerable<TakenFieldName> DerivedSides(EntityDefinition owner) => SidesOf(owner, isDerived: true);

    private static IEnumerable<TakenFieldName> FieldsOf(EntityDefinition owner, bool isDerived)
    {
        var active = owner.Fields.Select(SchemaNameOf).ToArray();
        var retired = owner.RetiredFieldPaths.Where(IsTopLevel);
        return NamesOf(owner, active, retired).Select(Mark);

        static bool IsTopLevel(string path) => !path.Contains('.');
        TakenFieldName Mark(TakenFieldName name) => name with { IsOwnerDerived = isDerived };
    }

    private static IEnumerable<TakenFieldName> SidesOf(EntityDefinition owner, bool isDerived)
    {
        var active = owner.References.Select(SideNameOf).ToArray();
        return NamesOf(owner, active, owner.RetiredReferenceSchemaNames).Select(Mark);

        TakenFieldName Mark(TakenFieldName name) => name with { IsOwnerDerived = isDerived, IsRelationship = true };
    }

    private static IEnumerable<TakenFieldName> NamesOf(
        EntityDefinition owner, IReadOnlyList<string> active, IEnumerable<string> retired)
    {
        var removed = retired.Except(active, StringComparer.OrdinalIgnoreCase);
        return active.Select(ToActive).Concat(removed.Select(ToRetired));

        TakenFieldName ToActive(string name) => new() { SchemaName = name, OwnerDisplayName = owner.DisplayName };
        TakenFieldName ToRetired(string name) => ToActive(name) with { IsRetired = true };
    }

    private static string SchemaNameOf(FieldDefinition field) => field.SchemaName;

    private static string SideNameOf(EntityReference side) => side.SchemaName;
}
using Dilcore.Blueprints.Domain;
using Dilcore.Blueprints.Domain.Entities.Fields;

namespace Dilcore.Blueprints.Actors;

/// <summary>
/// Validates the processed field tree after schema name generation/merging.
/// Input-level validation (display names, description, tags) is handled by Contracts validators.
/// </summary>
internal static class EntityDefinitionValidator
{
    private static readonly HashSet<string> ValidFieldTypes =
        Enum.GetNames<FieldType>().ToHashSet(StringComparer.Ordinal);

    private static readonly HashSet<string> ComplexFieldTypes = new(StringComparer.Ordinal)
    {
        nameof(FieldType.Object), nameof(FieldType.Array)
    };

    public static FieldError? ValidateFields(IReadOnlyList<FieldDefinitionGrainDto>? fields)
    {
        if (fields is null)
        {
            return new FieldError(FieldLocation.ListOf(string.Empty), "Fields must not be null.");
        }

        return ValidateFieldsRecursive(fields, EntityDefinitionLimits.MaxTopLevelFields, depth: 1, parent: string.Empty);
    }

    private static FieldError? ValidateFieldsRecursive(
        IReadOnlyList<FieldDefinitionGrainDto> fields,
        int maxCount,
        int depth,
        string parent)
    {
        if (fields.Count > maxCount)
        {
            return new FieldError(
                FieldLocation.ListOf(parent), $"Must not have more than {maxCount} fields at depth {depth}.");
        }

        return fields
            .Select(ValidateCurrentField)
            .FirstOrDefault(error => error is not null);

        FieldError? ValidateCurrentField(FieldDefinitionGrainDto field, int index) =>
            ValidateFieldStructure(field, depth, FieldLocation.At(parent, index));
    }

    private static FieldError? ValidateFieldStructure(FieldDefinitionGrainDto field, int depth, string location)
    {
        var shapeError = ValidateFieldType(field) ?? ValidateFieldNesting(field);
        if (shapeError is not null)
        {
            return new FieldError(location, shapeError);
        }

        return ValidateNestedFields(field, depth, location);
    }

    private static string? ValidateFieldType(FieldDefinitionGrainDto field)
    {
        if (!ValidFieldTypes.Contains(field.Type))
        {
            return $"Field type '{field.Type}' is not valid.";
        }

        return null;
    }

    private static string? ValidateFieldNesting(FieldDefinitionGrainDto field)
    {
        var isComplex = ComplexFieldTypes.Contains(field.Type);

        if (isComplex && field.Fields is not { Length: > 0 })
        {
            return $"Field '{field.DisplayName}' of type {field.Type} must contain at least one nested field.";
        }

        if (!isComplex && field.Fields is { Length: > 0 })
        {
            return $"Field '{field.DisplayName}' of type {field.Type} must not have nested fields.";
        }

        return null;
    }

    private static FieldError? ValidateNestedFields(FieldDefinitionGrainDto field, int depth, string location)
    {
        if (field.Fields is not { Length: > 0 })
        {
            return null;
        }

        if (depth >= EntityDefinitionLimits.MaxNestingDepth)
        {
            return new FieldError(
                location, $"Field nesting depth must not exceed {EntityDefinitionLimits.MaxNestingDepth} levels.");
        }

        return ValidateFieldsRecursive(field.Fields, EntityDefinitionLimits.MaxFieldsPerLevel, depth + 1, location);
    }
}
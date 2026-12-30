using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Blueprints.Domain;
using Dilcore.Results.Abstractions;
using MediatR;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Behaviors;

public sealed class ValidateFieldSchemaNamesBehavior<TRequest>
    : IPipelineBehavior<TRequest, Result<EntityDefinition>>
    where TRequest : IEntityDefinitionFieldsCommand
{
    public Task<Result<EntityDefinition>> Handle(
        TRequest request,
        RequestHandlerDelegate<Result<EntityDefinition>> next,
        CancellationToken cancellationToken)
    {
        var invalid = FindFirstInvalidSchemaName(request.Fields ?? [], string.Empty);

        if (invalid is not null)
        {
            var error = new ValidationError(GetValidationMessage(invalid.Name)) { Path = invalid.Location };
            return Task.FromResult(Result.Fail<EntityDefinition>(error));
        }

        return next(cancellationToken);
    }

    private static InvalidSchemaName? FindFirstInvalidSchemaName(
        IReadOnlyList<FieldDefinitionParameters> fields,
        string parent)
    {
        return fields.Select(FindAt).FirstOrDefault(invalid => invalid is not null);

        InvalidSchemaName? FindAt(FieldDefinitionParameters field, int index) =>
            FindInvalidSchemaName(field, FieldLocation.At(parent, index));
    }

    private static InvalidSchemaName? FindInvalidSchemaName(FieldDefinitionParameters field, string location)
    {
        if (!string.IsNullOrWhiteSpace(field.SchemaName) && !IsValidOrNormalizable(field.SchemaName))
        {
            return new InvalidSchemaName(field.SchemaName, location);
        }

        if (field.Fields is { Count: > 0 })
        {
            return FindFirstInvalidSchemaName(field.Fields, location);
        }

        return null;
    }

    private static bool IsValidOrNormalizable(string schemaName)
    {
        if (SchemaNameGenerator.IsValid(schemaName))
        {
            return true;
        }

        try
        {
            var normalized = SchemaNameGenerator.Generate(schemaName);
            return SchemaNameGenerator.IsValid(normalized);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static string GetValidationMessage(string invalidName)
    {
        if (SchemaNameGenerator.IsReserved(invalidName))
        {
            return $"Field schema name '{invalidName}' is reserved and cannot be used.";
        }

        var reservedNormalized = TryGetReservedNormalizedMessage(invalidName);
        if (reservedNormalized is not null)
        {
            return reservedNormalized;
        }

        return $"Field schema name '{invalidName}' cannot be normalized to a valid camelCase schema name.";
    }

    private static string? TryGetReservedNormalizedMessage(string invalidName)
    {
        try
        {
            return GetReservedNormalizedMessage(invalidName);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static string? GetReservedNormalizedMessage(string invalidName)
    {
        var normalized = SchemaNameGenerator.Generate(invalidName);
        if (!SchemaNameGenerator.IsReserved(normalized))
        {
            return null;
        }

        return $"Field schema name '{invalidName}' normalizes to reserved name '{normalized}' and cannot be used.";
    }
}
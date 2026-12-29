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
        var invalidName = FindFirstInvalidSchemaName(request.Fields ?? []);

        if (invalidName is not null)
        {
            return Task.FromResult(
                Result.Fail<EntityDefinition>(
                    new ValidationError(GetValidationMessage(invalidName))));
        }

        return next(cancellationToken);
    }

    private static string? FindFirstInvalidSchemaName(IReadOnlyList<FieldDefinitionParameters> fields)
    {
        return fields.Select(FindInvalidSchemaName).FirstOrDefault(name => name is not null);
    }

    private static string? FindInvalidSchemaName(FieldDefinitionParameters field)
    {
        if (!string.IsNullOrWhiteSpace(field.SchemaName) && !IsValidOrNormalizable(field.SchemaName))
        {
            return field.SchemaName;
        }

        if (field.Fields is { Count: > 0 })
        {
            return FindFirstInvalidSchemaName(field.Fields);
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
            var normalized = SchemaNameGenerator.Resolve(schemaName, schemaName);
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
        var normalized = SchemaNameGenerator.Resolve(invalidName, invalidName);
        if (!SchemaNameGenerator.IsReserved(normalized))
        {
            return null;
        }

        return $"Field schema name '{invalidName}' normalizes to reserved name '{normalized}' and cannot be used.";
    }
}
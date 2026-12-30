using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Results.Abstractions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions;

internal static class EntityDefinitionGrainResultExtensions
{
    public static IError ToFluentError(
        this EntityDefinitionGrainResult result,
        string notFoundDefaultMessage,
        string validationDefaultMessage,
        string unexpectedDefaultMessage)
    {
        return result.ErrorCode switch
        {
            EntityDefinitionGrainResult.ETagMismatchCode =>
                new ConflictError(result.ErrorMessage ?? "ETag mismatch."),
            EntityDefinitionGrainResult.NotFoundCode =>
                new NotFoundError(result.ErrorMessage ?? notFoundDefaultMessage),
            EntityDefinitionGrainResult.ValidationErrorCode =>
                new ValidationError(result.ErrorMessage ?? validationDefaultMessage),
            _ => result.ToRelationshipError()
                ?? new UnexpectedError(result.ErrorMessage ?? unexpectedDefaultMessage)
        };
    }

    /// <summary>The refusals that have their own error code, so that an app can show them at the right field.</summary>
    public static IError? ToRelationshipError(this EntityDefinitionGrainResult result) => result.ErrorCode switch
    {
        EntityDefinitionGrainResult.NameTakenCode =>
            NameTaken(result, ProblemDetailsConstants.RelationshipNameTaken),
        EntityDefinitionGrainResult.RelatedNameTakenCode =>
            NameTaken(result, ProblemDetailsConstants.RelatedRelationshipNameTaken),
        EntityDefinitionGrainResult.RetiredSchemaNameCode =>
            RetiredSchemaName(result, ProblemDetailsConstants.RelationshipSchemaNameRetired),
        EntityDefinitionGrainResult.RelatedRetiredSchemaNameCode =>
            RetiredSchemaName(result, ProblemDetailsConstants.RelatedRelationshipSchemaNameRetired),
        EntityDefinitionGrainResult.SchemaNameTakenCode => SchemaNameTaken(result, "schemaName"),
        EntityDefinitionGrainResult.RelatedSchemaNameTakenCode => SchemaNameTaken(result, "reverseSchemaName"),
        _ => null
    };

    private static ConflictError NameTaken(EntityDefinitionGrainResult result, string code) =>
        new(result.ErrorMessage ?? "The relationship name is taken.", code) { Path = result.ErrorPath };

    // Said at the input, as a taken schema name of a field is.
    private static ValidationError SchemaNameTaken(EntityDefinitionGrainResult result, string property)
    {
        var path = result.ErrorPath is { } reference ? $"{reference}.{property}" : property;
        return new ValidationError(result.ErrorMessage ?? "The relationship schema name is taken.") { Path = path };
    }

    private static ValidationError RetiredSchemaName(EntityDefinitionGrainResult result, string code) =>
        new(result.ErrorMessage ?? "The relationship schema name cannot be used again.", code)
        {
            Path = result.ErrorPath
        };
}
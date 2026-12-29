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
            EntityDefinitionGrainResult.NameTakenCode =>
                new ConflictError(result.ErrorMessage ?? "The relationship name is taken."),
            EntityDefinitionGrainResult.NotFoundCode =>
                new NotFoundError(result.ErrorMessage ?? notFoundDefaultMessage),
            EntityDefinitionGrainResult.ValidationErrorCode =>
                new ValidationError(result.ErrorMessage ?? validationDefaultMessage),
            _ => new UnexpectedError(result.ErrorMessage ?? unexpectedDefaultMessage)
        };
    }
}
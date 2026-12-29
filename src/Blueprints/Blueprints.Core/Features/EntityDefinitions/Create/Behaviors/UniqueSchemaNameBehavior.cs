using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Domain;
using Dilcore.Results.Abstractions;
using MediatR;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Create.Behaviors;

public sealed class UniqueSchemaNameBehavior
    : IPipelineBehavior<CreateEntityDefinitionCommand, Result<EntityDefinition>>
{
    private readonly IEntityDefinitionRepository _repository;

    public UniqueSchemaNameBehavior(IEntityDefinitionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<EntityDefinition>> Handle(
        CreateEntityDefinitionCommand request,
        RequestHandlerDelegate<Result<EntityDefinition>> next,
        CancellationToken cancellationToken)
    {
        var schemaNameResult = ResolveSchemaName(request);
        if (schemaNameResult.IsFailed)
        {
            return Result.Fail<EntityDefinition>(schemaNameResult.Errors);
        }

        var uniquenessError = await CheckUniquenessAsync(schemaNameResult.Value, cancellationToken);
        if (uniquenessError is not null)
        {
            return uniquenessError;
        }

        return await next(cancellationToken);
    }

    private static Result<string> ResolveSchemaName(CreateEntityDefinitionCommand request)
    {
        var schemaNameResult = SchemaNameGenerator.SafeResolve(request.SchemaName, request.DisplayName);
        if (schemaNameResult.IsFailed)
        {
            return schemaNameResult;
        }

        if (SchemaNameGenerator.IsValid(schemaNameResult.Value))
        {
            return schemaNameResult;
        }

        return Result.Fail<string>(
            new ValidationError(
                $"Schema name '{schemaNameResult.Value}' is not valid. Entity schema names must be camelCase starting with a lowercase letter and cannot use reserved names."));
    }

    private async Task<Result<EntityDefinition>?> CheckUniquenessAsync(string schemaName, CancellationToken cancellationToken)
    {
        var existsResult = await _repository.ExistsBySchemaNameAsync(schemaName, cancellationToken);
        if (existsResult.IsFailed)
        {
            return Result.Fail<EntityDefinition>(existsResult.Errors);
        }

        if (!existsResult.Value)
        {
            return null;
        }

        return Result.Fail<EntityDefinition>(
            new ConflictError(
                $"An entity definition with schema name '{schemaName}' already exists.",
                ProblemDetailsConstants.EntitySchemaNameTaken));
    }
}
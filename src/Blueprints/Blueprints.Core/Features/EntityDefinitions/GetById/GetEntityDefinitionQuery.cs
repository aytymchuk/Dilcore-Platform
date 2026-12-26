namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.GetById;

public record GetEntityDefinitionQuery(Guid Id) : IQuery<EntityDefinition>;

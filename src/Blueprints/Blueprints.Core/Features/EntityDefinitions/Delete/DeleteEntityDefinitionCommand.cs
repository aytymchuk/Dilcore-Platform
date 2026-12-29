using Dilcore.Blueprints.Core.Abstractions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete;

public record DeleteEntityDefinitionCommand(Guid Id) : ICommand, IEntityModelChange;
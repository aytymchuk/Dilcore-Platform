namespace Dilcore.Blueprints.Core.Abstractions;

/// <summary>
/// A command that creates or deletes an entity, or changes what one entity holds about another. Such commands
/// of one workspace run one at a time, from their first check to their save.
/// </summary>
public interface IEntityModelChange;
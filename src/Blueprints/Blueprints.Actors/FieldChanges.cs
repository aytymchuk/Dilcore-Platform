namespace Dilcore.Blueprints.Actors;

internal record FieldChanges(IReadOnlyList<string> Added, IReadOnlyList<string> Removed);

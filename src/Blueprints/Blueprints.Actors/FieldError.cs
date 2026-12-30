namespace Dilcore.Blueprints.Actors;

/// <summary>Why a tree of fields is refused, and where in it.</summary>
internal record FieldError(string Path, string Message);
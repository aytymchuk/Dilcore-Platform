namespace Dilcore.Blueprints.Actors;

/// <summary>A field with its path of schema names and its location by positions.</summary>
internal record FieldEntry(string Path, string Location, FieldDefinitionGrainDto Field);
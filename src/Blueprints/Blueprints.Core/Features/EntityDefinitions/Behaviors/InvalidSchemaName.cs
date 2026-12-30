namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Behaviors;

/// <summary>A given schema name that cannot be used, and where its field is.</summary>
internal record InvalidSchemaName(string Name, string Location);
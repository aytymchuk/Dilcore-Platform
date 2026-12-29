namespace Dilcore.Blueprints.Domain.Tests;

/// <param name="SchemaName">Null when the API cannot generate one from the name.</param>
public record SchemaNameExample(string Name, string? SchemaName);
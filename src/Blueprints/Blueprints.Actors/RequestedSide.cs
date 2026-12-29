namespace Dilcore.Blueprints.Actors;

/// <summary>What the caller asked for on the other side of a new relationship.</summary>
internal sealed record RequestedSide(string? SchemaName, string? Name, string? Description);
namespace Dilcore.WebApp.Bff.Features.Blueprints.AddRelationship;

/// <summary>A new relationship as the app sends it.</summary>
internal sealed record AddRelationshipRequest(
    string? Type,
    Guid EntityId,
    string? SchemaName,
    string? Name,
    string? Description,
    string? ReverseSchemaName,
    string? ReverseName,
    string? ReverseDescription);
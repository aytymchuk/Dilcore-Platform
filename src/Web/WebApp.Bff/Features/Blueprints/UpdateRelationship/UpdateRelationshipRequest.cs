using System.Text.Json.Serialization;

namespace Dilcore.WebApp.Bff.Features.Blueprints.UpdateRelationship;

/// <summary>The texts of a relationship, with the version of the entity they were read from.</summary>
internal sealed record UpdateRelationshipRequest(
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] long ETag,
    string? Name,
    string? Description,
    string? ReverseName,
    string? ReverseDescription);
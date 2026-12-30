using System.Text.Json.Serialization;

namespace Dilcore.WebApp.Bff.Features.Blueprints.UpdateEntity;

internal sealed record UpdateEntityRequest(
    string? Name,
    string? Description,
    List<string>? Tags,
    bool BaseOnly,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] long ETag,
    List<EntityFieldRequest?>? Fields);
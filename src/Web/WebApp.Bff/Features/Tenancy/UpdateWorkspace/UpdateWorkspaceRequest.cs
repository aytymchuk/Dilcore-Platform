using System.Text.Json.Serialization;

namespace Dilcore.WebApp.Bff.Features.Tenancy.UpdateWorkspace;

internal sealed record UpdateWorkspaceRequest(
    string? Name,
    string? Description,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] long ETag);
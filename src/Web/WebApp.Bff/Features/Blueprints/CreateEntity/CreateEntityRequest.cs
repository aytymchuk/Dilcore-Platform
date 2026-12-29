namespace Dilcore.WebApp.Bff.Features.Blueprints.CreateEntity;

internal sealed record CreateEntityRequest(
    string? Name,
    string? SchemaName,
    string? Description,
    bool BaseOnly,
    Guid? BasedOn);
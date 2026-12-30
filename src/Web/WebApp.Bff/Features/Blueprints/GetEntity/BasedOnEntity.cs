namespace Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;

/// <summary>The entity another one is based on.</summary>
/// <param name="Name">Empty when it could not be read after a change.</param>
internal sealed record BasedOnEntity(Guid Id, string Name);
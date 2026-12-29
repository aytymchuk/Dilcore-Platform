namespace Dilcore.WebApp.Bff.Features.Blueprints.ListBases;

/// <param name="FieldCount">The fields an entity based on this one gets, those of its own bases included.</param>
internal sealed record BaseChoice(Guid Id, string Name, int FieldCount);
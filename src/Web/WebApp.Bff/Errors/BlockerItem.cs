namespace Dilcore.WebApp.Bff.Errors;

internal sealed record BlockerItem(Guid Id, string Name, string Kind, Guid? RelatedId, string? RelatedName);
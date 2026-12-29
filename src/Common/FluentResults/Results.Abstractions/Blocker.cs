namespace Dilcore.Results.Abstractions;

/// <summary>One thing that stands in the way of a change, so that an app can link to it.</summary>
public record Blocker(Guid Id, string Name, string Kind, Guid? RelatedId = null, string? RelatedName = null);
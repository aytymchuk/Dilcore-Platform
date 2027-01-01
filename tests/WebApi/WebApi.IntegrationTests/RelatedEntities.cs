namespace Dilcore.WebApi.IntegrationTests;

/// <summary>Two related entities and the names of the two sides.</summary>
public record RelatedEntities(string Source, string Target, Guid TargetId, string Forward, string Reverse);
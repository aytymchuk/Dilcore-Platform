namespace Dilcore.Data.Core.Features.Records.Links;

/// <summary>A record id of a request, with the path it was sent at.</summary>
public record SentId(Guid Id, string Path);
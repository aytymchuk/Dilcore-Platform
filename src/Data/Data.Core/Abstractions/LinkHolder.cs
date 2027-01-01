namespace Dilcore.Data.Core.Abstractions;

/// <summary>A record and the record it links to.</summary>
public record LinkHolder(Guid Id, Guid TargetId);
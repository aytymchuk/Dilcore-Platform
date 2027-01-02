namespace Dilcore.Data.Core.Abstractions;

/// <summary>
/// The records of <c>EntitySchemaName</c> that have to link to the record being written, and no others.
/// Each keeps the link under <c>LinkName</c>. <c>Field</c> is the name the request used.
/// </summary>
public record InboundLinks(string Field, string EntitySchemaName, string LinkName, IReadOnlyList<Guid> Ids);
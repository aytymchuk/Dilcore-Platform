namespace Dilcore.Data.Actors.Abstractions;

/// <summary>
/// The records of <c>EntitySchemaName</c> that have to link to the record being written, and no others.
/// Each keeps the link under <c>LinkName</c>. <c>Field</c> is the name the request used.
/// </summary>
[GenerateSerializer]
[Immutable]
[Alias("Dilcore.Data.Actors.Abstractions.InboundLinkSet")]
public sealed record InboundLinkSet(
    [property: Id(0)] string Field,
    [property: Id(1)] string EntitySchemaName,
    [property: Id(2)] string LinkName,
    [property: Id(3)] Guid[] Ids);
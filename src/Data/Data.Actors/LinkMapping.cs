using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Abstractions;
using FluentResults;

namespace Dilcore.Data.Actors;

internal static class LinkMapping
{
    public static InboundLinks[] ToInbound(InboundLinkSet[] sets) => sets.Select(ToInboundLinks).ToArray();

    public static void ThrowIfLinkRefused(ResultBase result)
    {
        if (result.Errors.OfType<LinkTakenError>().FirstOrDefault() is { } taken)
        {
            throw new LinkRefusedException(new LinkRefusal { Field = taken.Field, IsTaken = true });
        }

        if (result.Errors.OfType<LinkMissingError>().FirstOrDefault() is { } missing)
        {
            throw new LinkRefusedException(new LinkRefusal { Field = missing.Field, Id = missing.Id });
        }
    }

    private static InboundLinks ToInboundLinks(InboundLinkSet set) =>
        new(set.Field, set.EntitySchemaName, set.LinkName, set.Ids);
}
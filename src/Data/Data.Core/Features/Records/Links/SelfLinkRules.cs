using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Results.Abstractions;

namespace Dilcore.Data.Core.Features.Records.Links;

/// <summary>
/// A record of a self relationship can be named by both sides of one write. The sides then have to agree on whether
/// the record links to itself.
/// </summary>
internal static class SelfLinkRules
{
    public static IEnumerable<ValidationError> Check(string entitySchemaName, Guid id, IReadOnlyList<SentLink> sent)
    {
        var own = sent.Where(IsOwn).ToArray();
        return own.Where(IsComputed).SelectMany(CheckOne);

        bool IsOwn(SentLink link) => IsToItself(link, entitySchemaName);
        IEnumerable<ValidationError> CheckOne(SentLink computed) => Check(id, computed, own);
    }

    private static IEnumerable<ValidationError> Check(Guid id, SentLink computed, IReadOnlyList<SentLink> sent)
    {
        var stored = sent.FirstOrDefault(link => IsOtherSide(link, computed));
        if (stored is { } && Names(stored, id) != Names(computed, id))
        {
            yield return Contradiction(computed, stored);
        }
    }

    // Side names are unique only within one entity, so both have to lead back to the entity of the record.
    private static bool IsToItself(SentLink link, string entitySchemaName) =>
        string.Equals(link.Field.RelatedEntitySchemaName, entitySchemaName, StringComparison.OrdinalIgnoreCase);

    private static bool IsComputed(SentLink link) => link.Field.IsStored is false;

    private static bool IsOtherSide(SentLink stored, SentLink computed) =>
        stored.Field.IsStored
        && stored.Field.Name == computed.Field.CounterpartName
        && stored.Field.CounterpartName == computed.Field.Name;

    private static bool Names(SentLink link, Guid id) => link.Ids.Any(sent => sent.Id == id);

    private static ValidationError Contradiction(SentLink computed, SentLink stored) =>
        RecordErrors.At(
            computed.Field.Name,
            $"The value does not agree with '{stored.Field.Name}' on whether the record links to itself.");
}
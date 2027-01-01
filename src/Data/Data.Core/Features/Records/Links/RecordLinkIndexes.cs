using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Data.Core.Abstractions;
using FluentResults;

namespace Dilcore.Data.Core.Features.Records.Links;

/// <summary>Makes sure that every link field a write touches is indexed, before the write.</summary>
public class RecordLinkIndexes
{
    private readonly IRecordLinkRepository _repository;

    public RecordLinkIndexes(IRecordLinkRepository repository)
    {
        _repository = repository;
    }

    /// <summary>The links the entity stores, and those of related entities that the request writes.</summary>
    public async Task<Result> EnsureAsync(
        string entitySchemaName, IReadOnlyList<RelationshipFieldGrainDto> fields, IReadOnlyList<SentLink> sent,
        CancellationToken cancellationToken)
    {
        var stored = fields.Where(IsStored).Select(ToOwnIndex);
        var related = sent.Select(FieldOf).Where(IsComputed).Select(ToRelatedIndex);
        var results = new List<Result>();
        foreach (var (entity, link, isUnique) in stored.Concat(related))
        {
            results.Add(await _repository.EnsureIndexAsync(entity, link, isUnique, cancellationToken));
        }

        return Result.Merge(results.ToArray());

        (string Entity, string Link, bool IsUnique) ToOwnIndex(RelationshipFieldGrainDto field) =>
            (entitySchemaName, field.Name, field.IsOneToOne);
    }

    private static bool IsStored(RelationshipFieldGrainDto field) => field.IsStored;

    private static bool IsComputed(RelationshipFieldGrainDto field) => field.IsStored is false;

    private static RelationshipFieldGrainDto FieldOf(SentLink link) => link.Field;

    private static (string Entity, string Link, bool IsUnique) ToRelatedIndex(RelationshipFieldGrainDto field) =>
        (field.RelatedEntitySchemaName, field.CounterpartName!, field.IsOneToOne);
}
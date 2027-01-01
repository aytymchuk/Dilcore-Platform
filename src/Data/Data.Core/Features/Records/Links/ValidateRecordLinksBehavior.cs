using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Abstractions;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Results.Abstractions;
using FluentResults;
using MediatR;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Links;

/// <summary>
/// Checks the relationship fields: record ids that the related entity has records with. Errors are kept for the
/// field validation, so that all are answered together.
/// </summary>
public class ValidateRecordLinksBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, Result<TResponse>>
    where TRequest : IRecordWriteRequest
{
    private readonly RelationshipFieldsReader _fields;
    private readonly IRecordLinkRepository _repository;
    private readonly RecordLinkIndexes _indexes;
    private readonly RecordLinksContext _context;

    public ValidateRecordLinksBehavior(
        RelationshipFieldsReader fields,
        IRecordLinkRepository repository,
        RecordLinkIndexes indexes,
        RecordLinksContext context)
    {
        _fields = fields;
        _repository = repository;
        _indexes = indexes;
        _context = context;
    }

    public async Task<Result<TResponse>> Handle(
        TRequest request,
        RequestHandlerDelegate<Result<TResponse>> next,
        CancellationToken cancellationToken)
    {
        var prepared = await PrepareAsync(request, cancellationToken);
        if (prepared.IsFailed)
        {
            return prepared.ToResult<TResponse>();
        }

        return await next(cancellationToken);
    }

    private async Task<Result> PrepareAsync(TRequest request, CancellationToken cancellationToken)
    {
        var fields = await _fields.ReadAsync();
        var errors = new List<ValidationError>();
        var sent = new SentLinkReader(errors).Read(request.Sent, fields);
        var checkedLinks = await CheckExistingAsync(sent, errors, cancellationToken);
        if (checkedLinks.IsFailed)
        {
            return checkedLinks;
        }

        await CheckSidesAsync(request, sent, errors);
        Keep(sent, errors);
        return await EnsureIndexesAsync(request, fields, sent, errors, cancellationToken);
    }

    // A refused write must not leave an index behind: a unique one would constrain what is stored.
    private async Task<Result> EnsureIndexesAsync(
        TRequest request,
        IReadOnlyList<RelationshipFieldGrainDto> fields,
        List<SentLink> sent,
        List<ValidationError> errors,
        CancellationToken cancellationToken)
    {
        if (errors.Count == 0)
        {
            return await _indexes.EnsureAsync(request.EntitySchemaName, fields, sent, cancellationToken);
        }

        return Result.Ok();
    }

    private async Task CheckSidesAsync(TRequest request, List<SentLink> sent, List<ValidationError> errors)
    {
        if (request.ChangedId is { } id)
        {
            errors.AddRange(SelfLinkRules.Check(request.EntitySchemaName, id, sent));
        }

        foreach (var link in sent.Where(IsComputed))
        {
            await RefuseFieldAsync(link.Field, errors);
        }
    }

    // Names saved before fields and relationships shared them can be both. Writing the link would replace the values.
    private async Task RefuseFieldAsync(RelationshipFieldGrainDto field, List<ValidationError> errors)
    {
        if (await _fields.IsFieldAsync(field.RelatedEntitySchemaName, field.CounterpartName!))
        {
            errors.Add(RecordErrors.At(
                field.Name,
                $"'{field.CounterpartName}' of entity '{field.RelatedEntitySchemaName}' is a field."));
        }
    }

    private async Task<Result> CheckExistingAsync(
        List<SentLink> sent, List<ValidationError> errors, CancellationToken cancellationToken)
    {
        var result = Result.Ok();
        var links = new Queue<SentLink>(sent.Where(HasIds));
        while (result.IsSuccess && links.TryDequeue(out var link))
        {
            result = await CheckAsync(link, errors, cancellationToken);
        }

        return result;
    }

    private async Task<Result> CheckAsync(
        SentLink link, List<ValidationError> errors, CancellationToken cancellationToken)
    {
        var ids = link.Ids.Select(IdOf).Distinct().ToArray();
        var found = await _repository.FindExistingAsync(
            link.Field.RelatedEntitySchemaName, ids, cancellationToken);
        if (found.IsFailed)
        {
            return found.ToResult();
        }

        var existing = found.Value.ToHashSet();
        errors.AddRange(link.Ids.Where(IsMissing).Select(Missing));
        return Result.Ok();

        bool IsMissing(SentId sentId) => existing.Contains(sentId.Id) is false;
    }

    private void Keep(List<SentLink> sent, List<ValidationError> errors)
    {
        var own = new JObject();
        foreach (var link in sent.Where(IsStored))
        {
            own[link.Field.Name] = ToValue(link);
        }

        _context.Own = own;
        _context.Inbound = sent.Where(IsComputed).Select(ToInbound).ToArray();
        _context.Errors = errors;
    }

    private static JToken ToValue(SentLink link) =>
        link.Ids.Count == 0 ? JValue.CreateNull() : ExtendedJson.Uuid(link.Ids[0].Id);

    private static InboundLinkSet ToInbound(SentLink link) =>
        new(
            link.Field.Name,
            link.Field.RelatedEntitySchemaName,
            link.Field.CounterpartName!,
            link.Ids.Select(IdOf).Distinct().ToArray());

    private static ValidationError Missing(SentId sent) =>
        RecordErrors.At(sent.Path, $"Record '{sent.Id:D}' was not found.");

    private static bool HasIds(SentLink link) => link.Ids.Count > 0;

    private static bool IsStored(SentLink link) => link.Field.IsStored;

    private static bool IsComputed(SentLink link) => link.Field.IsStored is false;

    private static Guid IdOf(SentId sent) => sent.Id;
}
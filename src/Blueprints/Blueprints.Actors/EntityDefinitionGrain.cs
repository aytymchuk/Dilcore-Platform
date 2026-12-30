using System.Globalization;
using Dilcore.Blueprints.Domain;
using Dilcore.Blueprints.Domain.Entities;
using Dilcore.MultiTenant.Abstractions;
using Microsoft.Extensions.Logging;

namespace Dilcore.Blueprints.Actors;

public partial class EntityDefinitionGrain : Grain, IEntityDefinitionGrain
{
    private readonly IPersistentState<EntityDefinitionState> _state;
    private readonly ILogger<EntityDefinitionGrain> _logger;
    private readonly TimeProvider _timeProvider;

    internal FieldChanges? LastFieldChanges { get; private set; }

    public EntityDefinitionGrain(
        [PersistentState("entityDefinition", SiloBuilderExtensions.StoreName)]
        IPersistentState<EntityDefinitionState> state,
        ILogger<EntityDefinitionGrain> logger,
        TimeProvider timeProvider)
    {
        _state = state;
        _logger = logger;
        _timeProvider = timeProvider;
    }

    public override Task OnActivateAsync(CancellationToken cancellationToken)
    {
        _logger.LogEntityDefinitionGrainActivating(this.GetPrimaryKey());
        return base.OnActivateAsync(cancellationToken);
    }

    public override Task OnDeactivateAsync(DeactivationReason reason, CancellationToken cancellationToken)
    {
        _logger.LogEntityDefinitionGrainDeactivating(this.GetPrimaryKey(), reason.ToString());
        return base.OnDeactivateAsync(reason, cancellationToken);
    }

    public async Task<EntityDefinitionGrainResult> CreateAsync(CreateEntityDefinitionGrainCommand command)
    {
        var grainId = this.GetPrimaryKey();

        if (_state.State.IsCreated)
        {
            _logger.LogEntityDefinitionAlreadyExists(grainId);
            return EntityDefinitionGrainResult.AlreadyExists($"Entity definition '{grainId}' already exists.");
        }

        try
        {
            return await CreateEntityDefinitionAsync(command, grainId);
        }
        catch (ArgumentException ex)
        {
            RollbackCreateStateAfterReferenceFailure(grainId, _state.State.SchemaName);
            return Refuse(ex);
        }
    }

    public Task<EntityDefinitionGrainDto?> GetAsync()
    {
        if (!_state.State.IsCreated)
        {
            _logger.LogEntityDefinitionNotFound(this.GetPrimaryKey());
            return Task.FromResult<EntityDefinitionGrainDto?>(null);
        }

        return Task.FromResult<EntityDefinitionGrainDto?>(_state.State.ToGrainDto());
    }

    public async Task<EntityDefinitionGrainResult> UpdateAsync(UpdateEntityDefinitionGrainCommand command)
    {
        var grainId = this.GetPrimaryKey();
        var preconditionError = ValidateVersion(command.ETag, grainId);
        if (preconditionError is not null)
        {
            return preconditionError;
        }

        try
        {
            return await UpdateEntityDefinitionAsync(command, grainId);
        }
        catch (ArgumentException ex)
        {
            return Refuse(ex);
        }
    }

    public async Task<EntityDefinitionGrainResult> DeleteAsync()
    {
        var grainId = this.GetPrimaryKey();

        if (!_state.State.IsCreated)
        {
            _logger.LogEntityDefinitionNotFound(grainId);
            return EntityDefinitionGrainResult.NotFound($"Entity definition '{grainId}' does not exist.");
        }

        return await DeleteCreatedEntityAsync(grainId);
    }

    public async Task<EntityDefinitionGrainResult> AddReferenceAsync(AddEntityReferenceGrainCommand command)
    {
        var grainId = this.GetPrimaryKey();

        if (!_state.State.IsCreated)
        {
            _logger.LogEntityDefinitionNotFound(grainId);
            return EntityDefinitionGrainResult.NotFound($"Entity definition '{grainId}' does not exist.");
        }

        var addResult = await TryAddReferenceToStateAsync(command, grainId);
        if (addResult.Error is not null)
        {
            return addResult.Error;
        }

        return await PersistAddedReferenceAsync(command, addResult.Reference!, grainId);
    }

    public async Task<EntityDefinitionGrainResult> RemoveReferenceAsync(RemoveEntityReferenceGrainCommand command)
    {
        var grainId = this.GetPrimaryKey();

        if (!_state.State.IsCreated)
        {
            _logger.LogEntityDefinitionNotFound(grainId);
            return EntityDefinitionGrainResult.NotFound($"Entity definition '{grainId}' does not exist.");
        }

        return await RemoveExistingReferenceAsync(command, grainId);
    }

    private static EntityDefinitionGrainResult Refuse(ArgumentException cause) =>
        EntityDefinitionGrainResult.Validation(cause.Message, (cause as FieldSchemaNameException)?.Path);

    private async Task<EntityDefinitionGrainResult> CreateEntityDefinitionAsync(
        CreateEntityDefinitionGrainCommand command,
        Guid grainId)
    {
        var fields = FieldSchemaProcessor.GenerateSchemaNames(command.Fields);
        var schemaResolution = ResolveCreateSchemaName(command);
        if (schemaResolution.Error is not null)
        {
            return schemaResolution.Error;
        }

        var fieldError = ValidateCreateFields(fields, command.TakenFieldNames);
        if (fieldError is not null)
        {
            return fieldError;
        }

        StageCreatedState(command, grainId, schemaResolution.SchemaName!, fields);
        return await CompleteCreateAsync(command, schemaResolution.SchemaName!, grainId);
    }

    private static (EntityDefinitionGrainResult? Error, string? SchemaName) ResolveCreateSchemaName(
        CreateEntityDefinitionGrainCommand command)
    {
        var schemaNameResult = SchemaNameGenerator.SafeResolve(command.SchemaName, command.DisplayName);
        if (schemaNameResult.IsFailed)
        {
            return (EntityDefinitionGrainResult.Validation(schemaNameResult.Errors[0].Message), null);
        }

        return ValidateResolvedCreateSchemaName(schemaNameResult.Value);
    }

    private static (EntityDefinitionGrainResult? Error, string? SchemaName) ValidateResolvedCreateSchemaName(
        string entitySchemaName)
    {
        if (!SchemaNameGenerator.IsValid(entitySchemaName))
        {
            return (EntityDefinitionGrainResult.Validation(
                $"Schema name '{entitySchemaName}' is not valid. Entity schema names must be camelCase starting with a lowercase letter and cannot use reserved names."), null);
        }

        return (null, entitySchemaName);
    }

    private static EntityDefinitionGrainResult? ValidateCreateFields(
        List<FieldDefinitionGrainDto> fields, IReadOnlyList<TakenFieldName> taken)
    {
        var fieldError = EntityDefinitionValidator.ValidateFields(fields)
            ?? FieldSchemaProcessor.ValidateSchemaNames(fields)
            ?? TakenFieldNameRules.FindTaken(fields, [], taken);

        if (fieldError is not null)
        {
            return EntityDefinitionGrainResult.Validation(fieldError.Message, fieldError.Path);
        }

        return null;
    }

    private void StageCreatedState(
        CreateEntityDefinitionGrainCommand command,
        Guid grainId,
        string entitySchemaName,
        List<FieldDefinitionGrainDto> fields)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        _state.State.Id = grainId;
        _state.State.SchemaName = entitySchemaName;
        _state.State.DisplayName = command.DisplayName;
        _state.State.Description = command.Description;
        _state.State.IsAbstract = command.IsAbstract;
        _state.State.ExtendsEntityId = command.ExtendsEntityId;
        _state.State.Fields = fields;
        _state.State.Tags = command.Tags.ToList();
        _state.State.CreatedAt = now;
        _state.State.UpdatedAt = now;
        _state.State.IsCreated = true;
    }

    private async Task<EntityDefinitionGrainResult> CompleteCreateAsync(
        CreateEntityDefinitionGrainCommand command,
        string entitySchemaName,
        Guid grainId)
    {
        var addRefsResult = await AddForwardReferencesToStateAsync(command.References, entitySchemaName, grainId);
        if (!addRefsResult.IsSuccess)
        {
            RollbackCreateStateAfterReferenceFailure(grainId, entitySchemaName);
            return addRefsResult;
        }

        var reverseFailure = await TryAddReverseReferencesFromCreateAsync(command.References, entitySchemaName, grainId);
        if (reverseFailure is not null)
        {
            return reverseFailure;
        }

        return await PersistCreatedEntityAsync(grainId);
    }

    private async Task<EntityDefinitionGrainResult> PersistCreatedEntityAsync(Guid grainId)
    {
        await WriteOrUndoAsync(UndoCreateAsync);
        _logger.LogEntityDefinitionCreated(grainId, _state.State.SchemaName);
        return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto());
    }

    private async Task<EntityDefinitionGrainResult?> TryAddReverseReferencesFromCreateAsync(
        EntityReferenceGrainParameter[] references,
        string entitySchemaName,
        Guid grainId)
    {
        var (reverseResult, _) = await AddReverseReferencesFromCreateAsync(references, entitySchemaName, grainId);
        if (reverseResult.IsSuccess)
        {
            return null;
        }

        _logger.LogEntityDefinitionCreateReverseReferenceFailed(
            grainId,
            entitySchemaName,
            reverseResult.ErrorMessage ?? "Failed to add reverse reference.");
        RollbackCreateStateAfterReferenceFailure(grainId, entitySchemaName);
        return reverseResult;
    }

    private async Task<EntityDefinitionGrainResult> AddForwardReferencesToStateAsync(
        EntityReferenceGrainParameter[] references,
        string entitySchemaName,
        Guid grainId)
    {
        if (references is null or { Length: 0 })
        {
            return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto());
        }

        var addError = await AddForwardReferenceAtIndexAsync(references, entitySchemaName, grainId, 0);
        if (addError is not null)
        {
            return addError;
        }

        return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto());
    }

    private async Task<EntityDefinitionGrainResult?> AddForwardReferenceAtIndexAsync(
        EntityReferenceGrainParameter[] references,
        string entitySchemaName,
        Guid grainId,
        int index)
    {
        if (index >= references.Length)
        {
            return null;
        }

        var addError = await AddForwardReferenceAsync(references[index], entitySchemaName, grainId);
        if (addError is not null)
        {
            return addError.AtReference(index);
        }

        return await AddForwardReferenceAtIndexAsync(references, entitySchemaName, grainId, index + 1);
    }

    private async Task<EntityDefinitionGrainResult?> AddForwardReferenceAsync(
        EntityReferenceGrainParameter reference,
        string entitySchemaName,
        Guid grainId)
    {
        var targetDto = await ReadRelatedEntityAsync(reference.RelatedEntityDefinitionId, grainId);
        if (targetDto is null)
        {
            return EntityDefinitionGrainResult.Validation(
                $"Referenced entity definition '{reference.RelatedEntityDefinitionId}' does not exist.");
        }

        var addRefCommand = reference.ToAddReferenceCommand(targetDto.SchemaName).AsDeclaringSide();
        return AddForwardReferenceForTarget(
            addRefCommand with { RelatedEntityDisplayName = targetDto.DisplayName }, grainId);
    }

    // A grain cannot call itself, so an entity that refers to itself reads its own state.
    private Task<EntityDefinitionGrainDto?> ReadRelatedEntityAsync(Guid relatedEntityId, Guid grainId)
    {
        if (relatedEntityId == grainId)
        {
            return Task.FromResult<EntityDefinitionGrainDto?>(_state.State.ToGrainDto());
        }

        return GetRelatedGrain(relatedEntityId).GetAsync();
    }

    private EntityDefinitionGrainResult? AddForwardReferenceForTarget(
        AddEntityReferenceGrainCommand addRefCommand,
        Guid grainId)
    {
        if (addRefCommand.RelatedEntityDefinitionId == grainId)
        {
            return AddSelfReference(addRefCommand, grainId).Error;
        }

        return AddExternalForwardReference(addRefCommand);
    }

    private EntityDefinitionGrainResult? AddExternalForwardReference(AddEntityReferenceGrainCommand addRefCommand)
    {
        var (validationError, refDto) = ValidateAndCreateReferenceDto(addRefCommand);
        if (validationError is not null || refDto is null)
        {
            return validationError ?? EntityDefinitionGrainResult.Validation("Failed to create reference.");
        }

        _state.State.References.Add(refDto);
        return null;
    }

    private async Task<(EntityDefinitionGrainResult Result, List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)>? AddedReverseRefs)> AddReverseReferencesFromCreateAsync(
        EntityReferenceGrainParameter[] references,
        string entitySchemaName,
        Guid grainId)
    {
        if (references is null or { Length: 0 })
        {
            return (EntityDefinitionGrainResult.Success(_state.State.ToGrainDto()), null);
        }

        var collection = await CollectReverseReferencesFromCreateAsync(references, entitySchemaName, grainId);
        return await FinishReverseReferencesFromCreateAsync(collection, grainId);
    }

    private async Task<(List<EntityDefinitionGrainResult> Errors, List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)> AddedReverseRefs)>
        CollectReverseReferencesFromCreateAsync(
            EntityReferenceGrainParameter[] references,
            string entitySchemaName,
            Guid grainId)
    {
        var errors = new List<EntityDefinitionGrainResult>();
        var addedReverseRefs = new List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)>();
        var consumedForwardReferenceIndexes = new HashSet<int>();
        _createdSides.Clear();

        await ProcessReverseReferenceAtIndexAsync(
            references, 0, entitySchemaName, grainId, errors, addedReverseRefs, consumedForwardReferenceIndexes);

        return (errors, addedReverseRefs);
    }

    private async Task ProcessReverseReferenceAtIndexAsync(
        EntityReferenceGrainParameter[] references, int index, string entitySchemaName, Guid grainId,
        List<EntityDefinitionGrainResult> errors,
        List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)> addedReverseRefs,
        HashSet<int> consumedForwardReferenceIndexes)
    {
        if (index >= references.Length)
        {
            return;
        }

        var failuresBefore = errors.Count;
        await ProcessOneReverseReferenceFromCreateAsync(
            references[index], entitySchemaName, grainId, errors, addedReverseRefs, consumedForwardReferenceIndexes);
        MarkNewFailures(errors, failuresBefore, index);
        await ProcessReverseReferenceAtIndexAsync(
            references, index + 1, entitySchemaName, grainId, errors, addedReverseRefs, consumedForwardReferenceIndexes);
    }

    private static void MarkNewFailures(
        List<EntityDefinitionGrainResult> errors, int failuresBefore, int referenceIndex)
    {
        for (var failure = failuresBefore; failure < errors.Count; failure++)
        {
            errors[failure] = errors[failure].AtReference(referenceIndex);
        }
    }

    private async Task ProcessOneReverseReferenceFromCreateAsync(
        EntityReferenceGrainParameter reference, string entitySchemaName, Guid grainId, List<EntityDefinitionGrainResult> errors,
        List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)> addedReverseRefs,
        HashSet<int> consumedForwardReferenceIndexes)
    {
        if (reference.RelatedEntityDefinitionId == grainId)
        {
            return;
        }

        try
        {
            await TryAddReverseReferenceOnTargetAsync(
                reference, entitySchemaName, grainId, errors, addedReverseRefs, consumedForwardReferenceIndexes);
        }
        catch (Exception ex)
        {
            errors.Add(EntityDefinitionGrainResult.Validation($"'{reference.RelatedEntityDefinitionId}': {ex.Message}"));
        }
    }

    private async Task TryAddReverseReferenceOnTargetAsync(
        EntityReferenceGrainParameter reference,
        string entitySchemaName,
        Guid grainId,
        List<EntityDefinitionGrainResult> errors,
        List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)> addedReverseRefs,
        HashSet<int> consumedForwardReferenceIndexes)
    {
        var targetId = reference.RelatedEntityDefinitionId;
        var index = FindUnconsumedForwardReferenceIndex(targetId, consumedForwardReferenceIndexes);
        if (index < 0)
        {
            errors.Add(EntityDefinitionGrainResult.Validation(
                $"'{targetId}': Failed to match forward reference for reverse schema update."));
            return;
        }

        await AddReverseReferenceForIndexAsync(
            index, reference, entitySchemaName, grainId, errors, addedReverseRefs, consumedForwardReferenceIndexes);
    }

    private async Task AddReverseReferenceForIndexAsync(
        int index, EntityReferenceGrainParameter reference,
        string entitySchemaName,
        Guid grainId,
        List<EntityDefinitionGrainResult> errors,
        List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)> addedReverseRefs, HashSet<int> consumedForwardReferenceIndexes)
    {
        var targetId = reference.RelatedEntityDefinitionId;
        var reverseResult = await GetRelatedGrain(targetId).AddReferenceAsync(
            ToRequestedReverse(index, reference, entitySchemaName, grainId));
        if (reverseResult.IsSuccess)
        {
            consumedForwardReferenceIndexes.Add(index);
            var schemaName = ResolveReverseSchemaName(reverseResult.Entity, grainId, entitySchemaName);
            addedReverseRefs.Add(RememberCreatedSide((index, targetId, schemaName), reverseResult.Entity));
            return;
        }

        errors.Add(DescribeReverseFailure(targetId, reverseResult));
    }

    private static EntityDefinitionGrainResult DescribeReverseFailure(Guid targetId, EntityDefinitionGrainResult result)
    {
        var related = result.AsRelated();
        // A taken name says whose it is, and the app shows that message as it is.
        var saysWhose = related.NamesHolder || related.ErrorCode == EntityDefinitionGrainResult.RelatedNameTakenCode;
        if (saysWhose)
        {
            return related;
        }

        var message = $"'{targetId}': {result.ErrorMessage ?? "Failed to add reverse reference."}";
        if (related.IsAboutRelatedSide)
        {
            return related with { ErrorMessage = message };
        }

        return EntityDefinitionGrainResult.Validation(message);
    }

    private AddEntityReferenceGrainCommand ToRequestedReverse(
        int index,
        EntityReferenceGrainParameter reference,
        string entitySchemaName,
        Guid grainId) =>
        ToReverse(
            _state.State.References[index].ToReverseCommand(entitySchemaName, grainId),
            reference.ReverseSide(),
            ChainOfCreatedReverse(reference, grainId));

    private async Task<(EntityDefinitionGrainResult Result, List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)>? AddedReverseRefs)>
        FinishReverseReferencesFromCreateAsync(
            (List<EntityDefinitionGrainResult> Errors, List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)> AddedReverseRefs) collection,
            Guid grainId)
    {
        if (collection.Errors.Count > 0)
        {
            await CompensateAddedReverseReferencesAsync(collection.AddedReverseRefs, grainId);
            // The first refusal alone, so that its message, code and reference stay about one thing.
            return (collection.Errors[0], null);
        }

        ApplyReverseSchemaNames(collection.AddedReverseRefs);
        return (EntityDefinitionGrainResult.Success(_state.State.ToGrainDto()), collection.AddedReverseRefs);
    }

    private async Task CompensateAddedReverseReferencesAsync(
        List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)> addedReverseRefs,
        Guid grainId)
    {
        await CompensateReverseReferenceAtIndexAsync(addedReverseRefs, grainId, 0);
    }

    private async Task CompensateReverseReferenceAtIndexAsync(
        List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)> addedReverseRefs,
        Guid grainId,
        int index)
    {
        if (index >= addedReverseRefs.Count)
        {
            return;
        }

        var (_, targetGrainId, schemaName) = addedReverseRefs[index];
        await TryCompensateReverseReferenceAsync(grainId, targetGrainId, schemaName);
        await CompensateReverseReferenceAtIndexAsync(addedReverseRefs, grainId, index + 1);
    }

    private async Task TryCompensateReverseReferenceAsync(Guid grainId, Guid targetGrainId, string schemaName)
    {
        try
        {
            var targetGrain = GetRelatedGrain(targetGrainId);
            await targetGrain.RemoveReferenceAsync(
                new RemoveEntityReferenceGrainCommand
                {
                    SchemaName = schemaName,
                    SkipReverseReference = true,
                    KeepsNameFree = true
                });
        }
        catch (Exception ex)
        {
            _logger.LogEntityDefinitionReverseReferenceCompensationFailed(ex, grainId, targetGrainId, schemaName);
        }
    }

    private void ApplyReverseSchemaNames(
        List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)> addedReverseRefs)
    {
        ApplyReverseSchemaNameAtIndex(addedReverseRefs, 0);
    }

    private void ApplyReverseSchemaNameAtIndex(
        List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)> addedReverseRefs,
        int index)
    {
        if (index >= addedReverseRefs.Count)
        {
            return;
        }

        ApplyReverseSchemaName(addedReverseRefs[index]);
        ApplyReverseSchemaNameAtIndex(addedReverseRefs, index + 1);
    }

    private void ApplyReverseSchemaName(
        (int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName) addedReverseRef)
    {
        var (forwardReferenceIndex, _, schemaName) = addedReverseRef;
        if (forwardReferenceIndex < 0 || forwardReferenceIndex >= _state.State.References.Count)
        {
            return;
        }

        var existing = _state.State.References[forwardReferenceIndex];
        _state.State.References.RemoveAt(forwardReferenceIndex);
        _state.State.References.Insert(forwardReferenceIndex, existing with { ReverseSchemaName = schemaName });
    }

    private void RollbackCreateStateAfterReferenceFailure(Guid grainId, string entitySchemaName)
    {
        try
        {
            // Create writes are deferred until the end of CreateAsync.
            // Reset staged state so this activation does not retain a phantom created entity.
            _state.State = new EntityDefinitionState();
        }
        catch (Exception ex)
        {
            _logger.LogEntityDefinitionCreateRollbackFailed(ex, grainId, entitySchemaName);
        }
    }

    private EntityDefinitionGrainResult? ValidateVersion(long eTag, Guid grainId)
    {
        if (!_state.State.IsCreated)
        {
            _logger.LogEntityDefinitionNotFound(grainId);
            return EntityDefinitionGrainResult.NotFound($"Entity definition '{grainId}' does not exist.");
        }

        if (eTag != _state.State.ETag)
        {
            _logger.LogEntityDefinitionETagMismatch(grainId, _state.State.ETag, eTag);
            return EntityDefinitionGrainResult.ETagMismatch(
                $"ETag mismatch for entity definition '{grainId}'. Expected {_state.State.ETag}, got {eTag}.");
        }

        return null;
    }

    private async Task<EntityDefinitionGrainResult> UpdateEntityDefinitionAsync(
        UpdateEntityDefinitionGrainCommand command,
        Guid grainId)
    {
        var newFields = MergeUpdatedFields(command.Fields);
        var fieldError = ValidateUpdatedFields(newFields, command.TakenFieldNames);
        if (fieldError is not null)
        {
            return fieldError;
        }

        LastFieldChanges = FieldSchemaProcessor.ComputeChanges(_state.State.Fields, newFields);
        ApplyUpdatedState(command, newFields);
        await WriteOrUndoAsync(KeepRelatedAsync);
        _logger.LogEntityDefinitionUpdated(grainId, _state.State.SchemaName);

        return EntityDefinitionGrainResult.Success(
            _state.State.ToGrainDto(), LastFieldChanges.Added, LastFieldChanges.Removed);
    }

    // An update that sends no fields keeps them. Only an empty list removes them all.
    private List<FieldDefinitionGrainDto> MergeUpdatedFields(FieldDefinitionGrainDto[]? incoming)
    {
        if (incoming is null)
        {
            return _state.State.Fields;
        }

        return FieldSchemaProcessor.MergeWithExisting(incoming, _state.State.Fields, _state.State.RetiredFieldPaths);
    }

    private EntityDefinitionGrainResult? ValidateUpdatedFields(
        List<FieldDefinitionGrainDto> newFields, IReadOnlyList<TakenFieldName> taken)
    {
        var fieldError = FieldSafetyRules.FindChangedType(newFields, _state.State.Fields)
            ?? FieldSafetyRules.FindRetiredName(newFields, _state.State.RetiredFieldPaths)
            ?? EntityDefinitionValidator.ValidateFields(newFields)
            ?? FieldSchemaProcessor.ValidateSchemaNames(newFields)
            ?? TakenFieldNameRules.FindTaken(newFields, _state.State.Fields, taken);

        if (fieldError is not null)
        {
            return EntityDefinitionGrainResult.Validation(fieldError.Message, fieldError.Path);
        }

        return null;
    }

    private void ApplyUpdatedState(UpdateEntityDefinitionGrainCommand command, List<FieldDefinitionGrainDto> newFields)
    {
        if (!string.IsNullOrEmpty(command.DisplayName))
        {
            _state.State.DisplayName = command.DisplayName;
        }

        _state.State.Description = command.Description;
        _state.State.IsAbstract = command.IsAbstract;
        _state.State.RetiredFieldPaths = FieldSafetyRules.Retire(
            _state.State.Fields, newFields, _state.State.RetiredFieldPaths);
        _state.State.Fields = newFields;
        _state.State.Tags = command.Tags.ToList();
        _state.State.TouchUpdatedAt(_timeProvider);
    }

    private async Task<EntityDefinitionGrainResult> DeleteCreatedEntityAsync(Guid grainId)
    {
        var dto = _state.State.ToGrainDto();
        if (dto.References.Any(PointsElsewhere))
        {
            return EntityDefinitionGrainResult.Validation("Cannot delete entity definition while references exist.");
        }

        _state.State.IsCreated = false;
        await _state.ClearStateAsync();

        _logger.LogEntityDefinitionDeleted(grainId, dto.SchemaName);
        DeactivateOnIdle();

        return EntityDefinitionGrainResult.Success(dto);

        bool PointsElsewhere(EntityReferenceGrainDto side) => side.RelatedEntityDefinitionId != grainId;
    }

    private async Task<(EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Reference)> TryAddReferenceToStateAsync(
        AddEntityReferenceGrainCommand command,
        Guid grainId)
    {
        if (!command.SkipReverseReference)
        {
            return await AddReferenceWithReverseAsync(command.AsDeclaringSide(), grainId);
        }

        return AddReferenceWithoutReverse(command);
    }

    private async Task<(EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Reference)> AddReferenceWithReverseAsync(
        AddEntityReferenceGrainCommand command,
        Guid grainId)
    {
        if (command.RelatedEntityDefinitionId == grainId)
        {
            return AddSelfReference(command, grainId);
        }

        return await AddExternalReferenceWithReverseAsync(command, grainId);
    }

    private (EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Reference) AddSelfReference(
        AddEntityReferenceGrainCommand command,
        Guid grainId)
    {
        var capacityError = EnsureCanAddReferences(2);
        if (capacityError is not null)
        {
            return (capacityError, null);
        }

        return CreateAndStoreSelfReference(command, grainId);
    }

    // The declaring side is staged before its counterpart is named, so the two never share a schema name.
    // It stays first, which is how older one-to-one self-relationships tell the owner.
    private (EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Reference) CreateAndStoreSelfReference(
        AddEntityReferenceGrainCommand command,
        Guid grainId)
    {
        var (error, forward) = AddReferenceWithoutReverse(command);
        if (forward is null)
        {
            return (error, null);
        }

        return StoreSelfCounterpart(forward, command, grainId);
    }

    private (EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Reference) StoreSelfCounterpart(
        EntityReferenceGrainDto forward,
        AddEntityReferenceGrainCommand command,
        Guid grainId)
    {
        var reverseCommand = ToReverse(
            forward.ToReverseCommand(_state.State.SchemaName, grainId), command.ReverseSide(), command.Chain);
        var (error, reverse) = AddReferenceWithoutReverse(reverseCommand);
        var index = _state.State.References.IndexOf(forward);
        if (reverse is null)
        {
            _state.State.References.RemoveAt(index);
            return (error?.AsRelated(), null);
        }

        var linked = forward with { ReverseSchemaName = reverse.SchemaName };
        _state.State.References[index] = linked;
        return (null, linked);
    }

    private async Task<(EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Reference)> AddExternalReferenceWithReverseAsync(
        AddEntityReferenceGrainCommand command,
        Guid grainId)
    {
        var (validationError, forwardRefDto) = ValidateAndCreateReferenceDto(command);
        if (validationError is not null || forwardRefDto is null)
        {
            return (validationError ?? EntityDefinitionGrainResult.Validation("Failed to create reference."), null);
        }

        return await StoreExternalReferenceWithReverseAsync(command, grainId, forwardRefDto);
    }

    private async Task<(EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Reference)> StoreExternalReferenceWithReverseAsync(
        AddEntityReferenceGrainCommand command,
        Guid grainId,
        EntityReferenceGrainDto forwardRefDto)
    {
        var chain = command.RelatedChain.Including(grainId, _state.State.DisplayName, forwardRefDto);
        var reverseCommand = ToReverse(
            forwardRefDto.ToReverseCommand(_state.State.SchemaName, grainId), command.ReverseSide(), chain);
        var reverseResult = await AddRemoteReverseReferenceAsync(command.RelatedEntityDefinitionId, reverseCommand);
        if (!reverseResult.IsSuccess)
        {
            return (reverseResult, null);
        }

        var reverseSchemaName = ResolveReverseSchemaName(reverseResult.Entity, grainId, _state.State.SchemaName);
        var reference = forwardRefDto with { ReverseSchemaName = reverseSchemaName };
        _state.State.References.Add(reference);
        return (null, reference);
    }

    private (EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Reference) AddReferenceWithoutReverse(
        AddEntityReferenceGrainCommand command)
    {
        var (validationError, forwardRefDto) = ValidateAndCreateReferenceDto(command);
        if (validationError is not null || forwardRefDto is null)
        {
            return (validationError ?? EntityDefinitionGrainResult.Validation("Failed to create reference."), null);
        }

        _state.State.References.Add(forwardRefDto);
        return (null, forwardRefDto);
    }

    private async Task<EntityDefinitionGrainResult> PersistAddedReferenceAsync(
        AddEntityReferenceGrainCommand command,
        EntityReferenceGrainDto reference,
        Guid grainId)
    {
        _state.State.TouchUpdatedAt(_timeProvider);
        await WriteOrUndoAsync(UndoAsync);
        _logger.LogEntityDefinitionReferenceAdded(grainId, reference.SchemaName);

        return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto());

        Task UndoAsync() => UndoAddAsync(command, reference, grainId);
    }

    private async Task<EntityDefinitionGrainResult> RemoveExistingReferenceAsync(
        RemoveEntityReferenceGrainCommand command,
        Guid grainId)
    {
        var index = _state.State.References.FindIndexBySchemaName(command.SchemaName);
        if (index < 0)
        {
            return EntityDefinitionGrainResult.NotFound(
                $"Reference with schema name '{command.SchemaName}' does not exist on this entity.");
        }

        return await RemoveBothSidesAsync(command, _state.State.References[index], grainId);
    }

    private async Task<EntityDefinitionGrainResult> RemoveBothSidesAsync(
        RemoveEntityReferenceGrainCommand command,
        EntityReferenceGrainDto removedReference,
        Guid grainId)
    {
        var counterpart = await FindExternalCounterpartAsync(command, removedReference, grainId);
        var reverseError = await RemoveCounterpartAsync(removedReference.RelatedEntityDefinitionId, counterpart);
        if (reverseError is not null)
        {
            return reverseError;
        }

        return await PersistRemovedReferenceAsync(command, removedReference, counterpart, grainId);
    }

    private async Task<EntityReferenceGrainDto?> FindExternalCounterpartAsync(
        RemoveEntityReferenceGrainCommand command,
        EntityReferenceGrainDto removedReference,
        Guid grainId)
    {
        var keepsOtherSide = command.SkipReverseReference || removedReference.RelatedEntityDefinitionId == grainId;
        if (keepsOtherSide)
        {
            return null;
        }

        var target = await GetRelatedGrain(removedReference.RelatedEntityDefinitionId).GetAsync();
        return target?.References.FindCounterpart(removedReference, grainId, _state.State.SchemaName);
    }

    private async Task<EntityDefinitionGrainResult?> RemoveCounterpartAsync(
        Guid targetId,
        EntityReferenceGrainDto? counterpart)
    {
        if (counterpart is null)
        {
            return null;
        }

        var reverseResult = await GetRelatedGrain(targetId).RemoveReferenceAsync(
            new RemoveEntityReferenceGrainCommand { SchemaName = counterpart.SchemaName, SkipReverseReference = true });
        return MapReverseRemovalResult(reverseResult);
    }

    private static EntityDefinitionGrainResult? MapReverseRemovalResult(EntityDefinitionGrainResult reverseResult)
    {
        if (!reverseResult.IsSuccess && reverseResult.ErrorCode != EntityDefinitionGrainResult.NotFoundCode)
        {
            return EntityDefinitionGrainResult.Validation(
                reverseResult.ErrorMessage ?? "Failed to remove reverse reference.");
        }

        return null;
    }

    private async Task<EntityDefinitionGrainResult> PersistRemovedReferenceAsync(
        RemoveEntityReferenceGrainCommand command,
        EntityReferenceGrainDto removedReference,
        EntityReferenceGrainDto? counterpart,
        Guid grainId)
    {
        _state.State.References.Remove(removedReference);
        RetireRemovedName(command, removedReference.SchemaName);
        RemoveSelfReverseReferenceIfNeeded(command, removedReference, grainId);

        _state.State.TouchUpdatedAt(_timeProvider);
        await WriteOrUndoAsync(UndoAsync);
        LogRemovedReferences(command, removedReference, grainId);

        return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto(), removedReference);

        Task UndoAsync() => RestoreCounterpartAsync(removedReference.RelatedEntityDefinitionId, counterpart);
    }

    private void RetireRemovedName(RemoveEntityReferenceGrainCommand command, string schemaName)
    {
        if (command.KeepsNameFree)
        {
            return;
        }

        _state.State.Retire(schemaName);
    }

    private void RemoveSelfReverseReferenceIfNeeded(
        RemoveEntityReferenceGrainCommand command,
        EntityReferenceGrainDto removedReference,
        Guid grainId)
    {
        if (command.SkipReverseReference || removedReference.RelatedEntityDefinitionId != grainId)
        {
            return;
        }

        RemoveSelfReverseReference(removedReference, grainId);
    }

    private void RemoveSelfReverseReference(EntityReferenceGrainDto removedReference, Guid grainId)
    {
        var reverseSchemaName = removedReference.ReverseSchemaName ?? _state.State.SchemaName;
        var reverseIndex = _state.State.References.FindIndex(r =>
            r.RelatedEntityDefinitionId == grainId
            && r.SchemaName.Equals(reverseSchemaName, StringComparison.OrdinalIgnoreCase)
            && string.Equals(r.ReverseSchemaName, removedReference.SchemaName, StringComparison.OrdinalIgnoreCase));
        RemoveReferenceAtIndexIfFound(reverseIndex);
    }

    private void RemoveReferenceAtIndexIfFound(int reverseIndex)
    {
        if (reverseIndex >= 0)
        {
            _state.State.Retire(_state.State.References[reverseIndex].SchemaName);
            _state.State.References.RemoveAt(reverseIndex);
        }
    }

    private void LogRemovedReferences(
        RemoveEntityReferenceGrainCommand command,
        EntityReferenceGrainDto removedReference,
        Guid grainId)
    {
        _logger.LogEntityDefinitionReferenceRemoved(grainId, command.SchemaName);
        LogSelfReverseReferenceRemoved(command, removedReference, grainId);
    }

    private void LogSelfReverseReferenceRemoved(
        RemoveEntityReferenceGrainCommand command,
        EntityReferenceGrainDto removedReference,
        Guid grainId)
    {
        if (command.SkipReverseReference || removedReference.RelatedEntityDefinitionId != grainId)
        {
            return;
        }

        _logger.LogEntityDefinitionReferenceRemoved(grainId, removedReference.ReverseSchemaName ?? _state.State.SchemaName);
    }

    private async Task<EntityDefinitionGrainResult> AddRemoteReverseReferenceAsync(
        Guid relatedEntityDefinitionId,
        AddEntityReferenceGrainCommand reverseCommand)
    {
        var targetGrain = GetRelatedGrain(relatedEntityDefinitionId);
        var reverseResult = await targetGrain.AddReferenceAsync(reverseCommand);
        return MapRemoteReverseReferenceResult(reverseResult);
    }

    private static EntityDefinitionGrainResult MapRemoteReverseReferenceResult(EntityDefinitionGrainResult reverseResult)
    {
        if (reverseResult is { IsSuccess: true, Entity: { } entity })
        {
            return EntityDefinitionGrainResult.Success(entity);
        }

        return MapRemoteReverseRefusal(reverseResult);
    }

    private static EntityDefinitionGrainResult MapRemoteReverseRefusal(EntityDefinitionGrainResult refusal)
    {
        var related = refusal.AsRelated();
        if (related.IsAboutRelatedSide)
        {
            return related;
        }

        return EntityDefinitionGrainResult.Validation(refusal.ErrorMessage ?? "Failed to add reverse reference.");
    }

    private static string ResolveReverseSchemaName(
        EntityDefinitionGrainDto? entity,
        Guid grainId,
        string entitySchemaName)
    {
        if (entity?.References is not { Length: > 0 })
        {
            return entitySchemaName;
        }

        return ResolveMatchedReverseSchemaName(entity, grainId, entitySchemaName);
    }

    private static string ResolveMatchedReverseSchemaName(
        EntityDefinitionGrainDto entity,
        Guid grainId,
        string entitySchemaName)
    {
        var match = entity.References
            .Where(r => r.RelatedEntityDefinitionId == grainId && r.RelatedEntitySchemaName == entitySchemaName)
            .LastOrDefault();
        if (match is not null)
        {
            return match.SchemaName;
        }

        return ResolveFallbackReverseSchemaName(entity, grainId, entitySchemaName);
    }

    private static string ResolveFallbackReverseSchemaName(
        EntityDefinitionGrainDto entity,
        Guid grainId,
        string entitySchemaName)
    {
        var fallback = entity.References
            .Where(r => r.RelatedEntityDefinitionId == grainId)
            .LastOrDefault();
        return fallback?.SchemaName ?? entitySchemaName;
    }

    private int FindUnconsumedForwardReferenceIndex(
        Guid targetGrainId,
        HashSet<int> consumedForwardReferenceIndexes) =>
        FindUnconsumedForwardReferenceIndex(targetGrainId, consumedForwardReferenceIndexes, 0);

    private int FindUnconsumedForwardReferenceIndex(
        Guid targetGrainId,
        HashSet<int> consumedForwardReferenceIndexes,
        int index)
    {
        if (index >= _state.State.References.Count)
        {
            return -1;
        }

        if (IsUnconsumedForwardReference(index, targetGrainId, consumedForwardReferenceIndexes))
        {
            return index;
        }

        return FindUnconsumedForwardReferenceIndex(targetGrainId, consumedForwardReferenceIndexes, index + 1);
    }

    private bool IsUnconsumedForwardReference(
        int index,
        Guid targetGrainId,
        HashSet<int> consumedForwardReferenceIndexes)
    {
        var current = _state.State.References[index];
        var hasNoReverseSchemaName = string.IsNullOrEmpty(current.ReverseSchemaName);
        if (!hasNoReverseSchemaName)
        {
            return false;
        }

        return current.RelatedEntityDefinitionId == targetGrainId
            && !consumedForwardReferenceIndexes.Contains(index);
    }

    private EntityDefinitionGrainResult? EnsureCanAddReferences(int additionsNeeded)
    {
        if (_state.State.References.Count + additionsNeeded > EntityDefinitionLimits.MaxReferencesPerEntity)
        {
            return EntityDefinitionGrainResult.Validation(
                $"Entity definition cannot have more than {EntityDefinitionLimits.MaxReferencesPerEntity} relationships.");
        }

        return null;
    }

    private (EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Dto) ValidateAndCreateReferenceDto(
        AddEntityReferenceGrainCommand command)
    {
        if (_state.State.References.Count >= EntityDefinitionLimits.MaxReferencesPerEntity)
        {
            return (EntityDefinitionGrainResult.Validation(
                $"Entity definition cannot have more than {EntityDefinitionLimits.MaxReferencesPerEntity} relationships."), null);
        }

        var (schemaNameError, referenceSchemaName) = ResolveReferenceSchemaName(command);
        if (schemaNameError is not null)
        {
            return (schemaNameError, null);
        }

        return CreateNamedReferenceDto(referenceSchemaName!, command);
    }

    private (EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Dto) CreateNamedReferenceDto(
        string schemaName,
        AddEntityReferenceGrainCommand command)
    {
        var (nameError, name) = ResolveReferenceName(command);
        if ((nameError ?? FindSchemaNameHolder(command)) is { } refusal)
        {
            return (refusal, null);
        }

        var reference = EntityReferenceCommandExtensions.ToEntityReferenceGrainDto(schemaName, command);
        return (null, reference with { Name = name });
    }

    private (EntityDefinitionGrainResult? Error, string? SchemaName) ResolveReferenceSchemaName(AddEntityReferenceGrainCommand command)
    {
        if (string.IsNullOrWhiteSpace(command.SchemaName))
        {
            var generatedSchemaName = EntityReferenceSchemaNameExtensions.GenerateReferenceSchemaName(
                _state.State.SchemaName,
                command.RelatedEntitySchemaName);

            return FindUniqueReferenceSchemaName(generatedSchemaName, command.Chain);
        }

        return ResolveExplicitReferenceSchemaName(command);
    }

    private (EntityDefinitionGrainResult? Error, string? SchemaName) ResolveExplicitReferenceSchemaName(
        AddEntityReferenceGrainCommand command)
    {
        var schemaNameResult = SchemaNameGenerator.SafeResolve(command.SchemaName, command.RelatedEntitySchemaName);
        if (schemaNameResult.IsFailed)
        {
            return (EntityDefinitionGrainResult.Validation(schemaNameResult.Errors[0].Message), null);
        }

        return ResolveRequestedReferenceSchemaName(command, schemaNameResult.Value);
    }

    private (EntityDefinitionGrainResult? Error, string? SchemaName) ResolveRequestedReferenceSchemaName(
        AddEntityReferenceGrainCommand command,
        string schemaName)
    {
        var asksForRetiredName = command.IsSchemaNameSuggested == false && _state.State.IsRetired(schemaName);
        if (asksForRetiredName)
        {
            return (EntityDefinitionGrainResult.RetiredSchemaName(
                $"Reference schema name '{schemaName}' was used by a removed relationship and cannot be used again."), null);
        }

        return FindUniqueReferenceSchemaName(schemaName, command.Chain);
    }

    private (EntityDefinitionGrainResult? Error, string? SchemaName) FindUniqueReferenceSchemaName(
        string baseSchemaName, ReferenceChain chain)
    {
        if (!SchemaNameGenerator.IsValid(baseSchemaName))
        {
            return (EntityDefinitionGrainResult.Validation(
                $"Reference schema name '{baseSchemaName}' is not valid. Schema names must be camelCase starting with a lowercase letter and cannot use reserved names."), null);
        }

        if (IsSchemaNameUsed(baseSchemaName, chain))
        {
            return (null, FindFreeNumberedName(baseSchemaName, chain));
        }

        return (null, baseSchemaName);
    }

    // There are only so many taken names, so counting up always reaches a free one. Cut names can repeat
    // between numbers, which is why the count of taken names is no upper limit.
    private string FindFreeNumberedName(string baseSchemaName, ReferenceChain chain)
    {
        var suffix = 2;
        while (IsUnusable(NumberedName(baseSchemaName, suffix), chain))
        {
            suffix++;
        }

        return NumberedName(baseSchemaName, suffix);
    }

    private bool IsUnusable(string schemaName, ReferenceChain chain) =>
        SchemaNameGenerator.IsValid(schemaName) == false || IsSchemaNameUsed(schemaName, chain);

    private bool IsSchemaNameUsed(string schemaName, ReferenceChain chain) =>
        _state.State.IsTaken(schemaName) || chain.FindBySchemaName(schemaName) is { };

    private static string NumberedName(string baseSchemaName, int suffix)
    {
        var number = suffix.ToString(CultureInfo.InvariantCulture);
        var room = EntityDefinitionLimits.SchemaNameMaxLength - number.Length;
        return $"{baseSchemaName[..Math.Min(baseSchemaName.Length, room)]}{number}";
    }

    private IEntityDefinitionGrain GetRelatedGrain(Guid entityDefinitionId)
    {
        return GrainFactory.GetGrain<IEntityDefinitionGrain>(
            entityDefinitionId,
            TenantGrainKey.Format(ReadTenantId()));
    }

    private Guid ReadTenantId()
    {
        this.GetPrimaryKey(out var keyExtension);
        return TenantGrainKey.ParseTenantId(keyExtension);
    }
}
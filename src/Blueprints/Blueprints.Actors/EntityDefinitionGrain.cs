using Dilcore.Blueprints.Domain;
using Microsoft.Extensions.Logging;

namespace Dilcore.Blueprints.Actors;

public partial class EntityDefinitionGrain : Grain, IEntityDefinitionGrain
{
    private const string CrossEntityViaRelationshipGrainMessage =
        "Cross-entity operations must go through IEntityRelationshipGrain.";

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

        EnsureNoExternalReferences(command.References, grainId);
        return await SafeCreateAsync(command, grainId);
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

        return await SafeUpdateAsync(command, grainId);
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

        EnsureSingleEntityAdd(command, grainId);
        return await ExecuteSingleEntityAddAsync(command, grainId);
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

    private async Task<EntityDefinitionGrainResult> SafeCreateAsync(
        CreateEntityDefinitionGrainCommand command,
        Guid grainId)
    {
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

    private async Task<EntityDefinitionGrainResult> SafeUpdateAsync(
        UpdateEntityDefinitionGrainCommand command,
        Guid grainId)
    {
        try
        {
            return await UpdateEntityDefinitionAsync(command, grainId);
        }
        catch (ArgumentException ex)
        {
            return Refuse(ex);
        }
    }

    private static EntityDefinitionGrainResult Refuse(ArgumentException cause) =>
        EntityDefinitionGrainResult.Validation(cause.Message, (cause as FieldSchemaNameException)?.Path);

    private static void EnsureNoExternalReferences(EntityReferenceGrainParameter[]? references, Guid grainId)
    {
        if (references is null or { Length: 0 })
        {
            return;
        }

        if (references.Any(IsExternal))
        {
            throw new InvalidOperationException(CrossEntityViaRelationshipGrainMessage);
        }

        bool IsExternal(EntityReferenceGrainParameter reference) =>
            reference.RelatedEntityDefinitionId != grainId;
    }

    private static void EnsureSingleEntityAdd(AddEntityReferenceGrainCommand command, Guid grainId)
    {
        var isCrossEntity = command.SkipReverseReference == false && command.RelatedEntityDefinitionId != grainId;
        if (isCrossEntity)
        {
            throw new InvalidOperationException(CrossEntityViaRelationshipGrainMessage);
        }
    }

    private async Task<EntityDefinitionGrainResult> CreateEntityDefinitionAsync(
        CreateEntityDefinitionGrainCommand command,
        Guid grainId)
    {
        var fields = FieldSchemaProcessor.GenerateSchemaNames(command.Fields, command.HeldFieldNames(grainId));
        var schemaResolution = RelationshipCreatePlanner.ResolveCreateSchemaName(command);
        if (schemaResolution.Error is not null)
        {
            return schemaResolution.Error;
        }

        var fieldError = RelationshipCreatePlanner.ValidateCreateFields(fields, command.TakenFieldNames);
        if (fieldError is not null)
        {
            return fieldError;
        }

        StageCreatedState(command, grainId, schemaResolution.SchemaName!, fields);
        return await CompleteCreateAsync(command, schemaResolution.SchemaName!, grainId);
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
        var selfError = AddSelfReferencesForCreate(command.References, entitySchemaName, grainId);
        if (selfError is not null)
        {
            RollbackCreateStateAfterReferenceFailure(grainId, entitySchemaName);
            return selfError;
        }

        await WriteCreateOrResetAsync();
        _logger.LogEntityDefinitionCreated(grainId, _state.State.SchemaName);
        return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto());
    }

    private EntityDefinitionGrainResult? AddSelfReferencesForCreate(
        EntityReferenceGrainParameter[]? references,
        string entitySchemaName,
        Guid grainId)
    {
        if (references is null or { Length: 0 })
        {
            return null;
        }

        var index = 0;
        EntityDefinitionGrainResult? error = null;
        while (index < references.Length && error is null)
        {
            error = AddSingleSelfReferenceForCreate(references[index], entitySchemaName, grainId)?.AtReference(index);
            index++;
        }

        return error;
    }

    private EntityDefinitionGrainResult? AddSingleSelfReferenceForCreate(
        EntityReferenceGrainParameter reference,
        string entitySchemaName,
        Guid grainId)
    {
        var addCommand = reference.ToAddReferenceCommand(entitySchemaName).AsDeclaringSide() with
        {
            RelatedEntityDisplayName = _state.State.DisplayName
        };
        return AddSelfReference(addCommand, grainId).Error;
    }

    private void RollbackCreateStateAfterReferenceFailure(Guid grainId, string entitySchemaName)
    {
        try
        {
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
        var taken = TakenByOthers(command.TakenFieldNames);
        var newFields = MergeUpdatedFields(command.Fields, taken);
        var fieldError = ValidateUpdatedFields(newFields, taken);
        if (fieldError is not null)
        {
            return fieldError;
        }

        LastFieldChanges = FieldSchemaProcessor.ComputeChanges(_state.State.Fields, newFields);
        ApplyUpdatedState(command, newFields);
        await WriteOrReloadAsync();
        _logger.LogEntityDefinitionUpdated(grainId, _state.State.SchemaName);

        return EntityDefinitionGrainResult.Success(
            _state.State.ToGrainDto(), LastFieldChanges.Added, LastFieldChanges.Removed);
    }

    // The names of this entity's relationships, then those along its chain.
    private TakenFieldName[] TakenByOthers(IReadOnlyList<TakenFieldName> alongChain)
    {
        var own = OwnSchemaNames.OfRelationships(
            _state.State.DisplayName, _state.State.References, _state.State.RetiredReferenceSchemaNames);
        return [.. own, .. alongChain];
    }

    // An update that sends no fields keeps them. Only an empty list removes them all.
    private List<FieldDefinitionGrainDto> MergeUpdatedFields(
        FieldDefinitionGrainDto[]? incoming, IReadOnlyList<TakenFieldName> taken)
    {
        if (incoming is null)
        {
            return _state.State.Fields;
        }

        return FieldSchemaProcessor.MergeWithExisting(
            incoming, _state.State.Fields, _state.State.RetiredFieldPaths, taken);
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

    private async Task<EntityDefinitionGrainResult> ExecuteSingleEntityAddAsync(
        AddEntityReferenceGrainCommand command,
        Guid grainId)
    {
        var (error, reference) = command.SkipReverseReference
            ? AddReferenceWithoutReverse(command)
            : AddSelfReference(command.AsDeclaringSide(), grainId);
        if (error is not null)
        {
            return error;
        }

        _state.State.TouchUpdatedAt(_timeProvider);
        await WriteOrReloadAsync();
        _logger.LogEntityDefinitionReferenceAdded(grainId, reference!.SchemaName);

        return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto());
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
        var reverseCommand = ReferenceSidePlanner.ToReverseCommand(
            forward, _state.State.SchemaName, _state.State.DisplayName, grainId, command.ReverseSide(), command.Chain);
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

    private (EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Reference) AddReferenceWithoutReverse(
        AddEntityReferenceGrainCommand command)
    {
        var (validationError, forwardRefDto) = ReferenceSidePlanner.PlanSide(
            ReferencePlanContext.FromState(_state.State, this.GetPrimaryKey()), command);
        if (validationError is not null || forwardRefDto is null)
        {
            return (validationError ?? EntityDefinitionGrainResult.Validation("Failed to create reference."), null);
        }

        _state.State.References.Add(forwardRefDto);
        return (null, forwardRefDto);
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

        var removedReference = _state.State.References[index];
        EnsureSingleEntityRemove(command, removedReference, grainId);
        return await PersistRemovedReferenceAsync(command, removedReference, grainId);
    }

    private static void EnsureSingleEntityRemove(
        RemoveEntityReferenceGrainCommand command,
        EntityReferenceGrainDto removedReference,
        Guid grainId)
    {
        var isCrossEntity = command.SkipReverseReference == false && removedReference.RelatedEntityDefinitionId != grainId;
        if (isCrossEntity)
        {
            throw new InvalidOperationException(CrossEntityViaRelationshipGrainMessage);
        }
    }

    private async Task<EntityDefinitionGrainResult> PersistRemovedReferenceAsync(
        RemoveEntityReferenceGrainCommand command,
        EntityReferenceGrainDto removedReference,
        Guid grainId)
    {
        _state.State.References.Remove(removedReference);
        RetireRemovedName(command, removedReference.SchemaName);
        RemoveSelfReverseReferenceIfNeeded(command, removedReference, grainId);

        _state.State.TouchUpdatedAt(_timeProvider);
        await WriteOrReloadAsync();
        LogRemovedReferences(command, removedReference, grainId);

        return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto(), removedReference);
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

    private EntityDefinitionGrainResult? EnsureCanAddReferences(int additionsNeeded)
    {
        if (_state.State.References.Count + additionsNeeded > EntityDefinitionLimits.MaxReferencesPerEntity)
        {
            return ReferenceSidePlanner.CapacityExceededResult();
        }

        return null;
    }
}
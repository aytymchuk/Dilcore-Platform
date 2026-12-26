using Dilcore.Blueprints.Domain;
using Dilcore.MultiTenant.Abstractions;
using Microsoft.Extensions.Logging;

namespace Dilcore.Blueprints.Actors;

public class EntityDefinitionGrain : Grain, IEntityDefinitionGrain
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
            return EntityDefinitionGrainResult.Validation(ex.Message);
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
        var preconditionError = ValidateUpdatePreconditions(command, grainId);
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
            return EntityDefinitionGrainResult.Validation(ex.Message);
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

        return await PersistAddedReferenceAsync(grainId, addResult.Reference!);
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

        var fieldError = ValidateCreateFields(fields, schemaResolution.SchemaName!);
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
            return (EntityDefinitionGrainResult.Validation(schemaNameResult.Errors.First().Message), null);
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
        List<FieldDefinitionGrainDto> fields,
        string entitySchemaName)
    {
        var fieldError = EntityDefinitionValidator.ValidateFields(fields)
            ?? FieldSchemaProcessor.ValidateSchemaNames(fields, entitySchemaName);

        if (fieldError is not null)
        {
            return EntityDefinitionGrainResult.Validation(fieldError);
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
        await _state.WriteStateAsync();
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
            return addError;
        }

        return await AddForwardReferenceAtIndexAsync(references, entitySchemaName, grainId, index + 1);
    }

    private async Task<EntityDefinitionGrainResult?> AddForwardReferenceAsync(
        EntityReferenceGrainParameter reference,
        string entitySchemaName,
        Guid grainId)
    {
        var targetGrain = GetRelatedGrain(reference.RelatedEntityDefinitionId);
        var targetDto = await targetGrain.GetAsync();
        if (targetDto is null)
        {
            return EntityDefinitionGrainResult.Validation(
                $"Referenced entity definition '{reference.RelatedEntityDefinitionId}' does not exist.");
        }

        var addRefCommand = reference.ToAddReferenceCommand(targetDto.SchemaName);
        return AddForwardReferenceForTarget(reference, addRefCommand, entitySchemaName, grainId);
    }

    private EntityDefinitionGrainResult? AddForwardReferenceForTarget(
        EntityReferenceGrainParameter reference,
        AddEntityReferenceGrainCommand addRefCommand,
        string entitySchemaName,
        Guid grainId)
    {
        if (reference.RelatedEntityDefinitionId == grainId)
        {
            return AddSelfReferenceFromCreate(reference, addRefCommand, entitySchemaName, grainId);
        }

        return AddExternalForwardReference(addRefCommand);
    }

    private EntityDefinitionGrainResult? AddSelfReferenceFromCreate(
        EntityReferenceGrainParameter reference,
        AddEntityReferenceGrainCommand addRefCommand,
        string entitySchemaName,
        Guid grainId)
    {
        var capacityError = EnsureCanAddReferences(2);
        if (capacityError is not null)
        {
            return capacityError;
        }

        var created = CreateSelfReferencePair(reference, addRefCommand, entitySchemaName, grainId);
        return StoreCreatedSelfReferencePair(created);
    }

    private EntityDefinitionGrainResult? StoreCreatedSelfReferencePair(
        (EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Forward, EntityReferenceGrainDto? Reverse) created)
    {
        if (created.Error is not null)
        {
            return created.Error;
        }

        _state.State.References.Add(created.Forward!);
        _state.State.References.Add(created.Reverse!);
        return null;
    }

    private (EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Forward, EntityReferenceGrainDto? Reverse)
        CreateSelfReferencePair(
            EntityReferenceGrainParameter reference,
            AddEntityReferenceGrainCommand addRefCommand,
            string entitySchemaName,
            Guid grainId)
    {
        var (validationError, refDto) = ValidateAndCreateReferenceDto(addRefCommand);
        if (validationError is not null || refDto is null)
        {
            return (validationError ?? EntityDefinitionGrainResult.Validation("Failed to create reference."), null, null);
        }

        return CreateLinkedSelfReferencePair(reference, addRefCommand, refDto, entitySchemaName, grainId);
    }

    private (EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Forward, EntityReferenceGrainDto? Reverse)
        CreateLinkedSelfReferencePair(
            EntityReferenceGrainParameter reference,
            AddEntityReferenceGrainCommand addRefCommand,
            EntityReferenceGrainDto refDto,
            string entitySchemaName,
            Guid grainId)
    {
        var reverseCommand = reference.ToReverseCommand(entitySchemaName, grainId, skipReverseReference: false);
        var (reverseError, reverseRefDto) = ValidateAndCreateReferenceDto(reverseCommand);
        if (reverseError is not null || reverseRefDto is null)
        {
            return (reverseError ?? EntityDefinitionGrainResult.Validation("Failed to create self-reference."), null, null);
        }

        return LinkSelfReferencePair(refDto, addRefCommand, reverseRefDto);
    }

    private static (EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Forward, EntityReferenceGrainDto? Reverse)
        LinkSelfReferencePair(
            EntityReferenceGrainDto refDto,
            AddEntityReferenceGrainCommand addRefCommand,
            EntityReferenceGrainDto reverseRefDto)
    {
        var forwardRefDto = EntityReferenceCommandExtensions.ToEntityReferenceGrainDto(
            refDto.SchemaName,
            addRefCommand,
            reverseRefDto.SchemaName);
        reverseRefDto = reverseRefDto with { ReverseSchemaName = forwardRefDto.SchemaName };
        return (null, forwardRefDto, reverseRefDto);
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

    private async Task<(List<string> Errors, List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)> AddedReverseRefs)>
        CollectReverseReferencesFromCreateAsync(
            EntityReferenceGrainParameter[] references,
            string entitySchemaName,
            Guid grainId)
    {
        var errors = new List<string>();
        var addedReverseRefs = new List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)>();
        var consumedForwardReferenceIndexes = new HashSet<int>();

        await ProcessReverseReferenceAtIndexAsync(
            references, 0, entitySchemaName, grainId, errors, addedReverseRefs, consumedForwardReferenceIndexes);

        return (errors, addedReverseRefs);
    }

    private async Task ProcessReverseReferenceAtIndexAsync(
        EntityReferenceGrainParameter[] references,
        int index,
        string entitySchemaName,
        Guid grainId,
        List<string> errors,
        List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)> addedReverseRefs,
        HashSet<int> consumedForwardReferenceIndexes)
    {
        if (index >= references.Length)
        {
            return;
        }

        await ProcessOneReverseReferenceFromCreateAsync(
            references[index], entitySchemaName, grainId, errors, addedReverseRefs, consumedForwardReferenceIndexes);
        await ProcessReverseReferenceAtIndexAsync(
            references, index + 1, entitySchemaName, grainId, errors, addedReverseRefs, consumedForwardReferenceIndexes);
    }

    private async Task ProcessOneReverseReferenceFromCreateAsync(
        EntityReferenceGrainParameter reference, string entitySchemaName, Guid grainId, List<string> errors,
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
            errors.Add($"'{reference.RelatedEntityDefinitionId}': {ex.Message}");
        }
    }

    private async Task TryAddReverseReferenceOnTargetAsync(
        EntityReferenceGrainParameter reference,
        string entitySchemaName,
        Guid grainId,
        List<string> errors,
        List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)> addedReverseRefs,
        HashSet<int> consumedForwardReferenceIndexes)
    {
        var reverseCommand = reference.ToReverseCommand(entitySchemaName, grainId);
        var targetGrain = GetRelatedGrain(reference.RelatedEntityDefinitionId);
        var reverseResult = await targetGrain.AddReferenceAsync(reverseCommand);
        RecordReverseReferenceResult(
            reference, reverseResult, grainId, entitySchemaName, errors, addedReverseRefs, consumedForwardReferenceIndexes);
    }

    private void RecordReverseReferenceResult(
        EntityReferenceGrainParameter reference,
        EntityDefinitionGrainResult reverseResult,
        Guid grainId,
        string entitySchemaName,
        List<string> errors,
        List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)> addedReverseRefs,
        HashSet<int> consumedForwardReferenceIndexes)
    {
        if (!reverseResult.IsSuccess)
        {
            errors.Add($"'{reference.RelatedEntityDefinitionId}': {reverseResult.ErrorMessage ?? "Failed to add reverse reference."}");
            return;
        }

        RecordMatchedReverseReference(
            reference, reverseResult, grainId, entitySchemaName, errors, addedReverseRefs, consumedForwardReferenceIndexes);
    }

    private void RecordMatchedReverseReference(
        EntityReferenceGrainParameter reference, EntityDefinitionGrainResult reverseResult,
        Guid grainId, string entitySchemaName, List<string> errors,
        List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)> addedReverseRefs,
        HashSet<int> consumedForwardReferenceIndexes)
    {
        var forwardReferenceIndex = FindUnconsumedForwardReferenceIndex(
            reference.RelatedEntityDefinitionId,
            consumedForwardReferenceIndexes);
        if (forwardReferenceIndex < 0)
        {
            errors.Add($"'{reference.RelatedEntityDefinitionId}': Failed to match forward reference for reverse schema update.");
            return;
        }

        var reverseSchemaName = ResolveReverseSchemaName(reverseResult.Entity, grainId, entitySchemaName);
        consumedForwardReferenceIndexes.Add(forwardReferenceIndex);
        addedReverseRefs.Add((forwardReferenceIndex, reference.RelatedEntityDefinitionId, reverseSchemaName));
    }

    private async Task<(EntityDefinitionGrainResult Result, List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)>? AddedReverseRefs)>
        FinishReverseReferencesFromCreateAsync(
            (List<string> Errors, List<(int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName)> AddedReverseRefs) collection,
            Guid grainId)
    {
        if (collection.Errors.Count > 0)
        {
            await CompensateAddedReverseReferencesAsync(collection.AddedReverseRefs, grainId);
            return (EntityDefinitionGrainResult.Validation(string.Join("; ", collection.Errors)), null);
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
                new RemoveEntityReferenceGrainCommand { SchemaName = schemaName, SkipReverseReference = true });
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

    private EntityDefinitionGrainResult? ValidateUpdatePreconditions(
        UpdateEntityDefinitionGrainCommand command,
        Guid grainId)
    {
        if (!_state.State.IsCreated)
        {
            _logger.LogEntityDefinitionNotFound(grainId);
            return EntityDefinitionGrainResult.NotFound($"Entity definition '{grainId}' does not exist.");
        }

        if (command.ETag != _state.State.ETag)
        {
            _logger.LogEntityDefinitionETagMismatch(grainId, _state.State.ETag, command.ETag);
            return EntityDefinitionGrainResult.ETagMismatch(
                $"ETag mismatch for entity definition '{grainId}'. Expected {_state.State.ETag}, got {command.ETag}.");
        }

        return null;
    }

    private async Task<EntityDefinitionGrainResult> UpdateEntityDefinitionAsync(
        UpdateEntityDefinitionGrainCommand command,
        Guid grainId)
    {
        var newFields = FieldSchemaProcessor.MergeWithExisting(command.Fields, _state.State.Fields);
        var fieldError = ValidateUpdatedFields(newFields);
        if (fieldError is not null)
        {
            return fieldError;
        }

        LastFieldChanges = FieldSchemaProcessor.ComputeChanges(_state.State.Fields, newFields);
        ApplyUpdatedState(command, newFields);
        await _state.WriteStateAsync();
        _logger.LogEntityDefinitionUpdated(grainId, _state.State.SchemaName);

        return EntityDefinitionGrainResult.Success(
            _state.State.ToGrainDto(), LastFieldChanges.Added, LastFieldChanges.Removed);
    }

    private EntityDefinitionGrainResult? ValidateUpdatedFields(List<FieldDefinitionGrainDto> newFields)
    {
        var fieldError = EntityDefinitionValidator.ValidateFields(newFields)
            ?? FieldSchemaProcessor.ValidateSchemaNames(newFields, _state.State.SchemaName);

        if (fieldError is not null)
        {
            return EntityDefinitionGrainResult.Validation(fieldError);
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
        _state.State.Fields = newFields;
        _state.State.Tags = command.Tags.ToList();
        _state.State.TouchUpdatedAt(_timeProvider);
    }

    private async Task<EntityDefinitionGrainResult> DeleteCreatedEntityAsync(Guid grainId)
    {
        var dto = _state.State.ToGrainDto();
        if (dto.References is { Length: > 0 })
        {
            return EntityDefinitionGrainResult.Validation("Cannot delete entity definition while references exist.");
        }

        _state.State.IsCreated = false;
        await _state.ClearStateAsync();

        _logger.LogEntityDefinitionDeleted(grainId, dto.SchemaName);
        DeactivateOnIdle();

        return EntityDefinitionGrainResult.Success(dto);
    }

    private async Task<(EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Reference)> TryAddReferenceToStateAsync(
        AddEntityReferenceGrainCommand command,
        Guid grainId)
    {
        if (!command.SkipReverseReference)
        {
            return await AddReferenceWithReverseAsync(command, grainId);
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

    private (EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Reference) CreateAndStoreSelfReference(
        AddEntityReferenceGrainCommand command,
        Guid grainId)
    {
        var created = CreateSelfReferencePairFromCommand(command, grainId);
        if (created.Error is not null)
        {
            return (created.Error, null);
        }

        _state.State.References.Add(created.Forward!);
        _state.State.References.Add(created.Reverse!);
        return (null, created.Forward);
    }

    private (EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Forward, EntityReferenceGrainDto? Reverse)
        CreateSelfReferencePairFromCommand(AddEntityReferenceGrainCommand command, Guid grainId)
    {
        var (validationError, forwardRefDto) = ValidateAndCreateReferenceDto(command);
        if (validationError is not null || forwardRefDto is null)
        {
            return (validationError ?? EntityDefinitionGrainResult.Validation("Failed to create reference."), null, null);
        }

        return CreateLinkedSelfReferencePairFromCommand(command, forwardRefDto, grainId);
    }

    private (EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Forward, EntityReferenceGrainDto? Reverse)
        CreateLinkedSelfReferencePairFromCommand(
            AddEntityReferenceGrainCommand command,
            EntityReferenceGrainDto forwardRefDto,
            Guid grainId)
    {
        var reverseCommand = command.ToReverseCommand(_state.State.SchemaName, grainId, skipReverseReference: false);
        var (reverseError, reverseRefDto) = ValidateAndCreateReferenceDto(reverseCommand);
        if (reverseError is not null || reverseRefDto is null)
        {
            return (reverseError ?? EntityDefinitionGrainResult.Validation("Failed to create self-reference."), null, null);
        }

        return LinkAddedSelfReferencePair(forwardRefDto, reverseRefDto);
    }

    private static (EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Forward, EntityReferenceGrainDto? Reverse)
        LinkAddedSelfReferencePair(EntityReferenceGrainDto forwardRefDto, EntityReferenceGrainDto reverseRefDto)
    {
        var reference = forwardRefDto with { ReverseSchemaName = reverseRefDto.SchemaName };
        reverseRefDto = reverseRefDto with { ReverseSchemaName = reference.SchemaName };
        return (null, reference, reverseRefDto);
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
        var reverseResult = await AddReverseReferenceAsync(command, grainId);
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
        Guid grainId,
        EntityReferenceGrainDto reference)
    {
        _state.State.TouchUpdatedAt(_timeProvider);
        await _state.WriteStateAsync();
        _logger.LogEntityDefinitionReferenceAdded(grainId, reference.SchemaName);

        return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto());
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
        var reverseError = await RemoveReverseReferenceIfNeededAsync(command, removedReference, grainId);
        if (reverseError is not null)
        {
            return reverseError;
        }

        return await PersistRemovedReferenceAsync(command, removedReference, index, grainId);
    }

    private async Task<EntityDefinitionGrainResult?> RemoveReverseReferenceIfNeededAsync(
        RemoveEntityReferenceGrainCommand command,
        EntityReferenceGrainDto removedReference,
        Guid grainId)
    {
        if (command.SkipReverseReference)
        {
            return null;
        }

        return await RemoveExternalReverseReferenceAsync(removedReference, grainId);
    }

    private async Task<EntityDefinitionGrainResult?> RemoveExternalReverseReferenceAsync(
        EntityReferenceGrainDto removedReference,
        Guid grainId)
    {
        if (removedReference.RelatedEntityDefinitionId == grainId)
        {
            return null;
        }

        var reverseSchemaName = removedReference.ReverseSchemaName ?? _state.State.SchemaName;
        var targetGrain = GetRelatedGrain(removedReference.RelatedEntityDefinitionId);
        var reverseResult = await targetGrain.RemoveReferenceAsync(
            new RemoveEntityReferenceGrainCommand { SchemaName = reverseSchemaName, SkipReverseReference = true });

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
        int index,
        Guid grainId)
    {
        _state.State.References.RemoveAt(index);
        RemoveSelfReverseReferenceIfNeeded(command, removedReference, grainId);

        _state.State.TouchUpdatedAt(_timeProvider);
        await _state.WriteStateAsync();
        LogRemovedReferences(command, removedReference, grainId);

        return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto(), removedReference);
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

    private async Task<EntityDefinitionGrainResult> AddReverseReferenceAsync(
        AddEntityReferenceGrainCommand command, Guid grainId)
    {
        var reverseCommand = command.ToReverseCommand(_state.State.SchemaName, grainId);

        if (command.RelatedEntityDefinitionId == grainId)
        {
            return await AddReferenceAsync(reverseCommand);
        }

        return await AddRemoteReverseReferenceAsync(command.RelatedEntityDefinitionId, reverseCommand);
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
        if (!reverseResult.IsSuccess)
        {
            return EntityDefinitionGrainResult.Validation(
                reverseResult.ErrorMessage ?? "Failed to add reverse reference.");
        }

        if (reverseResult.Entity is null)
        {
            return EntityDefinitionGrainResult.Validation("Failed to add reverse reference.");
        }

        return EntityDefinitionGrainResult.Success(reverseResult.Entity);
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
                $"Entity definition cannot have more than {EntityDefinitionLimits.MaxReferencesPerEntity} references.");
        }

        return null;
    }

    private (EntityDefinitionGrainResult? Error, EntityReferenceGrainDto? Dto) ValidateAndCreateReferenceDto(
        AddEntityReferenceGrainCommand command)
    {
        if (_state.State.References.Count >= EntityDefinitionLimits.MaxReferencesPerEntity)
        {
            return (EntityDefinitionGrainResult.Validation(
                $"Entity definition cannot have more than {EntityDefinitionLimits.MaxReferencesPerEntity} references."), null);
        }

        var (schemaNameError, referenceSchemaName) = ResolveReferenceSchemaName(command);
        if (schemaNameError is not null)
        {
            return (schemaNameError, null);
        }

        return (null, EntityReferenceCommandExtensions.ToEntityReferenceGrainDto(referenceSchemaName!, command));
    }

    private (EntityDefinitionGrainResult? Error, string? SchemaName) ResolveReferenceSchemaName(AddEntityReferenceGrainCommand command)
    {
        if (string.IsNullOrWhiteSpace(command.SchemaName))
        {
            var generatedSchemaName = EntityReferenceSchemaNameExtensions.GenerateReferenceSchemaName(
                _state.State.SchemaName,
                command.RelatedEntitySchemaName);

            return FindUniqueReferenceSchemaName(generatedSchemaName);
        }

        return ResolveExplicitReferenceSchemaName(command);
    }

    private (EntityDefinitionGrainResult? Error, string? SchemaName) ResolveExplicitReferenceSchemaName(
        AddEntityReferenceGrainCommand command)
    {
        var schemaNameResult = SchemaNameGenerator.SafeResolve(command.SchemaName, command.RelatedEntitySchemaName);
        if (schemaNameResult.IsFailed)
        {
            return (EntityDefinitionGrainResult.Validation(schemaNameResult.Errors.First().Message), null);
        }

        return FindUniqueReferenceSchemaName(schemaNameResult.Value);
    }

    private (EntityDefinitionGrainResult? Error, string? SchemaName) FindUniqueReferenceSchemaName(string baseSchemaName)
    {
        if (!SchemaNameGenerator.IsValid(baseSchemaName))
        {
            return (EntityDefinitionGrainResult.Validation(
                $"Reference schema name '{baseSchemaName}' is not valid. Schema names must be camelCase starting with a lowercase letter and cannot use reserved names."), null);
        }

        if (!_state.State.References.ContainsSchemaName(baseSchemaName))
        {
            return (null, baseSchemaName);
        }

        return FindUniqueReferenceSchemaNameWithSuffix(baseSchemaName, 2);
    }

    private (EntityDefinitionGrainResult? Error, string? SchemaName) FindUniqueReferenceSchemaNameWithSuffix(
        string baseSchemaName,
        int suffix)
    {
        if (suffix > EntityDefinitionLimits.MaxReferencesPerEntity)
        {
            return (EntityDefinitionGrainResult.Validation(
                $"Unable to generate a unique schema name for reference '{baseSchemaName}'."), null);
        }

        return TryReferenceSchemaNameCandidate(baseSchemaName, suffix);
    }

    private (EntityDefinitionGrainResult? Error, string? SchemaName) TryReferenceSchemaNameCandidate(
        string baseSchemaName,
        int suffix)
    {
        var candidate = $"{baseSchemaName}{suffix}";
        if (!SchemaNameGenerator.IsValid(candidate) || _state.State.References.ContainsSchemaName(candidate))
        {
            return FindUniqueReferenceSchemaNameWithSuffix(baseSchemaName, suffix + 1);
        }

        return (null, candidate);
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
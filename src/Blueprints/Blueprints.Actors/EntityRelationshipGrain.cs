using Dilcore.MultiTenant.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Dilcore.Blueprints.Actors;

public partial class EntityRelationshipGrain : Grain, IEntityRelationshipGrain, IRemindable
{
    internal const string RecoveryReminderName = "RelationshipRecovery";

    private readonly IPersistentState<EntityRelationshipGrainState> _state;
    private readonly ILogger<EntityRelationshipGrain> _logger;
    private readonly TimeProvider _timeProvider;
    private readonly RelationshipRecoveryOptions _options;
    private readonly ITenantContextResolver? _tenantContextResolver;

    public EntityRelationshipGrain(
        [PersistentState("relationshipChange", SiloBuilderExtensions.RelationshipStoreName)]
        IPersistentState<EntityRelationshipGrainState> state,
        ILogger<EntityRelationshipGrain> logger,
        TimeProvider timeProvider,
        IServiceProvider serviceProvider)
    {
        _state = state;
        _logger = logger;
        _timeProvider = timeProvider;
        _options = serviceProvider.GetService<RelationshipRecoveryOptions>() ?? new RelationshipRecoveryOptions();
        _tenantContextResolver = serviceProvider.GetService<ITenantContextResolver>();
    }

    public async Task<EntityDefinitionGrainResult> AddAsync(Guid entityId, AddEntityReferenceGrainCommand command)
    {
        await DrainPendingInternalAsync();

        var isSingleEntity = command.SkipReverseReference || command.RelatedEntityDefinitionId == entityId;
        if (isSingleEntity)
        {
            return await Entity(entityId).AddReferenceAsync(command);
        }

        return await PlanAndExecuteAddAsync(entityId, command);
    }

    public async Task<EntityDefinitionGrainResult> UpdateAsync(Guid entityId, UpdateEntityReferenceGrainCommand command)
    {
        await DrainPendingInternalAsync();

        return await PlanAndExecuteUpdateAsync(entityId, command);
    }

    public async Task<EntityDefinitionGrainResult> RemoveAsync(Guid entityId, RemoveEntityReferenceGrainCommand command)
    {
        await DrainPendingInternalAsync();

        return await PlanAndExecuteRemoveAsync(entityId, command);
    }

    public async Task<EntityDefinitionGrainResult> CreateEntityAsync(
        Guid entityId,
        CreateEntityDefinitionGrainCommand command)
    {
        await DrainPendingInternalAsync();

        var hasExternalReferences = HasExternalReferences(entityId, command.References);
        if (hasExternalReferences)
        {
            return await PlanAndExecuteCreateEntityAsync(entityId, command);
        }

        return await Entity(entityId).CreateAsync(command);
    }

    public Task DrainPendingAsync() => DrainPendingInternalAsync();

    public async Task ReceiveReminder(string reminderName, TickStatus status)
    {
        var isOtherReminder = reminderName != RecoveryReminderName;
        if (isOtherReminder)
        {
            return;
        }

        if (_state.State.Pending is null)
        {
            await TryUnregisterRecoveryReminderAsync();
            return;
        }

        await RunReminderRecoveryAsync(_state.State.Pending);
    }

    private IEntityDefinitionGrain Entity(Guid entityId) =>
        GrainFactory.GetGrain<IEntityDefinitionGrain>(entityId, this.GetPrimaryKeyString());

    private static bool HasExternalReferences(Guid entityId, EntityReferenceGrainParameter[]? references)
    {
        if (references is null or { Length: 0 })
        {
            return false;
        }

        return references.Any(IsExternal);

        bool IsExternal(EntityReferenceGrainParameter reference) =>
            reference.RelatedEntityDefinitionId != entityId;
    }
}
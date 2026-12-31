using Dilcore.Blueprints.Store.Entities;
using Dilcore.Blueprints.Store.Entities.Fields;

namespace Dilcore.Blueprints.Actors.Storage;

internal static class PendingRelationshipChangeMapper
{
    public static PendingRelationshipChangeDocument ToDocument(Guid tenantId, PendingRelationshipChange change) =>
        new()
        {
            Id = tenantId,
            TenantId = tenantId,
            TenantName = change.TenantName,
            TenantStorageIdentifier = change.TenantStorageIdentifier,
            ChangeId = change.ChangeId,
            Kind = change.Kind.ToString(),
            Phase = change.Phase.ToString(),
            SourceEntityId = change.SourceEntityId,
            Steps = change.Steps.Select(ToStepDocument).ToList(),
            EntityToCreate = MapPlannedEntityToDocument(change.EntityToCreate),
            RemovedReference = MapReferenceToDocument(change.RemovedReference),
            ApplyAttempts = change.ApplyAttempts,
            RollbackAttempts = change.RollbackAttempts,
            CreatedAtUtc = change.CreatedAtUtc
        };

    public static PendingRelationshipChange ToState(PendingRelationshipChangeDocument document) =>
        new()
        {
            ChangeId = document.ChangeId,
            TenantId = document.TenantId,
            TenantName = document.TenantName,
            TenantStorageIdentifier = document.TenantStorageIdentifier,
            Kind = Enum.Parse<PendingChangeKind>(document.Kind, ignoreCase: true),
            Phase = Enum.Parse<PendingChangePhase>(document.Phase, ignoreCase: true),
            SourceEntityId = document.SourceEntityId,
            Steps = document.Steps.Select(ToStepState).ToList(),
            EntityToCreate = MapPlannedEntityToDto(document.EntityToCreate),
            RemovedReference = MapReferenceToDto(document.RemovedReference),
            ApplyAttempts = document.ApplyAttempts,
            RollbackAttempts = document.RollbackAttempts,
            CreatedAtUtc = document.CreatedAtUtc
        };

    private static PendingRelationshipStepDocument ToStepDocument(PendingRelationshipStep step) =>
        new()
        {
            EntityId = step.EntityId,
            Before = MapReferenceToDocument(step.Before),
            After = MapReferenceToDocument(step.After),
            KeepNameFreeOnUndo = step.KeepNameFreeOnUndo
        };

    private static PendingRelationshipStep ToStepState(PendingRelationshipStepDocument document) =>
        new()
        {
            EntityId = document.EntityId,
            Before = MapReferenceToDto(document.Before),
            After = MapReferenceToDto(document.After),
            KeepNameFreeOnUndo = document.KeepNameFreeOnUndo
        };

    private static PlannedEntitySnapshotDocument? MapPlannedEntityToDocument(PlannedEntityDefinitionGrainDto? dto) =>
        dto is null ? null : ToPlannedEntityDocument(dto);

    private static PlannedEntitySnapshotDocument ToPlannedEntityDocument(PlannedEntityDefinitionGrainDto dto) =>
        new()
        {
            Id = dto.Id,
            SchemaName = dto.SchemaName,
            DisplayName = dto.DisplayName,
            Description = dto.Description,
            IsAbstract = dto.IsAbstract,
            ExtendsEntityId = dto.ExtendsEntityId,
            Fields = dto.Fields.Select(ToFieldDocument).ToList(),
            References = dto.References.Select(ToReferenceDocument).ToList(),
            Tags = dto.Tags.ToList(),
            CreatedAtUtc = dto.CreatedAtUtc
        };

    private static PlannedEntityDefinitionGrainDto? MapPlannedEntityToDto(PlannedEntitySnapshotDocument? document) =>
        document is null ? null : ToPlannedEntityDto(document);

    private static PlannedEntityDefinitionGrainDto ToPlannedEntityDto(PlannedEntitySnapshotDocument document) =>
        new()
        {
            Id = document.Id,
            SchemaName = document.SchemaName,
            DisplayName = document.DisplayName,
            Description = document.Description,
            IsAbstract = document.IsAbstract,
            ExtendsEntityId = document.ExtendsEntityId,
            Fields = document.Fields.Select(ToFieldDto).ToArray(),
            References = document.References.Select(ToReferenceDto).ToArray(),
            Tags = document.Tags.ToArray(),
            CreatedAtUtc = document.CreatedAtUtc
        };

    private static EntityReferenceDocument? MapReferenceToDocument(EntityReferenceGrainDto? dto) =>
        dto is null ? null : ToReferenceDocument(dto);

    private static EntityReferenceDocument ToReferenceDocument(EntityReferenceGrainDto dto) =>
        new()
        {
            SchemaName = dto.SchemaName,
            ReferenceType = dto.ReferenceType,
            RelatedEntityDefinitionId = dto.RelatedEntityDefinitionId,
            RelatedEntitySchemaName = dto.RelatedEntitySchemaName,
            ReverseSchemaName = dto.ReverseSchemaName,
            OwnsLink = dto.OwnsLink,
            Name = dto.Name,
            Description = dto.Description,
            RelationshipId = dto.RelationshipId
        };

    private static EntityReferenceGrainDto? MapReferenceToDto(EntityReferenceDocument? document) =>
        document is null ? null : ToReferenceDto(document);

    private static EntityReferenceGrainDto ToReferenceDto(EntityReferenceDocument document) =>
        new()
        {
            SchemaName = document.SchemaName,
            ReferenceType = document.ReferenceType,
            RelatedEntityDefinitionId = document.RelatedEntityDefinitionId,
            RelatedEntitySchemaName = document.RelatedEntitySchemaName,
            ReverseSchemaName = document.ReverseSchemaName,
            OwnsLink = document.OwnsLink,
            Name = document.Name,
            Description = document.Description,
            RelationshipId = document.RelationshipId
        };

    private static FieldDefinitionDocument ToFieldDocument(FieldDefinitionGrainDto dto)
    {
        if (dto.Fields is { } nested)
        {
            return ToComplexFieldDocument(dto, nested);
        }

        return new FieldDefinitionDocument
        {
            SchemaName = dto.SchemaName,
            DisplayName = dto.DisplayName,
            Type = dto.Type,
            Description = dto.Description
        };
    }

    private static ComplexFieldDefinitionDocument ToComplexFieldDocument(
        FieldDefinitionGrainDto dto,
        FieldDefinitionGrainDto[] nested) =>
        new()
        {
            SchemaName = dto.SchemaName,
            DisplayName = dto.DisplayName,
            Type = dto.Type,
            Description = dto.Description,
            Fields = nested.Select(ToFieldDocument).ToList()
        };

    private static FieldDefinitionGrainDto ToFieldDto(FieldDefinitionDocument document) =>
        new()
        {
            SchemaName = document.SchemaName,
            DisplayName = document.DisplayName,
            Type = document.Type,
            Description = document.Description,
            Fields = document is ComplexFieldDefinitionDocument complex
                ? complex.Fields.Select(ToFieldDto).ToArray()
                : null
        };
}
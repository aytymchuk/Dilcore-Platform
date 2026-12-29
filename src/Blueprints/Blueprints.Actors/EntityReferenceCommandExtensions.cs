using Dilcore.Blueprints.Domain.Entities;

namespace Dilcore.Blueprints.Actors;

public static class EntityReferenceCommandExtensions
{
    /// <summary>Marks the side the caller declared and decides whether it stores the link.</summary>
    public static AddEntityReferenceGrainCommand AsDeclaringSide(this AddEntityReferenceGrainCommand command)
    {
        var type = Enum.Parse<EntityReferenceType>(command.ReferenceType, ignoreCase: true);
        return command with { OwnsLink = type.OwnsLink(isDeclaringSide: true) };
    }

    /// <summary>Builds the other side of an already named reference.</summary>
    public static AddEntityReferenceGrainCommand ToReverseCommand(
        this EntityReferenceGrainDto forward,
        string sourceSchemaName,
        Guid sourceEntityId)
    {
        var inverseType = Enum.Parse<EntityReferenceType>(forward.ReferenceType, ignoreCase: true).GetInverse();
        return new AddEntityReferenceGrainCommand
        {
            SchemaName = sourceSchemaName,
            IsSchemaNameSuggested = true,
            ReferenceType = inverseType.ToString(),
            RelatedEntityDefinitionId = sourceEntityId,
            RelatedEntitySchemaName = sourceSchemaName,
            ReverseSchemaName = forward.SchemaName,
            OwnsLink = !forward.OwnsLink,
            SkipReverseReference = true
        };
    }

    public static AddEntityReferenceGrainCommand ToAddReferenceCommand(
        this EntityReferenceGrainParameter parameter,
        string relatedEntitySchemaName) =>
        new()
        {
            SchemaName = parameter.SchemaName,
            ReferenceType = parameter.ReferenceType,
            RelatedEntityDefinitionId = parameter.RelatedEntityDefinitionId,
            RelatedEntitySchemaName = relatedEntitySchemaName,
            Name = parameter.Name,
            Description = parameter.Description,
            RequestedReverseSchemaName = parameter.RequestedReverseSchemaName,
            ReverseName = parameter.ReverseName,
            ReverseDescription = parameter.ReverseDescription
        };

    public static EntityReferenceGrainDto ToEntityReferenceGrainDto(
        string schemaName,
        AddEntityReferenceGrainCommand command) =>
        new()
        {
            SchemaName = schemaName,
            ReferenceType = command.ReferenceType,
            RelatedEntityDefinitionId = command.RelatedEntityDefinitionId,
            RelatedEntitySchemaName = command.RelatedEntitySchemaName,
            ReverseSchemaName = command.ReverseSchemaName,
            OwnsLink = command.OwnsLink,
            Name = command.Name ?? command.RelatedEntityDisplayName ?? command.RelatedEntitySchemaName,
            Description = command.Description
        };
}
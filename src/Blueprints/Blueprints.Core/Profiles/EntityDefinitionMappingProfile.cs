using AutoMapper;
using AutoMapper.Configuration;
using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Create;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Update;
using Dilcore.Blueprints.Core.Features.EntityDefinitions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Update;
using Dilcore.Blueprints.Domain;
using Dilcore.Blueprints.Domain.Entities.Fields;
using ContractFieldDto = Dilcore.Blueprints.Contracts.EntityDefinitions.FieldDefinitionDto;

using Dilcore.Blueprints.Core.Features.EntityDefinitions.UpdateReference;

namespace Dilcore.Blueprints.Core.Profiles;

public class EntityDefinitionMappingProfile : Profile
{
    public EntityDefinitionMappingProfile()
    {
        MapGrainModels();
        MapCommands();
        MapContracts();
        MapReferenceContracts();
        MapInheritance();
    }

    private void MapGrainModels()
    {
        CreateMap<EntityDefinitionGrainDto, EntityDefinition>()
            .ForCtorParam("fields", MapFieldsFromGrain)
            .ForCtorParam("references", MapReferencesFromGrain)
            .ForMember(dest => dest.Metadata, MapMetadataFromGrain)
            .ForMember(dest => dest.RetiredReferenceSchemaNames, IgnoreMember)
            .ForMember(dest => dest.Fields, IgnoreMember)
            .ForMember(dest => dest.References, IgnoreMember)
            .ForMember(dest => dest.Inheritance, IgnoreMember);

        CreateMap<FieldDefinitionParameters, FieldDefinitionGrainDto>();
        CreateMap<EntityReferenceParameters, EntityReferenceGrainParameter>()
            .ForMember(dest => dest.SchemaName, MapResolvedSchemaName)
            .ForMember(dest => dest.ReferenceType, MapReferenceTypeName)
            .ForMember(dest => dest.RequestedReverseSchemaName, MapRequestedReverseSchemaName)
            .ForMember(dest => dest.Chain, IgnoreMember)
            .ForMember(dest => dest.RelatedChain, IgnoreMember);
    }

    private void MapCommands()
    {
        CreateMap<CreateEntityDefinitionCommand, CreateEntityDefinitionGrainCommand>()
            .ForMember(dest => dest.TakenFieldNames, IgnoreMember);
        CreateMap<UpdateEntityDefinitionCommand, UpdateEntityDefinitionGrainCommand>()
            .ForMember(dest => dest.TakenFieldNames, IgnoreMember)
            .ForMember(dest => dest.Fields, AllowNullFields);
        CreateMap<CreateEntityDefinitionDto, CreateEntityDefinitionCommand>();
        CreateMap<UpdateEntityDefinitionDto, UpdateEntityDefinitionCommand>()
            .ForMember(dest => dest.Fields, AllowNullFields);
        MapReferenceParameters();
        MapReferenceCommands();
        MapReferenceUpdate();
    }

    private void MapReferenceUpdate()
    {
        CreateMap<UpdateEntityReferenceDto, UpdateEntityReferenceCommand>()
            .ForMember(dest => dest.EntityDefinitionId, IgnoreMember)
            .ForMember(dest => dest.SchemaName, IgnoreMember)
            .ForMember(dest => dest.Description, MapUpdatedDescription)
            .ForMember(dest => dest.ReverseDescription, MapUpdatedReverseDescription);
    }

    private void MapReferenceParameters()
    {
        CreateMap<CreateEntityReferenceDto, EntityReferenceParameters>()
            .ForMember(dest => dest.SchemaName, MapResolvedReferenceSchemaName)
            .ForMember(dest => dest.ReferenceType, MapParsedReferenceType)
            .ForMember(dest => dest.ReverseSchemaName, MapResolvedReverseSchemaName)
            .ForMember(dest => dest.Name, MapParameterName)
            .ForMember(dest => dest.Description, MapParameterDescription)
            .ForMember(dest => dest.ReverseName, MapParameterReverseName)
            .ForMember(dest => dest.ReverseDescription, MapParameterReverseDescription);
    }

    private void MapReferenceCommands()
    {
        CreateMap<CreateEntityReferenceDto, AddEntityReferenceCommand>()
            .ForMember(dest => dest.EntityDefinitionId, IgnoreMember)
            .ForMember(dest => dest.SchemaName, MapResolvedCommandSchemaName)
            .ForMember(dest => dest.ReferenceType, MapParsedCommandReferenceType)
            .ForMember(dest => dest.RelatedEntityDefinitionId, MapRelatedEntityDefinitionId)
            .ForMember(dest => dest.ReverseSchemaName, MapCommandReverseSchemaName)
            .ForMember(dest => dest.Name, MapCommandName)
            .ForMember(dest => dest.Description, MapCommandDescription)
            .ForMember(dest => dest.ReverseName, MapCommandReverseName)
            .ForMember(dest => dest.ReverseDescription, MapCommandReverseDescription);
    }

    private void MapContracts()
    {
        CreateMap<ContractFieldDto, FieldDefinitionParameters>()
            .ForMember(dest => dest.Description, MapFieldDescription);
        CreateMap<EntityDefinition, EntityDefinitionDto>()
            .ForMember(dest => dest.Fields, MapContractFields)
            .ForMember(dest => dest.SystemFields, MapContractSystemFields)
            .ForMember(dest => dest.References, MapContractReferences)
            .ForMember(dest => dest.Tags, MapContractTags)
            .ForMember(dest => dest.Bases, MapContractBases)
            .ForMember(dest => dest.BasesIncomplete, MapContractBasesIncomplete)
            .ForMember(dest => dest.Derived, MapContractDerived)
            .ForMember(dest => dest.DerivedIncomplete, MapContractDerivedIncomplete);
        CreateMap<FieldDefinition, ContractFieldDto>()
            .ForMember(dest => dest.Type, MapContractFieldType)
            .ForMember(dest => dest.Fields, MapContractNestedFields);
    }

    private void MapReferenceContracts()
    {
        CreateMap<EntityReference, EntityReferenceDto>()
            .ForMember(dest => dest.Id, MapRelationshipId)
            .ForMember(dest => dest.ReferenceType, MapContractReferenceType)
            .ForMember(dest => dest.RelatedEntityDisplayName, MapRelatedDisplayName)
            .ForMember(dest => dest.ReverseName, MapRelatedName)
            .ForMember(dest => dest.ReverseDescription, MapRelatedDescription)
            .ForMember(dest => dest.LeadsTo, MapRelatedLeadsTo);
        CreateMap<LinkedEntity, LeadsToDto>();
    }

    private void MapInheritance()
    {
        CreateMap<EntityDefinition, BaseEntityDto>()
            .ForMember(dest => dest.EntityId, MapBaseId)
            .ForMember(dest => dest.EntityDisplayName, MapBaseName)
            .ForMember(dest => dest.Fields, MapBaseFields)
            .ForMember(dest => dest.References, MapBaseReferences);
        CreateMap<DerivedDefinition, DerivedEntityDto>();
        CreateMap<EntityReference, DerivedReferenceDto>();
    }

    private static EntityReference ToEntityReference(EntityReferenceGrainDto reference)
    {
        return new EntityReference
        {
            SchemaName = reference.SchemaName,
            ReferenceType = Enum.Parse<EntityReferenceType>(reference.ReferenceType, true),
            RelatedEntityDefinitionId = reference.RelatedEntityDefinitionId,
            RelatedEntitySchemaName = reference.RelatedEntitySchemaName,
            ReverseSchemaName = reference.ReverseSchemaName,
            OwnsLink = reference.OwnsLink,
            Name = reference.Name,
            Description = reference.Description,
            RelationshipId = reference.RelationshipId
        };
    }

    private static string? ResolveOptionalSchemaName(string? schemaName)
    {
        if (string.IsNullOrWhiteSpace(schemaName))
        {
            return schemaName;
        }

        return SchemaNameGenerator.SafeResolve(schemaName, schemaName).ValueOrDefault ?? schemaName;
    }

    private static string? NormalizeText(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text;

    private static void MapRequestedReverseSchemaName(
        IMemberConfigurationExpression<EntityReferenceParameters, EntityReferenceGrainParameter, string?> opt) =>
        opt.MapFrom(src => ResolveOptionalSchemaName(src.ReverseSchemaName));

    private static void MapResolvedReverseSchemaName(
        IMemberConfigurationExpression<CreateEntityReferenceDto, EntityReferenceParameters, string?> opt) =>
        opt.MapFrom(src => ResolveOptionalSchemaName(src.ReverseSchemaName));

    private static void MapCommandReverseSchemaName(
        IMemberConfigurationExpression<CreateEntityReferenceDto, AddEntityReferenceCommand, string?> opt) =>
        opt.MapFrom(src => ResolveOptionalSchemaName(src.ReverseSchemaName));

    private static void MapParameterName(
        IMemberConfigurationExpression<CreateEntityReferenceDto, EntityReferenceParameters, string?> opt) =>
        opt.MapFrom(src => NormalizeText(src.Name));

    private static void MapParameterDescription(
        IMemberConfigurationExpression<CreateEntityReferenceDto, EntityReferenceParameters, string?> opt) =>
        opt.MapFrom(src => NormalizeText(src.Description));

    private static void MapParameterReverseName(
        IMemberConfigurationExpression<CreateEntityReferenceDto, EntityReferenceParameters, string?> opt) =>
        opt.MapFrom(src => NormalizeText(src.ReverseName));

    private static void MapParameterReverseDescription(
        IMemberConfigurationExpression<CreateEntityReferenceDto, EntityReferenceParameters, string?> opt) =>
        opt.MapFrom(src => NormalizeText(src.ReverseDescription));

    private static void MapCommandName(
        IMemberConfigurationExpression<CreateEntityReferenceDto, AddEntityReferenceCommand, string?> opt) =>
        opt.MapFrom(src => NormalizeText(src.Name));

    private static void MapCommandDescription(
        IMemberConfigurationExpression<CreateEntityReferenceDto, AddEntityReferenceCommand, string?> opt) =>
        opt.MapFrom(src => NormalizeText(src.Description));

    private static void MapCommandReverseName(
        IMemberConfigurationExpression<CreateEntityReferenceDto, AddEntityReferenceCommand, string?> opt) =>
        opt.MapFrom(src => NormalizeText(src.ReverseName));

    private static void MapCommandReverseDescription(
        IMemberConfigurationExpression<CreateEntityReferenceDto, AddEntityReferenceCommand, string?> opt) =>
        opt.MapFrom(src => NormalizeText(src.ReverseDescription));

    private static void MapFieldDescription(
        IMemberConfigurationExpression<ContractFieldDto, FieldDefinitionParameters, string?> opt) =>
        opt.MapFrom(src => NormalizeText(src.Description));

    private static void MapRelationshipId(
        IMemberConfigurationExpression<EntityReference, EntityReferenceDto, Guid> opt) =>
        opt.MapFrom(src => src.RelationshipId ?? Guid.Empty);

    private static void MapRelatedDisplayName(
        IMemberConfigurationExpression<EntityReference, EntityReferenceDto, string?> opt) =>
        opt.MapFrom(src => src.Related == null ? null : src.Related.EntityDisplayName);

    private static void MapRelatedName(
        IMemberConfigurationExpression<EntityReference, EntityReferenceDto, string?> opt) =>
        opt.MapFrom(src => src.Related == null ? null : src.Related.Name);

    private static void MapRelatedDescription(
        IMemberConfigurationExpression<EntityReference, EntityReferenceDto, string?> opt) =>
        opt.MapFrom(src => src.Related == null ? null : src.Related.Description);

    private static void MapRelatedLeadsTo(
        IMemberConfigurationExpression<EntityReference, EntityReferenceDto, LeadsToDto?> opt) =>
        opt.MapFrom(src => src.Related == null ? null : src.Related.LeadsTo);

    private static void MapUpdatedDescription(
        IMemberConfigurationExpression<UpdateEntityReferenceDto, UpdateEntityReferenceCommand, string?> opt) =>
        opt.MapFrom(src => NormalizeText(src.Description));

    private static void MapUpdatedReverseDescription(
        IMemberConfigurationExpression<UpdateEntityReferenceDto, UpdateEntityReferenceCommand, string?> opt) =>
        opt.MapFrom(src => NormalizeText(src.ReverseDescription));

    // Without this AutoMapper turns "no fields" into an empty list, which removes them all.
    private static void AllowNullFields<TSource, TDestination, TMember>(
        IMemberConfigurationExpression<TSource, TDestination, TMember> opt) =>
        opt.AllowNull();

    private static void IgnoreMember<TSource, TDestination, TMember>(
        IMemberConfigurationExpression<TSource, TDestination, TMember> opt) =>
        opt.Ignore();

    private static void MapFieldsFromGrain(
        ICtorParamConfigurationExpression<EntityDefinitionGrainDto> opt) =>
        opt.MapFrom(src => src.Fields.Select(FieldDefinitionMapper.ToFieldDefinition).ToList());

    private static void MapReferencesFromGrain(
        ICtorParamConfigurationExpression<EntityDefinitionGrainDto> opt) =>
        opt.MapFrom(src => src.References.Select(ToEntityReference).ToList());

    private static void MapMetadataFromGrain(
        IMemberConfigurationExpression<EntityDefinitionGrainDto, EntityDefinition, EntityMetadata> opt) =>
        opt.MapFrom(src => new EntityMetadata { Tags = src.Tags.ToList() });

    private static void MapResolvedSchemaName(
        IMemberConfigurationExpression<EntityReferenceParameters, EntityReferenceGrainParameter, string?> opt) =>
        opt.MapFrom(src => ResolveOptionalSchemaName(src.SchemaName));

    private static void MapReferenceTypeName(
        IMemberConfigurationExpression<EntityReferenceParameters, EntityReferenceGrainParameter, string> opt) =>
        opt.MapFrom(src => src.ReferenceType.ToString());

    private static void MapResolvedReferenceSchemaName(
        IMemberConfigurationExpression<CreateEntityReferenceDto, EntityReferenceParameters, string?> opt) =>
        opt.MapFrom(src => ResolveOptionalSchemaName(src.SchemaName));

    private static void MapParsedReferenceType(
        IMemberConfigurationExpression<CreateEntityReferenceDto, EntityReferenceParameters, EntityReferenceType> opt) =>
        opt.MapFrom(src => Enum.Parse<EntityReferenceType>(src.ReferenceType, true));

    private static void MapResolvedCommandSchemaName(
        IMemberConfigurationExpression<CreateEntityReferenceDto, AddEntityReferenceCommand, string?> opt) =>
        opt.MapFrom(src => ResolveOptionalSchemaName(src.SchemaName));

    private static void MapParsedCommandReferenceType(
        IMemberConfigurationExpression<CreateEntityReferenceDto, AddEntityReferenceCommand, EntityReferenceType> opt) =>
        opt.MapFrom(src => Enum.Parse<EntityReferenceType>(src.ReferenceType, true));

    private static void MapRelatedEntityDefinitionId(
        IMemberConfigurationExpression<CreateEntityReferenceDto, AddEntityReferenceCommand, Guid> opt) =>
        opt.MapFrom(src => src.RelatedEntityDefinitionId);

    private static void MapContractFields(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionDto, List<ContractFieldDto>> opt) =>
        opt.MapFrom(src => src.Fields);

    private static void MapContractSystemFields(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionDto, List<ContractFieldDto>> opt) =>
        opt.MapFrom(_ => SystemFields.All);

    private static void MapContractReferences(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionDto, List<EntityReferenceDto>> opt) =>
        opt.MapFrom(src => src.References ?? new List<EntityReference>());

    private static void MapContractTags(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionDto, List<string>> opt) =>
        opt.MapFrom(src => src.Metadata.Tags);

    private static void MapContractBases(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionDto, List<BaseEntityDto>> opt) =>
        opt.MapFrom(src => src.Inheritance.Chain.Bases);

    private static void MapContractBasesIncomplete(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionDto, bool> opt) =>
        opt.MapFrom(src => src.Inheritance.Chain.IsIncomplete);

    private static void MapContractDerived(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionDto, List<DerivedEntityDto>> opt) =>
        opt.MapFrom(src => src.Inheritance.Derived);

    private static void MapContractDerivedIncomplete(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionDto, bool> opt) =>
        opt.MapFrom(src => src.Inheritance.IsDerivedIncomplete);

    private static void MapBaseId(IMemberConfigurationExpression<EntityDefinition, BaseEntityDto, Guid> opt) =>
        opt.MapFrom(src => src.Id);

    private static void MapBaseName(IMemberConfigurationExpression<EntityDefinition, BaseEntityDto, string> opt) =>
        opt.MapFrom(src => src.DisplayName);

    private static void MapBaseFields(
        IMemberConfigurationExpression<EntityDefinition, BaseEntityDto, List<ContractFieldDto>> opt) =>
        opt.MapFrom(src => src.Fields);

    private static void MapBaseReferences(
        IMemberConfigurationExpression<EntityDefinition, BaseEntityDto, List<EntityReferenceDto>> opt) =>
        opt.MapFrom(src => src.References);

    private static void MapContractReferenceType(
        IMemberConfigurationExpression<EntityReference, EntityReferenceDto, string> opt) =>
        opt.MapFrom(src => src.ReferenceType.ToString());

    private static void MapContractFieldType(
        IMemberConfigurationExpression<FieldDefinition, ContractFieldDto, string> opt) =>
        opt.MapFrom(src => src.Type.ToString());

    private static void MapContractNestedFields(
        IMemberConfigurationExpression<FieldDefinition, ContractFieldDto, List<ContractFieldDto>?> opt) =>
        opt.MapFrom(new ContractFieldsResolver());
}
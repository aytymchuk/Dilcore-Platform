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

namespace Dilcore.Blueprints.Core.Profiles;

public class EntityDefinitionMappingProfile : Profile
{
    public EntityDefinitionMappingProfile()
    {
        MapGrainModels();
        MapCommands();
        MapContracts();
    }

    private void MapGrainModels()
    {
        CreateMap<EntityDefinitionGrainDto, EntityDefinition>()
            .ForCtorParam("fields", MapFieldsFromGrain)
            .ForCtorParam("references", MapReferencesFromGrain)
            .ForMember(dest => dest.Metadata, MapMetadataFromGrain)
            .ForMember(dest => dest.Fields, IgnoreMember)
            .ForMember(dest => dest.References, IgnoreMember);

        CreateMap<FieldDefinitionParameters, FieldDefinitionGrainDto>();
        CreateMap<EntityReferenceParameters, EntityReferenceGrainParameter>()
            .ForMember(dest => dest.SchemaName, MapResolvedSchemaName)
            .ForMember(dest => dest.ReferenceType, MapReferenceTypeName);
    }

    private void MapCommands()
    {
        CreateMap<CreateEntityDefinitionCommand, CreateEntityDefinitionGrainCommand>();
        CreateMap<UpdateEntityDefinitionCommand, UpdateEntityDefinitionGrainCommand>();
        CreateMap<CreateEntityDefinitionDto, CreateEntityDefinitionCommand>();
        CreateMap<UpdateEntityDefinitionDto, UpdateEntityDefinitionCommand>();
        CreateMap<CreateEntityReferenceDto, EntityReferenceParameters>()
            .ForMember(dest => dest.SchemaName, MapResolvedReferenceSchemaName)
            .ForMember(dest => dest.ReferenceType, MapParsedReferenceType);
        CreateMap<CreateEntityReferenceDto, AddEntityReferenceCommand>()
            .ForMember(dest => dest.EntityDefinitionId, IgnoreMember)
            .ForMember(dest => dest.SchemaName, MapResolvedCommandSchemaName)
            .ForMember(dest => dest.ReferenceType, MapParsedCommandReferenceType)
            .ForMember(dest => dest.RelatedEntityDefinitionId, MapRelatedEntityDefinitionId);
    }

    private void MapContracts()
    {
        CreateMap<ContractFieldDto, FieldDefinitionParameters>();
        CreateMap<EntityDefinition, EntityDefinitionDto>()
            .ForMember(dest => dest.Fields, MapContractFields)
            .ForMember(dest => dest.References, MapContractReferences)
            .ForMember(dest => dest.Tags, MapContractTags);
        CreateMap<EntityReference, EntityReferenceDto>()
            .ForMember(dest => dest.ReferenceType, MapContractReferenceType);
        CreateMap<FieldDefinition, ContractFieldDto>()
            .ForMember(dest => dest.Type, MapContractFieldType)
            .ForMember(dest => dest.Fields, MapContractNestedFields);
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
            OwnsLink = reference.OwnsLink
        };
    }

    private static string? ResolveOptionalSchemaName(string? schemaName)
    {
        return string.IsNullOrWhiteSpace(schemaName) ? schemaName : SchemaNameGenerator.Resolve(schemaName, schemaName);
    }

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

    private static void MapContractReferences(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionDto, List<EntityReferenceDto>> opt) =>
        opt.MapFrom(src => src.References ?? new List<EntityReference>());

    private static void MapContractTags(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionDto, List<string>> opt) =>
        opt.MapFrom(src => src.Metadata.Tags);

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
using AutoMapper;
using AutoMapper.Configuration;
using Dilcore.Blueprints.Domain.Entities;
using Dilcore.Blueprints.Domain.Entities.Fields;

namespace Dilcore.Blueprints.Actors.Profiles;

public class EntityDefinitionStateMappingProfile : Profile
{
    public EntityDefinitionStateMappingProfile()
    {
        ConfigureStateToDomain();
        ConfigureDomainToState();
        ConfigureFieldMaps();
        ConfigureReferenceMaps();
    }

    private void ConfigureStateToDomain()
    {
        CreateMap<EntityDefinitionState, EntityDefinition>()
            .ForCtorParam("fields", MapFieldsFromState)
            .ForCtorParam("references", MapReferencesFromState)
            .ForMember(dest => dest.Metadata, MapMetadataFromState)
            .ForMember(dest => dest.Fields, IgnoreMember)
            .ForMember(dest => dest.Inheritance, IgnoreMember);
    }

    private void ConfigureDomainToState()
    {
        CreateMap<EntityDefinition, EntityDefinitionState>()
            .ForMember(dest => dest.IsCreated, MapIsCreated)
            .ForMember(dest => dest.Fields, MapFieldsFromDomain)
            .ForMember(dest => dest.References, MapReferencesFromDomain)
            .ForMember(dest => dest.Tags, MapTagsFromDomain)
            .ForMember(dest => dest.SchemaName, MapSchemaNameFromDomain);
    }

    private void ConfigureFieldMaps()
    {
        CreateMap<FieldDefinitionGrainDto, FieldDefinition>()
            .ConstructUsing(ConstructFieldDefinition)
            .ForAllMembers(IgnoreMember);

        CreateMap<FieldDefinition, FieldDefinitionGrainDto>()
            .ForMember(dest => dest.Type, MapFieldTypeName)
            .ForMember(dest => dest.Fields, MapNestedFields);
    }

    private void ConfigureReferenceMaps()
    {
        CreateMap<EntityReferenceGrainDto, EntityReference>()
            .ForMember(dest => dest.ReferenceType, MapReferenceTypeFromDto)
            .ForMember(dest => dest.Related, IgnoreMember);

        CreateMap<EntityReference, EntityReferenceGrainDto>()
            .ForMember(dest => dest.ReferenceType, MapReferenceTypeName);
    }

    private static List<EntityReference> MapReferenceDtos(List<EntityReferenceGrainDto> dtos) =>
        dtos.Select(ToEntityReference).ToList();

    private static EntityReference ToEntityReference(EntityReferenceGrainDto dto) =>
        new()
        {
            SchemaName = dto.SchemaName,
            ReferenceType = Enum.Parse<EntityReferenceType>(dto.ReferenceType, ignoreCase: true),
            RelatedEntityDefinitionId = dto.RelatedEntityDefinitionId,
            RelatedEntitySchemaName = dto.RelatedEntitySchemaName,
            ReverseSchemaName = dto.ReverseSchemaName,
            OwnsLink = dto.OwnsLink,
            Name = dto.Name,
            Description = dto.Description,
            RelationshipId = dto.RelationshipId
        };

    private static List<EntityReferenceGrainDto> MapReferences(IReadOnlyList<EntityReference> references) =>
        references.Select(ToReferenceDto).ToList();

    private static EntityReferenceGrainDto ToReferenceDto(EntityReference reference) =>
        new()
        {
            SchemaName = reference.SchemaName,
            ReferenceType = reference.ReferenceType.ToString(),
            RelatedEntityDefinitionId = reference.RelatedEntityDefinitionId,
            RelatedEntitySchemaName = reference.RelatedEntitySchemaName,
            ReverseSchemaName = reference.ReverseSchemaName,
            OwnsLink = reference.OwnsLink,
            Name = reference.Name,
            Description = reference.Description,
            RelationshipId = reference.RelationshipId
        };

    private static List<FieldDefinition> MapFieldDtos(List<FieldDefinitionGrainDto> dtos) =>
        dtos.Select(FieldDefinitionMapper.ToFieldDefinition).ToList();

    private static List<FieldDefinitionGrainDto> MapFields(IReadOnlyList<FieldDefinition> fields) =>
        fields.Select(MapField).ToList();

    private static FieldDefinitionGrainDto MapField(FieldDefinition field) =>
        new()
        {
            SchemaName = field.SchemaName,
            DisplayName = field.DisplayName,
            Type = field.Type.ToString(),
            Description = field.Description,
            Fields = field is ComplexFieldDefinition complex
                ? complex.Fields.Select(MapField).ToArray()
                : null
        };

    private static void MapFieldsFromState(ICtorParamConfigurationExpression<EntityDefinitionState> opt) =>
        opt.MapFrom(src => MapFieldDtos(src.Fields));

    private static void MapReferencesFromState(ICtorParamConfigurationExpression<EntityDefinitionState> opt) =>
        opt.MapFrom(src => MapReferenceDtos(src.References ?? new List<EntityReferenceGrainDto>()));

    private static void MapMetadataFromState(
        IMemberConfigurationExpression<EntityDefinitionState, EntityDefinition, EntityMetadata> opt) =>
        opt.MapFrom(src => new EntityMetadata { Tags = src.Tags.ToList() });

    private static void MapIsCreated(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionState, bool> opt) =>
        opt.MapFrom(_ => true);

    private static void MapFieldsFromDomain(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionState, List<FieldDefinitionGrainDto>> opt) =>
        opt.MapFrom(src => MapFields(src.Fields));

    private static void MapReferencesFromDomain(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionState, List<EntityReferenceGrainDto>> opt) =>
        opt.MapFrom(src => MapReferences(src.References ?? new List<EntityReference>()));

    private static void MapTagsFromDomain(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionState, List<string>> opt) =>
        opt.MapFrom(src => src.Metadata.Tags.ToList());

    private static void MapSchemaNameFromDomain(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionState, string> opt) =>
        opt.MapFrom(src => src.SchemaName);

    private static void MapFieldTypeName(
        IMemberConfigurationExpression<FieldDefinition, FieldDefinitionGrainDto, string> opt) =>
        opt.MapFrom(src => src.Type.ToString());

    private static void MapNestedFields(
        IMemberConfigurationExpression<FieldDefinition, FieldDefinitionGrainDto, FieldDefinitionGrainDto[]?> opt) =>
        opt.MapFrom(new FieldDefinitionFieldsResolver());

    private static void MapReferenceTypeFromDto(
        IMemberConfigurationExpression<EntityReferenceGrainDto, EntityReference, EntityReferenceType> opt) =>
        opt.MapFrom(src => Enum.Parse<EntityReferenceType>(src.ReferenceType, ignoreCase: true));

    private static void MapReferenceTypeName(
        IMemberConfigurationExpression<EntityReference, EntityReferenceGrainDto, string> opt) =>
        opt.MapFrom(src => src.ReferenceType.ToString());

    private static void IgnoreMember<TSource, TDestination, TMember>(
        IMemberConfigurationExpression<TSource, TDestination, TMember> opt) =>
        opt.Ignore();

    private static FieldDefinition ConstructFieldDefinition(FieldDefinitionGrainDto src, ResolutionContext _) =>
        FieldDefinitionMapper.ToFieldDefinition(src);
}
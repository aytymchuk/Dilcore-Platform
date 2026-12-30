using AutoMapper;
using AutoMapper.Configuration;
using Dilcore.Blueprints.Domain.Entities;
using Dilcore.Blueprints.Domain.Entities.Fields;
using Dilcore.Blueprints.Store.Entities;
using Dilcore.Blueprints.Store.Entities.Fields;

namespace Dilcore.Blueprints.Store.Profiles;

public class EntityDefinitionStoreMappingProfile : Profile
{
    public EntityDefinitionStoreMappingProfile()
    {
        MapEntities();
        MapReferences();
        MapFields();
    }

    private void MapEntities()
    {
        CreateMap<EntityDefinition, EntityDefinitionDocument>()
            .ForMember(dest => dest.Fields, MapDocumentFields)
            .ForMember(dest => dest.References, MapDocumentReferences)
            .ForMember(dest => dest.Metadata, MapDocumentMetadata)
            .ForMember(dest => dest.IsDeleted, IgnoreDeleted);

        CreateMap<EntityDefinitionDocument, EntityDefinition>()
            .ForCtorParam("fields", MapDomainFields)
            .ForCtorParam("references", MapDomainReferences)
            .ForMember(dest => dest.Metadata, MapDomainMetadata)
            .ForMember(dest => dest.Fields, IgnoreMember)
            .ForMember(dest => dest.Inheritance, IgnoreMember);
    }

    private void MapReferences()
    {
        CreateMap<EntityReference, EntityReferenceDocument>()
            .ForMember(dest => dest.ReferenceType, MapDocumentReferenceType);
        CreateMap<EntityReferenceDocument, EntityReference>()
            .ForMember(dest => dest.ReferenceType, MapDomainReferenceType)
            .ForMember(dest => dest.Related, IgnoreMember);
    }

    private void MapFields()
    {
        CreateMap<FieldDefinition, FieldDefinitionDocument>()
            .Include<ComplexFieldDefinition, ComplexFieldDefinitionDocument>()
            .ForMember(dest => dest.Type, MapDocumentFieldType);
        CreateMap<ComplexFieldDefinition, ComplexFieldDefinitionDocument>()
            .ForMember(dest => dest.Type, MapDocumentComplexFieldType);
        CreateMap<FieldDefinitionDocument, FieldDefinition>()
            .Include<ComplexFieldDefinitionDocument, ComplexFieldDefinition>()
            .ForMember(dest => dest.Type, MapDomainFieldType);
        CreateMap<ComplexFieldDefinitionDocument, ComplexFieldDefinition>()
            .ForMember(dest => dest.Type, MapDomainComplexFieldType);
    }

    private static void MapDocumentFields(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionDocument, List<FieldDefinitionDocument>> opt) =>
        opt.MapFrom(src => src.Fields);

    private static void MapDocumentReferences(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionDocument, List<EntityReferenceDocument>> opt) =>
        opt.MapFrom(src => src.References);

    private static void MapDocumentMetadata(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionDocument, EntityMetadataDocument> opt) =>
        opt.MapFrom(src => new EntityMetadataDocument { Tags = src.Metadata.Tags.ToList() });

    private static void IgnoreDeleted(
        IMemberConfigurationExpression<EntityDefinition, EntityDefinitionDocument, bool> opt) =>
        opt.Ignore();

    private static void MapDomainFields(ICtorParamConfigurationExpression<EntityDefinitionDocument> opt) =>
        opt.MapFrom(src => src.Fields);

    private static void MapDomainReferences(ICtorParamConfigurationExpression<EntityDefinitionDocument> opt) =>
        opt.MapFrom(src => src.References ?? new List<EntityReferenceDocument>());

    private static void MapDomainMetadata(
        IMemberConfigurationExpression<EntityDefinitionDocument, EntityDefinition, EntityMetadata> opt) =>
        opt.MapFrom(src => new EntityMetadata { Tags = src.Metadata.Tags });

    private static void IgnoreMember<TSource, TDestination, TMember>(
        IMemberConfigurationExpression<TSource, TDestination, TMember> opt) =>
        opt.Ignore();

    private static void MapDocumentReferenceType(
        IMemberConfigurationExpression<EntityReference, EntityReferenceDocument, string> opt) =>
        opt.MapFrom(src => src.ReferenceType.ToString());

    private static void MapDomainReferenceType(
        IMemberConfigurationExpression<EntityReferenceDocument, EntityReference, EntityReferenceType> opt) =>
        opt.MapFrom(src => Enum.Parse<EntityReferenceType>(src.ReferenceType, ignoreCase: true));

    private static void MapDocumentFieldType(
        IMemberConfigurationExpression<FieldDefinition, FieldDefinitionDocument, string> opt) =>
        opt.MapFrom(src => src.Type.ToString());

    private static void MapDocumentComplexFieldType(
        IMemberConfigurationExpression<ComplexFieldDefinition, ComplexFieldDefinitionDocument, string> opt) =>
        opt.MapFrom(src => src.Type.ToString());

    private static void MapDomainFieldType(
        IMemberConfigurationExpression<FieldDefinitionDocument, FieldDefinition, FieldType> opt) =>
        opt.MapFrom(src => ParseFieldType(src.Type));

    private static void MapDomainComplexFieldType(
        IMemberConfigurationExpression<ComplexFieldDefinitionDocument, ComplexFieldDefinition, FieldType> opt) =>
        opt.MapFrom(src => ParseFieldType(src.Type));

    private static FieldType ParseFieldType(string type) =>
        Enum.TryParse<FieldType>(type, ignoreCase: true, out var parsed)
            ? parsed
            : throw new AutoMapperMappingException($"Unknown field type '{type}'.");
}
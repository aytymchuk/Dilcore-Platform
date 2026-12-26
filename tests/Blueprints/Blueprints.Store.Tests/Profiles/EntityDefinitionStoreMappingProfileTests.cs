using Dilcore.Blueprints.Domain.Entities.Fields;
using Dilcore.Blueprints.Store.Entities.Fields;
using Dilcore.Blueprints.Store.Profiles;

namespace Dilcore.Blueprints.Store.Tests.Profiles;

[TestFixture]
public class EntityDefinitionStoreMappingProfileTests
{
    private IMapper _mapper = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        var loggerFactory = new LoggerFactory([NullLoggerProvider.Instance]);
        var config = new MapperConfiguration(AddStoreMappingProfile, loggerFactory);

        config.AssertConfigurationIsValid();
        _mapper = config.CreateMapper();
    }

    #region Domain → Document

    [Test]
    public void DomainToDocument_ShouldMapScalarProperties()
    {
        var domain = CreateScalarCustomer();

        var doc = _mapper.Map<EntityDefinitionDocument>(domain);

        AssertScalarDocument(doc, domain);
    }

    [Test]
    public void DomainToDocument_ShouldMapSimpleFieldsAsBaseType()
    {
        var domain = CreateContactWithEmail();

        var doc = _mapper.Map<EntityDefinitionDocument>(domain);

        AssertSimpleEmailDocument(doc);
    }

    [Test]
    public void DomainToDocument_ShouldMapComplexFieldsAsDerivedType()
    {
        var domain = CreateCustomerWithAddress();

        var doc = _mapper.Map<EntityDefinitionDocument>(domain);

        AssertAddressDocument(doc);
    }

    [Test]
    public void DomainToDocument_ShouldMapNestedComplexFields()
    {
        var domain = CreateOrderWithNestedItems();

        var doc = _mapper.Map<EntityDefinitionDocument>(domain);

        AssertNestedItemsDocument(doc);
    }

    #endregion

    #region Document → Domain

    [Test]
    public void DocumentToDomain_ShouldMapScalarProperties()
    {
        var doc = CreateScalarProductDocument();

        var domain = _mapper.Map<EntityDefinition>(doc);

        AssertScalarDomain(domain, doc);
    }

    [Test]
    public void DocumentToDomain_ShouldMapSimpleFieldsAsBaseType()
    {
        var doc = CreateContactWithPhoneDocument();

        var domain = _mapper.Map<EntityDefinition>(doc);

        AssertSimplePhoneDomain(domain);
    }

    [Test]
    public void DocumentToDomain_ShouldMapComplexFieldsAsDerivedType()
    {
        var doc = CreateCustomerWithAddressDocument();

        var domain = _mapper.Map<EntityDefinition>(doc);

        AssertAddressDomain(domain);
    }

    [Test]
    public void DocumentToDomain_ShouldMapNestedComplexFields()
    {
        var doc = CreateOrderWithNestedItemsDocument();

        var domain = _mapper.Map<EntityDefinition>(doc);

        AssertNestedItemsDomain(domain);
    }

    #endregion

    #region Round-trip

    [Test]
    public void RoundTrip_DomainToDocumentAndBack_ShouldPreserveData()
    {
        var original = CreateRoundTripUser();

        var doc = _mapper.Map<EntityDefinitionDocument>(original);
        var roundTripped = _mapper.Map<EntityDefinition>(doc);

        AssertRoundTripUser(roundTripped, original);
    }

    [Test]
    public void DomainToDocument_ShouldMapReferences()
    {
        var relatedId = Guid.CreateVersion7();
        var domain = CreateOrderWithCustomerReference(relatedId);

        var doc = _mapper.Map<EntityDefinitionDocument>(domain);

        AssertCustomerReferenceDocument(doc, relatedId);
    }

    [Test]
    public void DocumentToDomain_ShouldMapReferences()
    {
        var relatedId = Guid.CreateVersion7();
        var doc = CreateLineItemWithOrderReference(relatedId);

        var domain = _mapper.Map<EntityDefinition>(doc);

        AssertOrderReferenceDomain(domain, relatedId);
    }

    #endregion

    private static void AddStoreMappingProfile(IMapperConfigurationExpression cfg)
    {
        cfg.AddProfile<EntityDefinitionStoreMappingProfile>();
    }

    private static EntityDefinition CreateScalarCustomer()
    {
        var now = DateTime.UtcNow;
        return new EntityDefinition(fields: null)
        {
            Id = Guid.CreateVersion7(),
            ETag = 3,
            SchemaName = "customer",
            DisplayName = "Customer",
            Description = "A customer",
            IsAbstract = true,
            ExtendsEntityId = Guid.CreateVersion7(),
            CreatedAt = now,
            UpdatedAt = now,
            Metadata = new EntityMetadata { Tags = ["crm", "core"] }
        };
    }

    private static void AssertScalarDocument(EntityDefinitionDocument doc, EntityDefinition domain)
    {
        doc.Id.Should().Be(domain.Id);
        doc.ETag.Should().Be(3);
        doc.SchemaName.Should().Be("customer");
        doc.DisplayName.Should().Be("Customer");
        doc.Description.Should().Be("A customer");
        doc.IsAbstract.Should().BeTrue();
        doc.ExtendsEntityId.Should().Be(domain.ExtendsEntityId);
        doc.CreatedAt.Should().Be(domain.CreatedAt);
        doc.UpdatedAt.Should().Be(domain.UpdatedAt);
        doc.Metadata.Tags.Should().Contain("crm");
        doc.Metadata.Tags.Should().Contain("core");
    }

    private static EntityDefinition CreateContactWithEmail()
    {
        return new EntityDefinition(
        [
            new FieldDefinition
            {
                SchemaName = "email",
                DisplayName = "Email",
                Type = FieldType.String
            }
        ])
        {
            Id = Guid.CreateVersion7(),
            DisplayName = "Contact"
        };
    }

    private static void AssertSimpleEmailDocument(EntityDefinitionDocument doc)
    {
        doc.Fields.Count.Should().Be(1);
        var field = doc.Fields[0];
        field.Should().BeOfType<FieldDefinitionDocument>();
        field.Should().NotBeOfType<ComplexFieldDefinitionDocument>();
        field.SchemaName.Should().Be("email");
        field.DisplayName.Should().Be("Email");
        field.Type.Should().Be("String");
    }

    private static EntityDefinition CreateCustomerWithAddress()
    {
        return new EntityDefinition([CreateAddressField()])
        {
            Id = Guid.CreateVersion7(),
            DisplayName = "Customer"
        };
    }

    private static ComplexFieldDefinition CreateAddressField()
    {
        return new ComplexFieldDefinition
        {
            SchemaName = "address",
            DisplayName = "Address",
            Type = FieldType.Object,
            Fields =
            [
                new FieldDefinition
                {
                    SchemaName = "city",
                    DisplayName = "City",
                    Type = FieldType.String
                }
            ]
        };
    }

    private static void AssertAddressDocument(EntityDefinitionDocument doc)
    {
        doc.Fields.Count.Should().Be(1);
        var complexDoc = doc.Fields[0].Should().BeOfType<ComplexFieldDefinitionDocument>().Which;
        complexDoc.SchemaName.Should().Be("address");
        complexDoc.DisplayName.Should().Be("Address");
        complexDoc.Type.Should().Be("Object");
        complexDoc.Fields.Count.Should().Be(1);
        complexDoc.Fields[0].Should().BeOfType<FieldDefinitionDocument>();
        complexDoc.Fields[0].SchemaName.Should().Be("city");
        complexDoc.Fields[0].Type.Should().Be("String");
    }

    private static EntityDefinition CreateOrderWithNestedItems()
    {
        return new EntityDefinition([CreateNestedItemsField()])
        {
            Id = Guid.CreateVersion7(),
            DisplayName = "Order"
        };
    }

    private static ComplexFieldDefinition CreateNestedItemsField()
    {
        return new ComplexFieldDefinition
        {
            SchemaName = "items",
            DisplayName = "Items",
            Type = FieldType.Array,
            Fields = [CreateNestedDetailsField()]
        };
    }

    private static ComplexFieldDefinition CreateNestedDetailsField()
    {
        return new ComplexFieldDefinition
        {
            SchemaName = "details",
            DisplayName = "Details",
            Type = FieldType.Object,
            Fields =
            [
                new FieldDefinition
                {
                    SchemaName = "sku",
                    DisplayName = "SKU",
                    Type = FieldType.String
                }
            ]
        };
    }

    private static void AssertNestedItemsDocument(EntityDefinitionDocument doc)
    {
        var outerComplex = doc.Fields[0].Should().BeOfType<ComplexFieldDefinitionDocument>().Which;
        outerComplex.Type.Should().Be("Array");
        var innerComplex = outerComplex.Fields[0].Should().BeOfType<ComplexFieldDefinitionDocument>().Which;
        innerComplex.SchemaName.Should().Be("details");
        innerComplex.Type.Should().Be("Object");
        innerComplex.Fields[0].Should().BeOfType<FieldDefinitionDocument>();
        innerComplex.Fields[0].SchemaName.Should().Be("sku");
    }

    private static EntityDefinitionDocument CreateScalarProductDocument()
    {
        var now = DateTime.UtcNow;
        return new EntityDefinitionDocument
        {
            Id = Guid.CreateVersion7(),
            ETag = 5,
            SchemaName = "product",
            DisplayName = "Product",
            Description = "A product",
            IsAbstract = false,
            ExtendsEntityId = Guid.CreateVersion7(),
            Fields = [],
            Metadata = new EntityMetadataDocument { Tags = ["catalog"] },
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    private static void AssertScalarDomain(EntityDefinition domain, EntityDefinitionDocument doc)
    {
        domain.Id.Should().Be(doc.Id);
        domain.ETag.Should().Be(5);
        domain.SchemaName.Should().Be("product");
        domain.DisplayName.Should().Be("Product");
        domain.Description.Should().Be("A product");
        domain.IsAbstract.Should().BeFalse();
        domain.ExtendsEntityId.Should().Be(doc.ExtendsEntityId);
        domain.CreatedAt.Should().Be(doc.CreatedAt);
        domain.UpdatedAt.Should().Be(doc.UpdatedAt);
        domain.Metadata.Tags.Should().Contain("catalog");
    }

    private static EntityDefinitionDocument CreateContactWithPhoneDocument()
    {
        return new EntityDefinitionDocument
        {
            Id = Guid.CreateVersion7(),
            SchemaName = "contact",
            DisplayName = "Contact",
            Fields =
            [
                new FieldDefinitionDocument
                {
                    SchemaName = "phone",
                    DisplayName = "Phone",
                    Type = "String"
                }
            ]
        };
    }

    private static void AssertSimplePhoneDomain(EntityDefinition domain)
    {
        domain.Fields.Count.Should().Be(1);
        var field = domain.Fields[0];
        field.Should().BeOfType<FieldDefinition>();
        field.Should().NotBeOfType<ComplexFieldDefinition>();
        field.SchemaName.Should().Be("phone");
        field.DisplayName.Should().Be("Phone");
        field.Type.Should().Be(FieldType.String);
    }

    private static EntityDefinitionDocument CreateCustomerWithAddressDocument()
    {
        return new EntityDefinitionDocument
        {
            Id = Guid.CreateVersion7(),
            SchemaName = "customer",
            DisplayName = "Customer",
            Fields = [CreateAddressDocument()]
        };
    }

    private static ComplexFieldDefinitionDocument CreateAddressDocument()
    {
        return new ComplexFieldDefinitionDocument
        {
            SchemaName = "address",
            DisplayName = "Address",
            Type = "Object",
            Fields =
            [
                new FieldDefinitionDocument
                {
                    SchemaName = "street",
                    DisplayName = "Street",
                    Type = "String"
                }
            ]
        };
    }

    private static void AssertAddressDomain(EntityDefinition domain)
    {
        domain.Fields.Count.Should().Be(1);
        var complex = domain.Fields[0].Should().BeOfType<ComplexFieldDefinition>().Which;
        complex.SchemaName.Should().Be("address");
        complex.Type.Should().Be(FieldType.Object);
        complex.Fields.Count.Should().Be(1);
        complex.Fields[0].Should().BeOfType<FieldDefinition>();
        complex.Fields[0].SchemaName.Should().Be("street");
        complex.Fields[0].Type.Should().Be(FieldType.String);
    }

    private static EntityDefinitionDocument CreateOrderWithNestedItemsDocument()
    {
        return new EntityDefinitionDocument
        {
            Id = Guid.CreateVersion7(),
            SchemaName = "order",
            DisplayName = "Order",
            Fields = [CreateNestedItemsDocument()]
        };
    }

    private static ComplexFieldDefinitionDocument CreateNestedItemsDocument()
    {
        return new ComplexFieldDefinitionDocument
        {
            SchemaName = "items",
            DisplayName = "Items",
            Type = "Array",
            Fields = [CreateNestedMetaDocument()]
        };
    }

    private static ComplexFieldDefinitionDocument CreateNestedMetaDocument()
    {
        return new ComplexFieldDefinitionDocument
        {
            SchemaName = "meta",
            DisplayName = "Meta",
            Type = "Object",
            Fields =
            [
                new FieldDefinitionDocument
                {
                    SchemaName = "label",
                    DisplayName = "Label",
                    Type = "String"
                }
            ]
        };
    }

    private static void AssertNestedItemsDomain(EntityDefinition domain)
    {
        var outer = domain.Fields[0].Should().BeOfType<ComplexFieldDefinition>().Which;
        outer.Type.Should().Be(FieldType.Array);
        var inner = outer.Fields[0].Should().BeOfType<ComplexFieldDefinition>().Which;
        inner.SchemaName.Should().Be("meta");
        inner.Type.Should().Be(FieldType.Object);
        inner.Fields[0].Should().BeOfType<FieldDefinition>();
        inner.Fields[0].SchemaName.Should().Be("label");
    }

    private static EntityDefinition CreateRoundTripUser()
    {
        return new EntityDefinition([CreateNameField(), CreateProfileField()])
        {
            Id = Guid.CreateVersion7(),
            ETag = 10,
            SchemaName = "user",
            DisplayName = "User",
            Description = "A user",
            Metadata = new EntityMetadata { Tags = ["identity"] },
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    private static FieldDefinition CreateNameField()
    {
        return new FieldDefinition
        {
            SchemaName = "name",
            DisplayName = "Name",
            Type = FieldType.String
        };
    }

    private static ComplexFieldDefinition CreateProfileField()
    {
        return new ComplexFieldDefinition
        {
            SchemaName = "profile",
            DisplayName = "Profile",
            Type = FieldType.Object,
            Fields =
            [
                new FieldDefinition
                {
                    SchemaName = "bio",
                    DisplayName = "Bio",
                    Type = FieldType.String
                }
            ]
        };
    }

    private static void AssertRoundTripUser(EntityDefinition roundTripped, EntityDefinition original)
    {
        AssertRoundTripIdentity(roundTripped, original);
        AssertRoundTripFields(roundTripped);
        roundTripped.Metadata.Tags.Should().Contain("identity");
    }

    private static void AssertRoundTripIdentity(EntityDefinition roundTripped, EntityDefinition original)
    {
        roundTripped.Id.Should().Be(original.Id);
        roundTripped.ETag.Should().Be(original.ETag);
        roundTripped.SchemaName.Should().Be("user");
        roundTripped.DisplayName.Should().Be("User");
        roundTripped.Description.Should().Be("A user");
        roundTripped.Fields.Count.Should().Be(2);
    }

    private static void AssertRoundTripFields(EntityDefinition roundTripped)
    {
        var simple = roundTripped.Fields[0];
        simple.Should().BeOfType<FieldDefinition>();
        simple.SchemaName.Should().Be("name");

        var complex = roundTripped.Fields[1].Should().BeOfType<ComplexFieldDefinition>().Which;
        complex.SchemaName.Should().Be("profile");
        complex.Type.Should().Be(FieldType.Object);
        complex.Fields.Count.Should().Be(1);
        complex.Fields[0].SchemaName.Should().Be("bio");
    }

    private static EntityDefinition CreateOrderWithCustomerReference(Guid relatedId)
    {
        return new EntityDefinition(fields: null, references:
        [
            new EntityReference
            {
                SchemaName = "customer",
                ReferenceType = EntityReferenceType.OneToMany,
                RelatedEntityDefinitionId = relatedId,
                RelatedEntitySchemaName = "customer"
            }
        ])
        {
            Id = Guid.CreateVersion7(),
            DisplayName = "Order"
        };
    }

    private static void AssertCustomerReferenceDocument(EntityDefinitionDocument doc, Guid relatedId)
    {
        doc.References.Count.Should().Be(1);
        doc.References[0].SchemaName.Should().Be("customer");
        doc.References[0].ReferenceType.Should().Be("OneToMany");
        doc.References[0].RelatedEntityDefinitionId.Should().Be(relatedId);
        doc.References[0].RelatedEntitySchemaName.Should().Be("customer");
    }

    private static EntityDefinitionDocument CreateLineItemWithOrderReference(Guid relatedId)
    {
        return new EntityDefinitionDocument
        {
            Id = Guid.CreateVersion7(),
            SchemaName = "lineItem",
            DisplayName = "Line Item",
            References =
            [
                new EntityReferenceDocument
                {
                    SchemaName = "order",
                    ReferenceType = "ManyToOne",
                    RelatedEntityDefinitionId = relatedId,
                    RelatedEntitySchemaName = "order"
                }
            ]
        };
    }

    private static void AssertOrderReferenceDomain(EntityDefinition domain, Guid relatedId)
    {
        domain.References.Count.Should().Be(1);
        domain.References[0].SchemaName.Should().Be("order");
        domain.References[0].ReferenceType.Should().Be(EntityReferenceType.ManyToOne);
        domain.References[0].RelatedEntityDefinitionId.Should().Be(relatedId);
        domain.References[0].RelatedEntitySchemaName.Should().Be("order");
    }
}

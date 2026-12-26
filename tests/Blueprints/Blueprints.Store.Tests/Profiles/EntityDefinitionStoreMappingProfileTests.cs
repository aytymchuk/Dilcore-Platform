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
        // Arrange
        var domain = CreateScalarCustomer();

        // Act
        var doc = _mapper.Map<EntityDefinitionDocument>(domain);

        // Assert
        AssertScalarDocument(doc, domain);
    }

    [Test]
    public void DomainToDocument_ShouldMapSimpleFieldsAsBaseType()
    {
        // Arrange
        var domain = CreateContactWithEmail();

        // Act
        var doc = _mapper.Map<EntityDefinitionDocument>(domain);

        // Assert
        AssertSimpleEmailDocument(doc);
    }

    [Test]
    public void DomainToDocument_ShouldMapComplexFieldsAsDerivedType()
    {
        // Arrange
        var domain = CreateCustomerWithAddress();

        // Act
        var doc = _mapper.Map<EntityDefinitionDocument>(domain);

        // Assert
        AssertAddressDocument(doc);
    }

    [Test]
    public void DomainToDocument_ShouldMapNestedComplexFields()
    {
        // Arrange
        var domain = CreateOrderWithNestedItems();

        // Act
        var doc = _mapper.Map<EntityDefinitionDocument>(domain);

        // Assert
        AssertNestedItemsDocument(doc);
    }

    #endregion

    #region Document → Domain

    [Test]
    public void DocumentToDomain_ShouldMapScalarProperties()
    {
        // Arrange
        var doc = CreateScalarProductDocument();

        // Act
        var domain = _mapper.Map<EntityDefinition>(doc);

        // Assert
        AssertScalarDomain(domain, doc);
    }

    [Test]
    public void DocumentToDomain_ShouldMapSimpleFieldsAsBaseType()
    {
        // Arrange
        var doc = CreateContactWithPhoneDocument();

        // Act
        var domain = _mapper.Map<EntityDefinition>(doc);

        // Assert
        AssertSimplePhoneDomain(domain);
    }

    [Test]
    public void DocumentToDomain_ShouldMapComplexFieldsAsDerivedType()
    {
        // Arrange
        var doc = CreateCustomerWithAddressDocument();

        // Act
        var domain = _mapper.Map<EntityDefinition>(doc);

        // Assert
        AssertAddressDomain(domain);
    }

    [Test]
    public void DocumentToDomain_ShouldMapNestedComplexFields()
    {
        // Arrange
        var doc = CreateOrderWithNestedItemsDocument();

        // Act
        var domain = _mapper.Map<EntityDefinition>(doc);

        // Assert
        AssertNestedItemsDomain(domain);
    }

    #endregion

    #region Round-trip

    [Test]
    public void RoundTrip_DomainToDocumentAndBack_ShouldPreserveData()
    {
        // Arrange
        var original = CreateRoundTripUser();

        // Act
        var doc = _mapper.Map<EntityDefinitionDocument>(original);
        var roundTripped = _mapper.Map<EntityDefinition>(doc);

        // Assert
        AssertRoundTripUser(roundTripped, original);
    }

    [Test]
    public void DomainToDocument_ShouldMapReferences()
    {
        // Arrange
        var relatedId = Guid.CreateVersion7();
        var domain = CreateOrderWithCustomerReference(relatedId);

        // Act
        var doc = _mapper.Map<EntityDefinitionDocument>(domain);

        // Assert
        AssertCustomerReferenceDocument(doc, relatedId);
    }

    [Test]
    public void DocumentToDomain_ShouldMapReferences()
    {
        // Arrange
        var relatedId = Guid.CreateVersion7();
        var doc = CreateLineItemWithOrderReference(relatedId);

        // Act
        var domain = _mapper.Map<EntityDefinition>(doc);

        // Assert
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
        doc.Id.ShouldBe(domain.Id);
        doc.ETag.ShouldBe(3);
        doc.SchemaName.ShouldBe("customer");
        doc.DisplayName.ShouldBe("Customer");
        doc.Description.ShouldBe("A customer");
        doc.IsAbstract.ShouldBeTrue();
        doc.ExtendsEntityId.ShouldBe(domain.ExtendsEntityId);
        doc.CreatedAt.ShouldBe(domain.CreatedAt);
        doc.UpdatedAt.ShouldBe(domain.UpdatedAt);
        doc.Metadata.Tags.ShouldContain("crm");
        doc.Metadata.Tags.ShouldContain("core");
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
        doc.Fields.Count.ShouldBe(1);
        var field = doc.Fields[0];
        field.ShouldBeOfType<FieldDefinitionDocument>();
        field.ShouldNotBeOfType<ComplexFieldDefinitionDocument>();
        field.SchemaName.ShouldBe("email");
        field.DisplayName.ShouldBe("Email");
        field.Type.ShouldBe("String");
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
        doc.Fields.Count.ShouldBe(1);
        var complexDoc = doc.Fields[0].ShouldBeOfType<ComplexFieldDefinitionDocument>();
        complexDoc.SchemaName.ShouldBe("address");
        complexDoc.DisplayName.ShouldBe("Address");
        complexDoc.Type.ShouldBe("Object");
        complexDoc.Fields.Count.ShouldBe(1);
        complexDoc.Fields[0].ShouldBeOfType<FieldDefinitionDocument>();
        complexDoc.Fields[0].SchemaName.ShouldBe("city");
        complexDoc.Fields[0].Type.ShouldBe("String");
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
        var outerComplex = doc.Fields[0].ShouldBeOfType<ComplexFieldDefinitionDocument>();
        outerComplex.Type.ShouldBe("Array");
        var innerComplex = outerComplex.Fields[0].ShouldBeOfType<ComplexFieldDefinitionDocument>();
        innerComplex.SchemaName.ShouldBe("details");
        innerComplex.Type.ShouldBe("Object");
        innerComplex.Fields[0].ShouldBeOfType<FieldDefinitionDocument>();
        innerComplex.Fields[0].SchemaName.ShouldBe("sku");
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
        domain.Id.ShouldBe(doc.Id);
        domain.ETag.ShouldBe(5);
        domain.SchemaName.ShouldBe("product");
        domain.DisplayName.ShouldBe("Product");
        domain.Description.ShouldBe("A product");
        domain.IsAbstract.ShouldBeFalse();
        domain.ExtendsEntityId.ShouldBe(doc.ExtendsEntityId);
        domain.CreatedAt.ShouldBe(doc.CreatedAt);
        domain.UpdatedAt.ShouldBe(doc.UpdatedAt);
        domain.Metadata.Tags.ShouldContain("catalog");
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
        domain.Fields.Count.ShouldBe(1);
        var field = domain.Fields[0];
        field.ShouldBeOfType<FieldDefinition>();
        field.ShouldNotBeOfType<ComplexFieldDefinition>();
        field.SchemaName.ShouldBe("phone");
        field.DisplayName.ShouldBe("Phone");
        field.Type.ShouldBe(FieldType.String);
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
        domain.Fields.Count.ShouldBe(1);
        var complex = domain.Fields[0].ShouldBeOfType<ComplexFieldDefinition>();
        complex.SchemaName.ShouldBe("address");
        complex.Type.ShouldBe(FieldType.Object);
        complex.Fields.Count.ShouldBe(1);
        complex.Fields[0].ShouldBeOfType<FieldDefinition>();
        complex.Fields[0].SchemaName.ShouldBe("street");
        complex.Fields[0].Type.ShouldBe(FieldType.String);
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
        var outer = domain.Fields[0].ShouldBeOfType<ComplexFieldDefinition>();
        outer.Type.ShouldBe(FieldType.Array);
        var inner = outer.Fields[0].ShouldBeOfType<ComplexFieldDefinition>();
        inner.SchemaName.ShouldBe("meta");
        inner.Type.ShouldBe(FieldType.Object);
        inner.Fields[0].ShouldBeOfType<FieldDefinition>();
        inner.Fields[0].SchemaName.ShouldBe("label");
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
        roundTripped.Metadata.Tags.ShouldContain("identity");
    }

    private static void AssertRoundTripIdentity(EntityDefinition roundTripped, EntityDefinition original)
    {
        roundTripped.Id.ShouldBe(original.Id);
        roundTripped.ETag.ShouldBe(original.ETag);
        roundTripped.SchemaName.ShouldBe("user");
        roundTripped.DisplayName.ShouldBe("User");
        roundTripped.Description.ShouldBe("A user");
        roundTripped.Fields.Count.ShouldBe(2);
    }

    private static void AssertRoundTripFields(EntityDefinition roundTripped)
    {
        var simple = roundTripped.Fields[0];
        simple.ShouldBeOfType<FieldDefinition>();
        simple.SchemaName.ShouldBe("name");

        var complex = roundTripped.Fields[1].ShouldBeOfType<ComplexFieldDefinition>();
        complex.SchemaName.ShouldBe("profile");
        complex.Type.ShouldBe(FieldType.Object);
        complex.Fields.Count.ShouldBe(1);
        complex.Fields[0].SchemaName.ShouldBe("bio");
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
        doc.References.Count.ShouldBe(1);
        doc.References[0].SchemaName.ShouldBe("customer");
        doc.References[0].ReferenceType.ShouldBe("OneToMany");
        doc.References[0].RelatedEntityDefinitionId.ShouldBe(relatedId);
        doc.References[0].RelatedEntitySchemaName.ShouldBe("customer");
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
        domain.References.Count.ShouldBe(1);
        domain.References[0].SchemaName.ShouldBe("order");
        domain.References[0].ReferenceType.ShouldBe(EntityReferenceType.ManyToOne);
        domain.References[0].RelatedEntityDefinitionId.ShouldBe(relatedId);
        domain.References[0].RelatedEntitySchemaName.ShouldBe("order");
    }
}
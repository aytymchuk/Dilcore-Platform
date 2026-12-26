using Dilcore.Blueprints.Actors;
using Dilcore.Blueprints.Domain.Entities;
using Dilcore.Blueprints.Domain.Entities.Fields;

namespace Dilcore.Blueprints.Actors.Tests.Profiles;

internal static class EntityDefinitionStateMappingTestData
{
    public static EntityDefinitionState CreateCustomerState(Guid id, Guid extendsId, DateTime now)
    {
        return new EntityDefinitionState
        {
            Id = id,
            ETag = 42,
            SchemaName = "customer",
            DisplayName = "Customer",
            Description = "Customer entity",
            IsAbstract = true,
            ExtendsEntityId = extendsId,
            Fields = [],
            Tags = ["crm"],
            CreatedAt = now,
            UpdatedAt = now,
            IsCreated = true
        };
    }

    public static EntityDefinitionState CreateStateWithEmailField()
    {
        return new EntityDefinitionState
        {
            Id = Guid.CreateVersion7(),
            DisplayName = "Test",
            Fields = [FieldDefinitionGrainDtoFactory.Create("email", "Email", "String")],
            IsCreated = true
        };
    }

    public static EntityDefinitionState CreateStateWithAddressField()
    {
        return new EntityDefinitionState
        {
            Id = Guid.CreateVersion7(),
            DisplayName = "Test",
            Fields =
            [
                FieldDefinitionGrainDtoFactory.Create(
                    "address",
                    "Address",
                    "Object",
                    [FieldDefinitionGrainDtoFactory.Create("city", "City", "String")])
            ],
            IsCreated = true
        };
    }

    public static EntityDefinition CreateOrderDomain(Guid id, Guid extendsId, DateTime now)
    {
        return new EntityDefinition(fields: null)
        {
            Id = id,
            ETag = 7,
            SchemaName = "order",
            DisplayName = "Order",
            Description = "Order entity",
            IsAbstract = false,
            ExtendsEntityId = extendsId,
            CreatedAt = now,
            UpdatedAt = now,
            Metadata = new EntityMetadata { Tags = ["sales", "core"] }
        };
    }

    public static EntityDefinition CreatePersonDomain()
    {
        return new EntityDefinition(
        [
            new FieldDefinition
            {
                SchemaName = "age",
                DisplayName = "Age",
                Type = FieldType.Number
            }
        ])
        {
            Id = Guid.CreateVersion7(),
            DisplayName = "Person"
        };
    }

    public static EntityDefinition CreateOrderWithItemsDomain()
    {
        return new EntityDefinition([CreateItemsField()])
        {
            Id = Guid.CreateVersion7(),
            DisplayName = "Order"
        };
    }

    public static EntityDefinitionState CreateAccountRoundTripState()
    {
        return new EntityDefinitionState
        {
            Id = Guid.CreateVersion7(),
            ETag = 5,
            SchemaName = "account",
            DisplayName = "Account",
            Description = "An account",
            Fields = [CreateProfileField()],
            Tags = ["account"],
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsCreated = true
        };
    }

    public static EntityDefinitionState CreateOrderStateWithCustomerReference(Guid relatedId)
    {
        return new EntityDefinitionState
        {
            Id = Guid.CreateVersion7(),
            DisplayName = "Order",
            References =
            [
                new EntityReferenceGrainDto
                {
                    SchemaName = "customer",
                    ReferenceType = "OneToMany",
                    RelatedEntityDefinitionId = relatedId,
                    RelatedEntitySchemaName = "customer"
                }
            ],
            IsCreated = true
        };
    }

    public static EntityDefinition CreateLineItemDomainWithOrderReference(Guid relatedId)
    {
        return new EntityDefinition(fields: null, references:
        [
            new EntityReference
            {
                SchemaName = "order",
                ReferenceType = EntityReferenceType.ManyToOne,
                RelatedEntityDefinitionId = relatedId,
                RelatedEntitySchemaName = "order"
            }
        ])
        {
            Id = Guid.CreateVersion7(),
            DisplayName = "LineItem"
        };
    }

    private static ComplexFieldDefinition CreateItemsField()
    {
        return new ComplexFieldDefinition
        {
            SchemaName = "items",
            DisplayName = "Items",
            Type = FieldType.Array,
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

    private static FieldDefinitionGrainDto CreateProfileField()
    {
        return FieldDefinitionGrainDtoFactory.Create(
            "profile",
            "Profile",
            "Object",
            [FieldDefinitionGrainDtoFactory.Create("bio", "Bio", "String")]);
    }
}

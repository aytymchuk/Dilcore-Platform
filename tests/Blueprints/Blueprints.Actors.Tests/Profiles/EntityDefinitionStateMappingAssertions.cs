using Dilcore.Blueprints.Actors;
using Dilcore.Blueprints.Domain.Entities;
using Dilcore.Blueprints.Domain.Entities.Fields;
using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests.Profiles;

internal static class EntityDefinitionStateMappingAssertions
{
    public static void AssertCustomerDomain(EntityDefinition domain, EntityDefinitionState state)
    {
        domain.Id.ShouldBe(state.Id);
        domain.ETag.ShouldBe(42);
        domain.SchemaName.ShouldBe("customer");
        domain.DisplayName.ShouldBe("Customer");
        domain.Description.ShouldBe("Customer entity");
        domain.IsAbstract.ShouldBeTrue();
        domain.ExtendsEntityId.ShouldBe(state.ExtendsEntityId);
        domain.CreatedAt.ShouldBe(state.CreatedAt);
        domain.UpdatedAt.ShouldBe(state.UpdatedAt);
        domain.Metadata.Tags.ShouldContain("crm");
    }

    public static void AssertEmailField(EntityDefinition domain)
    {
        domain.Fields.Count.ShouldBe(1);
        var field = domain.Fields[0];
        field.ShouldBeOfType<FieldDefinition>();
        field.ShouldNotBeOfType<ComplexFieldDefinition>();
        field.SchemaName.ShouldBe("email");
        field.DisplayName.ShouldBe("Email");
        field.Type.ShouldBe(FieldType.String);
    }

    public static void AssertAddressField(EntityDefinition domain)
    {
        domain.Fields.Count.ShouldBe(1);
        var complex = domain.Fields[0].ShouldBeOfType<ComplexFieldDefinition>();
        complex.SchemaName.ShouldBe("address");
        complex.Type.ShouldBe(FieldType.Object);
        complex.Fields.Count.ShouldBe(1);
        complex.Fields[0].SchemaName.ShouldBe("city");
        complex.Fields[0].Type.ShouldBe(FieldType.String);
    }

    public static void AssertOrderState(EntityDefinitionState state, EntityDefinition domain)
    {
        state.Id.ShouldBe(domain.Id);
        state.ETag.ShouldBe(7);
        state.SchemaName.ShouldBe("order");
        state.DisplayName.ShouldBe("Order");
        state.Description.ShouldBe("Order entity");
        state.IsAbstract.ShouldBeFalse();
        state.ExtendsEntityId.ShouldBe(domain.ExtendsEntityId);
        state.CreatedAt.ShouldBe(domain.CreatedAt);
        state.UpdatedAt.ShouldBe(domain.UpdatedAt);
        state.Tags.Count.ShouldBe(2);
        state.Tags.ShouldContain("sales");
        state.Tags.ShouldContain("core");
        state.IsCreated.ShouldBeTrue();
    }

    public static void AssertAgeField(EntityDefinitionState state)
    {
        state.Fields.Count.ShouldBe(1);
        state.Fields[0].SchemaName.ShouldBe("age");
        state.Fields[0].Type.ShouldBe("Number");
        state.Fields[0].Fields.ShouldBeNull();
    }

    public static void AssertItemsField(EntityDefinitionState state)
    {
        state.Fields.Count.ShouldBe(1);
        var dto = state.Fields[0];
        dto.SchemaName.ShouldBe("items");
        dto.Type.ShouldBe("Array");
        dto.Fields.ShouldNotBeNull();
        dto.Fields!.Length.ShouldBe(1);
        dto.Fields[0].SchemaName.ShouldBe("sku");
        dto.Fields[0].Type.ShouldBe("String");
    }

    public static void AssertAccountRoundTrip(EntityDefinitionState roundTripped, EntityDefinitionState original)
    {
        roundTripped.Id.ShouldBe(original.Id);
        roundTripped.ETag.ShouldBe(original.ETag);
        roundTripped.SchemaName.ShouldBe(original.SchemaName);
        roundTripped.DisplayName.ShouldBe(original.DisplayName);
        roundTripped.Description.ShouldBe(original.Description);
        roundTripped.Fields.Count.ShouldBe(1);
        roundTripped.Fields[0].SchemaName.ShouldBe("profile");
        roundTripped.Fields[0].Fields.ShouldNotBeNull();
        roundTripped.Fields[0].Fields!.Length.ShouldBe(1);
        roundTripped.Fields[0].Fields![0].SchemaName.ShouldBe("bio");
        roundTripped.Tags.ShouldContain("account");
        roundTripped.IsCreated.ShouldBeTrue();
    }

    public static void AssertCustomerReference(EntityDefinition domain, Guid relatedId)
    {
        domain.References.Count.ShouldBe(1);
        domain.References[0].SchemaName.ShouldBe("customer");
        domain.References[0].ReferenceType.ShouldBe(EntityReferenceType.OneToMany);
        domain.References[0].RelatedEntityDefinitionId.ShouldBe(relatedId);
        domain.References[0].RelatedEntitySchemaName.ShouldBe("customer");
    }

    public static void AssertOrderReference(EntityDefinitionState state, Guid relatedId)
    {
        state.References.Count.ShouldBe(1);
        state.References[0].SchemaName.ShouldBe("order");
        state.References[0].ReferenceType.ShouldBe("ManyToOne");
        state.References[0].RelatedEntityDefinitionId.ShouldBe(relatedId);
        state.References[0].RelatedEntitySchemaName.ShouldBe("order");
    }
}

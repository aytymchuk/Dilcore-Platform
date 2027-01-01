using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests;

internal static class EntityDefinitionGrainAssertions
{
    public static void AssertValidationFailure(EntityDefinitionGrainResult result, string messageFragment)
    {
        result.IsSuccess.ShouldBeFalse();
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.ValidationErrorCode);
        result.ErrorMessage.ShouldNotBeNullOrEmpty();
        result.ErrorMessage!.ShouldContain(messageFragment);
        result.Entity.ShouldBeNull();
    }

    public static void AssertCreatedCustomerProfile(EntityDefinitionGrainResult result)
    {
        result.IsSuccess.ShouldBeTrue();
        result.Entity.ShouldNotBeNull();
        result.Entity.DisplayName.ShouldBe("Customer Profile");
        result.Entity.SchemaName.ShouldBe("customerProfile");
        result.Entity.Description.ShouldBe("Stores customer data");
        result.Entity.IsAbstract.ShouldBeFalse();
        result.Entity.ExtendsEntityId.ShouldBeNull();
        result.Entity.Fields.ShouldBeEmpty();
        result.Entity.Tags.ShouldBeEmpty();
        result.Entity.Id.ShouldNotBe(Guid.Empty);
        result.Entity.CreatedAt.ShouldBeGreaterThan(DateTime.MinValue);
        result.Entity.UpdatedAt.ShouldBe(result.Entity.CreatedAt);
    }

    public static void AssertPreservedContact(EntityDefinitionGrainDto entity, Guid extendsId)
    {
        entity.IsAbstract.ShouldBeTrue();
        entity.ExtendsEntityId.ShouldBe(extendsId);
        entity.Fields.Length.ShouldBe(2);
        entity.Fields[0].SchemaName.ShouldBe("firstName");
        entity.Fields[1].SchemaName.ShouldBe("address");
        entity.Fields[1].Fields.ShouldNotBeNull();
        entity.Fields[1].Fields!.Length.ShouldBe(1);
        entity.Fields[1].Fields![0].SchemaName.ShouldBe("street");
        entity.Tags.Length.ShouldBe(2);
        entity.Tags.ShouldContain("crm");
        entity.Tags.ShouldContain("core");
    }

    public static void AssertForwardCustomerReference(EntityDefinitionGrainDto entity, Guid targetId)
    {
        entity.References.Length.ShouldBe(1);
        entity.References[0].SchemaName.ShouldBe("customerIds");
        entity.References[0].ReferenceType.ShouldBe("OneToMany");
        entity.References[0].RelatedEntityDefinitionId.ShouldBe(targetId);
    }

    public static void AssertReverseReference(
        EntityDefinitionGrainDto? targetDto,
        string schemaName,
        string referenceType,
        Guid relatedId,
        string relatedSchemaName)
    {
        targetDto.ShouldNotBeNull();
        targetDto.References.Length.ShouldBe(1);
        targetDto.References[0].SchemaName.ShouldBe(schemaName);
        targetDto.References[0].ReferenceType.ShouldBe(referenceType);
        targetDto.References[0].RelatedEntityDefinitionId.ShouldBe(relatedId);
        targetDto.References[0].RelatedEntitySchemaName.ShouldBe(relatedSchemaName);
    }

    public static void AssertUpdatedAllProperties(EntityDefinitionGrainDto entity, Guid expectedId)
    {
        entity.Id.ShouldBe(expectedId);
        entity.DisplayName.ShouldBe("New Name");
        entity.SchemaName.ShouldBe("oldName");
        entity.Description.ShouldBe("Updated description");
        entity.IsAbstract.ShouldBeTrue();
        entity.Fields.Length.ShouldBe(1);
        entity.Fields[0].SchemaName.ShouldBe("email");
        entity.Tags.ShouldContain("updated");
    }

    public static void AssertPreservedFieldSchemaNames(EntityDefinitionGrainDto entity)
    {
        entity.Fields.Length.ShouldBe(3);
        entity.Fields[0].SchemaName.ShouldBe("firstName");
        entity.Fields[0].DisplayName.ShouldBe("Updated Display");
        entity.Fields[1].SchemaName.ShouldBe("lastName");
        entity.Fields[2].SchemaName.ShouldBe("emailAddress");
    }
}
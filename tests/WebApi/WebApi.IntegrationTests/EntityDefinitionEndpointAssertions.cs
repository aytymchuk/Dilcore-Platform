using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.WebApi.Client.Errors;
using FluentResults;
using Shouldly;

namespace Dilcore.WebApi.IntegrationTests;

internal static class EntityDefinitionEndpointAssertions
{
    public static int GetStatusCode(ResultBase result)
    {
        var apiError = result.Errors.OfType<ApiError>().FirstOrDefault();
        if (apiError is null)
        {
            throw new InvalidOperationException(
                $"Expected an ApiError but found: [{string.Join(", ", result.Errors.Select(FormatError))}]");
        }

        return apiError.StatusCode;
    }

    public static void AssertFailed(ResultBase result, int statusCode)
    {
        result.IsFailed.ShouldBeTrue();
        GetStatusCode(result).ShouldBe(statusCode);
    }

    public static void AssertCreatedCustomerProfile(EntityDefinitionDto entity)
    {
        entity.Id.ShouldNotBe(Guid.Empty);
        entity.DisplayName.ShouldBe("Customer Profile");
        entity.SchemaName.ShouldBe("customerProfile");
        entity.Description.ShouldBe("Test entity");
        entity.CreatedAt.ShouldBeGreaterThan(DateTime.MinValue);
    }

    public static void AssertNestedAddressFields(EntityDefinitionDto entity)
    {
        entity.Fields.Count.ShouldBe(2);
        entity.Fields[0].SchemaName.ShouldBe("emailAddress");
        entity.Fields[0].DisplayName.ShouldBe("Email Address");
        entity.Fields[1].SchemaName.ShouldBe("address");
        entity.Fields[1].DisplayName.ShouldBe("Address");
        AssertCityField(entity.Fields[1]);
    }

    public static void AssertUpdatedEntity(EntityDefinitionDto entity, Guid id)
    {
        entity.Id.ShouldBe(id);
        entity.DisplayName.ShouldBe("After Update");
        entity.SchemaName.ShouldBe("beforeUpdate");
        entity.Description.ShouldBe("Updated description");
        entity.Fields.Count.ShouldBe(1);
        entity.Fields[0].SchemaName.ShouldBe("newField");
        entity.Tags.ShouldContain("updated");
    }

    public static void AssertDeeplyNestedFields(EntityDefinitionDto entity)
    {
        var root = entity.Fields[0];
        root.Type.ShouldBe("Object");
        root.Fields![0].Type.ShouldBe("Array");
        root.Fields![0].Fields![0].Type.ShouldBe("Object");
        root.Fields![0].Fields![0].Fields![0].Type.ShouldBe("String");
    }

    public static void AssertReference(
        EntityDefinitionDto entity,
        string schemaName,
        string referenceType,
        Guid relatedId)
    {
        entity.References.Count.ShouldBe(1);
        entity.References[0].SchemaName.ShouldBe(schemaName);
        entity.References[0].ReferenceType.ShouldBe(referenceType);
        entity.References[0].RelatedEntityDefinitionId.ShouldBe(relatedId);
    }

    private static string FormatError(IError error) => $"{error.GetType().Name}: {error.Message}";

    private static void AssertCityField(FieldDefinitionDto address)
    {
        address.Fields.ShouldNotBeNull();
        address.Fields!.Count.ShouldBe(1);
        address.Fields![0].SchemaName.ShouldBe("city");
        address.Fields![0].DisplayName.ShouldBe("City");
    }
}

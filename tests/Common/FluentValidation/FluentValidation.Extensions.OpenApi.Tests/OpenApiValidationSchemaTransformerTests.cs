using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using FluentValidation.Validators;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Moq;
using Shouldly;

namespace Dilcore.FluentValidation.Extensions.OpenApi.Tests;

/// <summary>
/// Unit tests for OpenApiValidationSchemaTransformer verifying that FluentValidation
/// rules are correctly reflected into OpenAPI schema properties.
/// </summary>
[TestFixture]
public class OpenApiValidationSchemaTransformerTests
{
    private ServiceProvider _serviceProvider = null!;
    private JsonSerializerOptions _jsonOptions = null!;

    [SetUp]
    public void SetUp()
    {
        var services = new ServiceCollection();
        // Use the actual ValidationDto and validator from production code
        services.AddSingleton<IValidator<ValidationDto>, ValidationDtoValidator>();
        _serviceProvider = services.BuildServiceProvider();
        _jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver()
        };
    }

    [TearDown]
    public void TearDown()
    {
        _serviceProvider.Dispose();
    }

    [Test]
    public void Validator_IsCorrectlyRegistered()
    {
        // Arrange & Act
        var validatorType = typeof(IValidator<>).MakeGenericType(typeof(ValidationDto));
        var validator = _serviceProvider.GetService(validatorType) as IValidator;

        // Assert
        validator.ShouldNotBeNull();
        validator.ShouldBeOfType<ValidationDtoValidator>();
    }

    [Test]
    public void ValidatorDescriptor_ContainsRulesForName()
    {
        // Arrange
        var validator = _serviceProvider.GetService<IValidator<ValidationDto>>();
        validator.ShouldNotBeNull();

        // Act
        var descriptor = validator.CreateDescriptor();
        var rules = descriptor.GetRulesForMember("Name").ToList();

        // Assert
        rules.ShouldNotBeEmpty();
    }

    [Test]
    public async Task TransformAsync_WithRegisteredValidator_AppliesValidationRules()
    {
        var schema = await TransformValidationDtoAsync(_serviceProvider);

        AssertNameRules(schema);
        AssertEmailRules(schema);
        AssertAgeRules(schema);
        AssertPhoneRules(schema);
        schema.Required.ShouldContain("startDate");
    }

    [Test]
    public async Task TransformAsync_WithRegexEmailValidator_ExtractsPattern()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IValidator<RegexValidationDto>, RegexValidationDtoValidator>();
        using var provider = services.BuildServiceProvider();
        var schema = CreateEmailOnlySchema();

        await TransformAsync<RegexValidationDto>(provider, schema);

        var emailSchema = schema.Properties!["email"] as OpenApiSchema;
        emailSchema.ShouldNotBeNull();
        emailSchema.Format.ShouldBe("email");
        emailSchema.Pattern.ShouldBe("^.+@.+$");
    }

    [Test]
    public async Task TransformAsync_NoValidator_ReturnsUnmodifiedSchema()
    {
        var services = new ServiceCollection();
        using var emptyServiceProvider = services.BuildServiceProvider();
        var schema = await TransformValidationDtoAsync(emptyServiceProvider);

        schema.Required.ShouldBeNull();
        var nameSchema = schema.Properties!["name"] as OpenApiSchema;
        nameSchema!.MinLength.ShouldBeNull();
        nameSchema.MaxLength.ShouldBeNull();
    }

    [Test]
    public async Task TransformAsync_NullProperties_DoesNotThrow()
    {
        // Act & Assert - should not throw
        await Should.NotThrowAsync(TransformNullPropertiesAsync);
    }

    private async Task TransformNullPropertiesAsync()
    {
        var transformer = new OpenApiValidationSchemaTransformer(CreateScopeFactoryMock(_serviceProvider).Object);
        var schema = new OpenApiSchema { Properties = null };
        var context = CreateContext<ValidationDto>();
        await transformer.TransformAsync(schema, context, CancellationToken.None);
    }

    [Test]
    public async Task TransformAsync_EmptyProperties_DoesNotThrow()
    {
        // Act & Assert - should not throw
        await Should.NotThrowAsync(TransformEmptyPropertiesAsync);
    }

    private async Task TransformEmptyPropertiesAsync()
    {
        var transformer = new OpenApiValidationSchemaTransformer(CreateScopeFactoryMock(_serviceProvider).Object);
        var schema = new OpenApiSchema { Properties = new Dictionary<string, IOpenApiSchema>() };
        var context = CreateContext<ValidationDto>();
        await transformer.TransformAsync(schema, context, CancellationToken.None);
    }

    [Test]
    public void ToPascalCase_ConvertsCorrectly()
    {
        // This tests the internal helper method behavior indirectly
        // by verifying the transformer can match camelCase schema properties
        // to PascalCase C# property names

        // The transformer converts "name" -> "Name" for lookup
        var validator = _serviceProvider.GetService<IValidator<ValidationDto>>()!;
        var descriptor = validator.CreateDescriptor();

        // Verify that rules exist for the PascalCase property name
        var rulesForName = descriptor.GetRulesForMember("Name").ToList();
        rulesForName.ShouldNotBeEmpty();

        // But not for the camelCase version
        var rulesForCamelCase = descriptor.GetRulesForMember("name").ToList();
        rulesForCamelCase.ShouldBeEmpty();
    }

    /// <summary>
    /// Creates a schema matching the production ValidationDto structure.
    /// </summary>
    private static OpenApiSchema CreateValidationDtoSchema()
    {
        return new OpenApiSchema
        {
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["name"] = new OpenApiSchema { Type = JsonSchemaType.String },
                ["email"] = new OpenApiSchema { Type = JsonSchemaType.String },
                ["age"] = new OpenApiSchema { Type = JsonSchemaType.Integer },
                ["phoneNumber"] = new OpenApiSchema { Type = JsonSchemaType.String },
                ["website"] = new OpenApiSchema { Type = JsonSchemaType.String },
                ["tags"] = new OpenApiSchema { Type = JsonSchemaType.Array },
                ["startDate"] = new OpenApiSchema { Type = JsonSchemaType.String },
                ["endDate"] = new OpenApiSchema { Type = JsonSchemaType.String }
            }
        };
    }

    private async Task<OpenApiSchema> TransformValidationDtoAsync(IServiceProvider serviceProvider)
    {
        var schema = CreateValidationDtoSchema();
        await TransformAsync<ValidationDto>(serviceProvider, schema);
        return schema;
    }

    private async Task TransformAsync<T>(IServiceProvider serviceProvider, OpenApiSchema schema)
    {
        var transformer = new OpenApiValidationSchemaTransformer(CreateScopeFactoryMock(serviceProvider).Object);
        await transformer.TransformAsync(schema, CreateContext<T>(serviceProvider), CancellationToken.None);
    }

    private OpenApiSchemaTransformerContext CreateContext<T>(IServiceProvider? serviceProvider = null)
    {
        return new OpenApiSchemaTransformerContext
        {
            JsonTypeInfo = _jsonOptions.GetTypeInfo(typeof(T)),
            DocumentName = "v1",
            JsonPropertyInfo = null,
            ParameterDescription = null,
            ApplicationServices = serviceProvider ?? _serviceProvider
        };
    }

    private static OpenApiSchema CreateEmailOnlySchema()
    {
        return new OpenApiSchema
        {
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["email"] = new OpenApiSchema { Type = JsonSchemaType.String }
            }
        };
    }

    private static void AssertNameRules(OpenApiSchema schema)
    {
        schema.Required.ShouldNotBeNull();
        schema.Required.ShouldContain("name");
        var nameSchema = schema.Properties!["name"] as OpenApiSchema;
        nameSchema.ShouldNotBeNull();
        nameSchema.MinLength.ShouldBe(2);
        nameSchema.MaxLength.ShouldBe(100);
    }

    private static void AssertEmailRules(OpenApiSchema schema)
    {
        schema.Required.ShouldContain("email");
        var emailSchema = schema.Properties!["email"] as OpenApiSchema;
        emailSchema.ShouldNotBeNull();
        emailSchema.Format.ShouldBe("email");
        emailSchema.MaxLength.ShouldBe(255);
        emailSchema.Pattern.ShouldBeNull();
    }

    private static void AssertAgeRules(OpenApiSchema schema)
    {
        var ageSchema = schema.Properties!["age"] as OpenApiSchema;
        ageSchema.ShouldNotBeNull();
        ageSchema.Minimum.ShouldBe("0");
        ageSchema.Maximum.ShouldBe("150");
    }

    private static void AssertPhoneRules(OpenApiSchema schema)
    {
        var phoneSchema = schema.Properties!["phoneNumber"] as OpenApiSchema;
        phoneSchema.ShouldNotBeNull();
        phoneSchema.Pattern.ShouldBe(@"^\+?[1-9]\d{1,14}$");
    }

    private Mock<IServiceScopeFactory> CreateScopeFactoryMock(IServiceProvider serviceProvider)
    {
        var scopeFactoryMock = new Mock<IServiceScopeFactory>();
        var scopeMock = new Mock<IServiceScope>();
        scopeMock.Setup(s => s.ServiceProvider).Returns(serviceProvider);
        scopeFactoryMock.Setup(s => s.CreateScope()).Returns(scopeMock.Object);
        return scopeFactoryMock;
    }
}

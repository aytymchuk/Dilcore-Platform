using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Update;
using Dilcore.Results.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Errors;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using FluentResults;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;

namespace Dilcore.WebApi.IntegrationTests;

[TestFixture]
public class RelationshipErrorCodeEndpointTests
{
    private CustomWebApplicationFactory _factory = null!;
    private IBlueprintsClient _client = null!;
    private IDisposable _disposableClient = null!;
    private string _tenantId = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _factory = new CustomWebApplicationFactory();
        _tenantId = $"code-tenant-{Guid.CreateVersion7():N}";
        _factory.FakeUser.UserId = $"code-user-{Guid.CreateVersion7():N}";
        _factory.FakeUser.TenantId = _tenantId;
        await BaseIntegrationTest.SeedUserAndTenantAsync(_factory, _factory.FakeUser);
    }

    [SetUp]
    public void SetUp()
    {
        var typedClient = _factory.CreateTypedClient<IBlueprintsClient>(_tenantId);
        _disposableClient = typedClient;
        _client = typedClient.Client;
    }

    [TearDown]
    public void TearDown() => _disposableClient.Dispose();

    [OneTimeTearDown]
    public async Task OneTimeTearDownAsync() => await _factory.DisposeAsync();

    [TestCase("Buyer", "Payments", ProblemDetailsConstants.RelationshipNameTaken)]
    [TestCase("Payer", "Orders", ProblemDetailsConstants.RelatedRelationshipNameTaken)]
    public async Task Add_WithATakenName_ShouldSayWhichSide(string name, string reverseName, string code)
    {
        // Arrange
        var customer = await CreateAsync("Customer");
        var order = await CreateAsync("Order");
        await AddAsync(order.Id, Named(customer.Id, "buyer", "Buyer", "Orders"));

        // Act
        var result = await _client.SafeAddEntityReferenceAsync(
            order.Id, Named(customer.Id, "payer", name, reverseName));

        // Assert
        AssertRefused(result, 409, code);
    }

    [TestCase("buyer", "others", ProblemDetailsConstants.RelationshipSchemaNameRetired)]
    [TestCase("other", "purchases", ProblemDetailsConstants.RelatedRelationshipSchemaNameRetired)]
    public async Task Add_WithARetiredSchemaName_ShouldSayWhichSide(string schemaName, string reverse, string code)
    {
        // Arrange
        var customer = await CreateAsync("Customer");
        var order = await CreateAsync("Order");
        await AddAsync(order.Id, Named(customer.Id, "buyer", "Buyer", "Orders", "purchases"));
        (await _client.SafeRemoveEntityReferenceAsync(order.Id, "buyerId")).IsSuccess.ShouldBeTrue();

        // Act
        var result = await _client.SafeAddEntityReferenceAsync(
            order.Id, Named(customer.Id, schemaName, "Payer", "Payments", reverse));

        // Assert
        AssertRefused(result, 400, code);
    }

    [Test]
    public async Task Edit_WithOutdatedData_ShouldStayAPlainConflict()
    {
        // Arrange
        var customer = await CreateAsync("Customer");
        var order = await CreateAsync("Order");
        var added = await AddAsync(order.Id, Named(customer.Id, "buyer", "Buyer", "Orders"));
        var texts = new UpdateEntityReferenceDto { ETag = added.ETag - 1, Name = "Payer", ReverseName = "Bills" };

        // Act
        var result = await _client.SafeUpdateEntityReferenceAsync(order.Id, "buyerId", texts);

        // Assert
        AssertRefused(result, 409, ProblemDetailsConstants.Conflict);
    }

    private static void AssertRefused(ResultBase result, int statusCode, string code)
    {
        var error = result.Errors.OfType<ApiError>().Single();
        error.StatusCode.ShouldBe(statusCode);
        error.ReportedCode.ShouldBe(code);
    }

    private static CreateEntityReferenceDto Named(
        Guid relatedId, string schemaName, string name, string reverseName, string? reverseSchemaName = null)
    {
        var request = Reference(relatedId, "ManyToOne", schemaName);
        request.Name = name;
        request.ReverseName = reverseName;
        request.ReverseSchemaName = reverseSchemaName;
        return request;
    }

    private async Task<EntityDefinitionDto> CreateAsync(string prefix)
    {
        var request = NewCreateDto(displayName: $"{prefix} {Guid.CreateVersion7():N}");
        var created = await _client.SafeCreateEntityDefinitionAsync(request);
        created.IsSuccess.ShouldBeTrue();
        return created.Value;
    }

    private async Task<EntityDefinitionDto> AddAsync(Guid id, CreateEntityReferenceDto request)
    {
        var added = await _client.SafeAddEntityReferenceAsync(id, request);
        added.IsSuccess.ShouldBeTrue();
        return added.Value;
    }
}
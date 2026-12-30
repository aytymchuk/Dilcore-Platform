using System.Text.Json;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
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
public class EntityInBetweenEndpointTests
{
    private CustomWebApplicationFactory _factory = null!;
    private IBlueprintsClient _client = null!;
    private IDisposable _disposableClient = null!;
    private string _tenantId = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _factory = new CustomWebApplicationFactory();
        _tenantId = $"between-tenant-{Guid.CreateVersion7():N}";
        _factory.FakeUser.UserId = $"between-user-{Guid.CreateVersion7():N}";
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

    [Test]
    public async Task Create_EntityInBetween_ShouldShowWhereBothSidesLead()
    {
        // Arrange
        var order = await CreateAsync("Order");
        var product = await CreateAsync("Product");

        // Act
        var link = await CreateAsync(
            "Order product", Link(order.Id, "Order", "Lines"), Link(product.Id, "Product", "Orders"));

        // Assert
        AssertLeadsTo(await GetAsync(order.Id), product);
        AssertLeadsTo(await GetAsync(product.Id), order);
        AssertLeadsTo((await ListAsync(order.DisplayName)).Single(), product);
        link.References.ShouldAllBe(side => side.LeadsTo == null);
    }

    [Test]
    public async Task Create_ManyToManyWithItself_ShouldLeadBothSidesBackToTheEntity()
    {
        // Arrange
        var product = await CreateAsync("Product");

        // Act
        await CreateAsync("Product link", Link(product.Id, "First", "Links"), Link(product.Id, "Second", "Listed by"));

        // Assert
        var sides = (await GetAsync(product.Id)).References;
        sides.Count.ShouldBe(2);
        sides.ShouldAllBe(side => side.LeadsTo != null && side.LeadsTo.EntityId == product.Id);
    }

    [TestCase("Lines", "Links", 409, ProblemDetailsConstants.RelatedRelationshipNameTaken)]
    [TestCase("First", "Items", 409, ProblemDetailsConstants.RelationshipNameTaken)]
    public async Task Create_WhenTheSecondReferenceIsRefused_ShouldSayWhichAndSaveNothing(
        string name, string reverseName, int status, string code)
    {
        // Arrange
        var order = await CreateAsync("Order");
        var product = await CreateAsync("Product", Link(order.Id, "Links", "Old"));
        var request = NewCreateDto(displayName: $"Refused {Guid.CreateVersion7():N}");
        request.References = [Link(order.Id, "First", "Lines"), Link(product.Id, name, reverseName)];
        // Act
        var result = await _client.SafeCreateEntityDefinitionAsync(request);

        // Assert
        AssertRefused(result, status, code);
        (await ListAsync(request.DisplayName)).ShouldBeEmpty();
        (await GetAsync(order.Id)).References.Select(NameOf).ShouldBe(["Old"]);
        (await GetAsync(product.Id)).References.Select(NameOf).ShouldBe(["Links"]);
    }

    [Test]
    public async Task Create_WhenTheSecondTargetIsMissing_ShouldSayWhich()
    {
        // Arrange
        var order = await CreateAsync("Order");
        var request = NewCreateDto();
        request.References = [Link(order.Id, "Order", "Lines"), Link(Guid.CreateVersion7(), "Product", "Orders")];

        // Act
        var result = await _client.SafeCreateEntityDefinitionAsync(request);

        // Assert
        AssertRefused(result, 400, ProblemDetailsConstants.ValidationError);
        (await GetAsync(order.Id)).References.ShouldBeEmpty();
    }

    private static string? NameOf(EntityReferenceDto side) => side.Name;

    private static void AssertLeadsTo(EntityDefinitionDto entity, EntityDefinitionDto expected)
    {
        var leadsTo = entity.References.Single().LeadsTo.ShouldNotBeNull();
        leadsTo.EntityId.ShouldBe(expected.Id);
        leadsTo.EntityDisplayName.ShouldBe(expected.DisplayName);
    }

    private static void AssertRefused(ResultBase result, int statusCode, string code)
    {
        var error = result.Errors.OfType<ApiError>().Single();
        error.StatusCode.ShouldBe(statusCode);
        error.ReportedCode.ShouldBe(code);
        var errors = JsonSerializer.SerializeToElement(error.Extensions!["errors"]);
        errors.EnumerateObject().Single().Name.ShouldBe("references[1]");
    }

    private static CreateEntityReferenceDto Link(
        Guid relatedId, string name, string reverseName, string? schemaName = null)
    {
        var request = Reference(relatedId, "ManyToOne", schemaName);
        request.Name = name;
        request.ReverseName = reverseName;
        return request;
    }

    private async Task<EntityDefinitionDto> CreateAsync(string prefix, params CreateEntityReferenceDto[] references)
    {
        var request = NewCreateDto(displayName: $"{prefix} {Guid.CreateVersion7():N}");
        request.References = [.. references];
        var created = await _client.SafeCreateEntityDefinitionAsync(request);
        created.IsSuccess.ShouldBeTrue();
        return created.Value;
    }

    private async Task<EntityDefinitionDto> GetAsync(Guid id) =>
        (await _client.SafeGetEntityDefinitionAsync(id)).Value;

    private async Task<List<EntityDefinitionDto>> ListAsync(string search) =>
        (await _client.SafeGetEntityDefinitionsAsync(search: search)).Value.Items.ToList();
}
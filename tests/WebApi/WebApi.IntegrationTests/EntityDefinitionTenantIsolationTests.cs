using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Create;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using FluentResults;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionTenantIsolationAssertions;

namespace Dilcore.WebApi.IntegrationTests;

[TestFixture]
[NonParallelizable]
public class EntityDefinitionTenantIsolationTests
{
    private const string SecretDisplayName = "Secret Entity";

    private CustomWebApplicationFactory _factory = null!;
    private EntityDefinitionTenantIsolationClients _clients = null!;
    private string _tenantAId = null!;
    private string _tenantBId = null!;
    private string _userAId = null!;
    private string _userBId = null!;

    [SetUp]
    public async Task SetUpAsync()
    {
        _factory = new CustomWebApplicationFactory();
        CreateCallerIds();
        await SeedTenantsAsync(_factory);
        _clients = new EntityDefinitionTenantIsolationClients(_factory, _tenantAId, _tenantBId);
    }

    [TearDown]
    public async Task TearDownAsync()
    {
        _clients.Dispose();
        await _factory.DisposeAsync();
    }

    [Test]
    public async Task GetById_WhenOwnerReadsOwnEntity_ShouldReturn200()
    {
        // Arrange
        var created = await CreateSecretEntityAsync();

        // Act
        var result = await GetAsTenantAAsync(created.Id);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Id.ShouldBe(created.Id);
        result.Value.DisplayName.ShouldBe(SecretDisplayName);
    }

    [Test]
    public async Task GetById_WhenOtherTenantReadsActiveGrain_ShouldReturn404()
    {
        // Arrange
        var created = await CreateSecretEntityAsync();
        var unknown = await GetUnknownAsTenantBAsync();

        // Act
        var result = await GetAsTenantBAsync(created.Id);

        // Assert
        AssertSameNotFound(result, unknown);
        AssertDoesNotDisclose(result, _tenantAId, SecretDisplayName);
    }

    [Test]
    public async Task Update_WhenOtherTenantUpdatesActiveGrain_ShouldReturn404AndLeaveOwnerUnchanged()
    {
        // Arrange
        var created = await CreateSecretEntityAsync();
        var unknown = await UpdateUnknownAsTenantBAsync();

        // Act
        var result = await UpdateAsTenantBAsync(created.Id, created.ETag);

        // Assert
        AssertSameNotFound(result, unknown);
        AssertDoesNotDisclose(result, _tenantAId, SecretDisplayName);
        await AssertOwnerUnchangedAsync(created);
    }

    [Test]
    public async Task Delete_WhenOtherTenantDeletesActiveGrain_ShouldReturn404AndLeaveOwnerUnchanged()
    {
        // Arrange
        var created = await CreateSecretEntityAsync();
        var unknown = await DeleteUnknownAsTenantBAsync();

        // Act
        var result = await DeleteAsTenantBAsync(created.Id);

        // Assert
        AssertSameNotFound(result, unknown);
        AssertDoesNotDisclose(result, _tenantAId, SecretDisplayName);
        await AssertOwnerUnchangedAsync(created);
    }

    [Test]
    public async Task AddReference_WhenTargetBelongsToOtherTenant_ShouldReturn404AndLeaveOwnerUnchanged()
    {
        // Arrange
        var secret = await CreateSecretEntityAsync();
        var source = await CreateTenantBEntityAsync("Tenant B Source");
        var unknown = await AddUnknownTargetAsTenantBAsync(source.Id);

        // Act
        var result = await AddReferenceAsTenantBAsync(source.Id, secret.Id);

        // Assert
        AssertSameNotFound(result, unknown);
        AssertDoesNotDisclose(result, _tenantAId, SecretDisplayName);
        await AssertOwnerUnchangedAsync(secret);
        await AssertTenantBHasNoReferenceAsync(source.Id);
    }

    [Test]
    public async Task AddReference_WhenSourceBelongsToOtherTenant_ShouldReturn404AndLeaveOwnerUnchanged()
    {
        // Arrange
        var secret = await CreateSecretEntityAsync();
        var target = await CreateTenantBEntityAsync("Tenant B Target");
        var unknown = await AddUnknownSourceAsTenantBAsync(target.Id);

        // Act
        var result = await AddReferenceAsTenantBAsync(secret.Id, target.Id);

        // Assert
        AssertSameNotFound(result, unknown);
        AssertDoesNotDisclose(result, _tenantAId, SecretDisplayName);
        await AssertOwnerUnchangedAsync(secret);
    }

    [Test]
    public async Task RemoveReference_WhenSourceBelongsToOtherTenant_ShouldReturn404AndLeaveOwnerUnchanged()
    {
        // Arrange
        var secret = await CreateSecretEntityAsync();
        var unknown = await RemoveUnknownAsTenantBAsync();

        // Act
        var result = await RemoveReferenceAsTenantBAsync(secret.Id);

        // Assert
        AssertSameNotFound(result, unknown);
        AssertDoesNotDisclose(result, _tenantAId, SecretDisplayName);
        await AssertOwnerUnchangedAsync(secret);
    }

    [Test]
    public async Task Create_WhenExtendsEntityBelongsToOtherTenant_ShouldReturn400()
    {
        // Arrange
        var secret = await CreateSecretEntityAsync();

        // Act
        var result = await CreateAsTenantBAsync(NewCreateDto(
            displayName: "Tenant B Child",
            extendsEntityId: secret.Id));

        // Assert
        EntityDefinitionEndpointAssertions.AssertFailed(result, 400);
        AssertDoesNotDisclose(result, _tenantAId, SecretDisplayName);
        await AssertOwnerUnchangedAsync(secret);
    }

    [Test]
    public async Task GetById_WhenOtherTenantReadsInactiveGrainFirst_ShouldReturn404AndKeepOwnerAvailable()
    {
        // Arrange
        var created = await CreateSecretEntityAsync();
        await RestartFactoryAsync();
        var unknown = await GetUnknownAsTenantBAsync();

        // Act
        var otherTenant = await GetAsTenantBAsync(created.Id);
        var owner = await GetAsTenantAAsync(created.Id);

        // Assert
        AssertSameNotFound(otherTenant, unknown);
        AssertDoesNotDisclose(otherTenant, _tenantAId, SecretDisplayName);
        owner.IsSuccess.ShouldBeTrue();
        owner.Value.DisplayName.ShouldBe(SecretDisplayName);
    }

    private void CreateCallerIds()
    {
        _tenantAId = $"iso-a-{Guid.CreateVersion7():N}";
        _tenantBId = $"iso-b-{Guid.CreateVersion7():N}";
        _userAId = $"iso-user-a-{Guid.CreateVersion7():N}";
        _userBId = $"iso-user-b-{Guid.CreateVersion7():N}";
    }

    private async Task SeedTenantsAsync(CustomWebApplicationFactory factory)
    {
        await SeedCallerAsync(factory, _userAId, _tenantAId);
        await SeedCallerAsync(factory, _userBId, _tenantBId);
    }

    private static async Task SeedCallerAsync(CustomWebApplicationFactory factory, string userId, string tenantId)
    {
        factory.FakeUser.UserId = userId;
        factory.FakeUser.TenantId = tenantId;
        await BaseIntegrationTest.SeedUserAndTenantAsync(factory, factory.FakeUser);
    }

    private async Task<EntityDefinitionDto> CreateSecretEntityAsync()
    {
        _clients.UseTenantA(_userAId, _tenantAId);
        var result = await _clients.TenantA.SafeCreateEntityDefinitionAsync(
            NewCreateDto(displayName: SecretDisplayName));
        result.IsSuccess.ShouldBeTrue();
        return result.Value;
    }

    private async Task<EntityDefinitionDto> CreateTenantBEntityAsync(string displayName)
    {
        _clients.UseTenantB(_userBId, _tenantBId);
        var result = await _clients.TenantB.SafeCreateEntityDefinitionAsync(NewCreateDto(displayName: displayName));
        result.IsSuccess.ShouldBeTrue();
        return result.Value;
    }

    private Task<Result<EntityDefinitionDto>> GetAsTenantAAsync(Guid id)
    {
        _clients.UseTenantA(_userAId, _tenantAId);
        return _clients.TenantA.SafeGetEntityDefinitionAsync(id);
    }

    private Task<Result<EntityDefinitionDto>> GetAsTenantBAsync(Guid id)
    {
        _clients.UseTenantB(_userBId, _tenantBId);
        return _clients.TenantB.SafeGetEntityDefinitionAsync(id);
    }

    private Task<Result<EntityDefinitionDto>> GetUnknownAsTenantBAsync()
    {
        return GetAsTenantBAsync(Guid.CreateVersion7());
    }

    private Task<Result<EntityDefinitionDto>> UpdateAsTenantBAsync(Guid id, long eTag)
    {
        _clients.UseTenantB(_userBId, _tenantBId);
        return _clients.TenantB.SafeUpdateEntityDefinitionAsync(id, Update(eTag, displayName: "Hijacked"));
    }

    private Task<Result<EntityDefinitionDto>> UpdateUnknownAsTenantBAsync()
    {
        return UpdateAsTenantBAsync(Guid.CreateVersion7(), 1);
    }

    private Task<Result> DeleteAsTenantBAsync(Guid id)
    {
        _clients.UseTenantB(_userBId, _tenantBId);
        return _clients.TenantB.SafeDeleteEntityDefinitionAsync(id);
    }

    private Task<Result> DeleteUnknownAsTenantBAsync()
    {
        return DeleteAsTenantBAsync(Guid.CreateVersion7());
    }

    private Task<Result<EntityDefinitionDto>> AddReferenceAsTenantBAsync(Guid sourceId, Guid targetId)
    {
        _clients.UseTenantB(_userBId, _tenantBId);
        return _clients.TenantB.SafeAddEntityReferenceAsync(sourceId, Reference(targetId, "OneToMany"));
    }

    private Task<Result<EntityDefinitionDto>> AddUnknownTargetAsTenantBAsync(Guid sourceId)
    {
        return AddReferenceAsTenantBAsync(sourceId, Guid.CreateVersion7());
    }

    private Task<Result<EntityDefinitionDto>> AddUnknownSourceAsTenantBAsync(Guid targetId)
    {
        return AddReferenceAsTenantBAsync(Guid.CreateVersion7(), targetId);
    }

    private Task<Result> RemoveReferenceAsTenantBAsync(Guid sourceId)
    {
        _clients.UseTenantB(_userBId, _tenantBId);
        return _clients.TenantB.SafeRemoveEntityReferenceAsync(sourceId, "missing");
    }

    private Task<Result> RemoveUnknownAsTenantBAsync()
    {
        return RemoveReferenceAsTenantBAsync(Guid.CreateVersion7());
    }

    private Task<Result<EntityDefinitionDto>> CreateAsTenantBAsync(CreateEntityDefinitionDto request)
    {
        _clients.UseTenantB(_userBId, _tenantBId);
        return _clients.TenantB.SafeCreateEntityDefinitionAsync(request);
    }

    private async Task AssertOwnerUnchangedAsync(EntityDefinitionDto created)
    {
        var owner = await GetAsTenantAAsync(created.Id);
        owner.IsSuccess.ShouldBeTrue();
        owner.Value.DisplayName.ShouldBe(created.DisplayName);
        owner.Value.ETag.ShouldBe(created.ETag);
        owner.Value.References.ShouldBeEmpty();
    }

    private async Task AssertTenantBHasNoReferenceAsync(Guid sourceId)
    {
        var source = await GetAsTenantBAsync(sourceId);
        source.IsSuccess.ShouldBeTrue();
        source.Value.References.ShouldBeEmpty();
    }

    private async Task RestartFactoryAsync()
    {
        _clients.Dispose();
        await _factory.DisposeAsync();
        _factory = new CustomWebApplicationFactory();
        await SeedTenantsAsync(_factory);
        _clients = new EntityDefinitionTenantIsolationClients(_factory, _tenantAId, _tenantBId);
    }
}
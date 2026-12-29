using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointAssertions;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;

namespace Dilcore.WebApi.IntegrationTests;

[TestFixture]
public class EntityDeletionRaceEndpointTests
{
    private static readonly TimeSpan GateTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan HeldBackFor = TimeSpan.FromMilliseconds(500);

    private PausingDeletionWebApplicationFactory _factory = null!;
    private string _tenantId = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _factory = new PausingDeletionWebApplicationFactory();
        _tenantId = $"race-tenant-{Guid.CreateVersion7():N}";
        _factory.FakeUser.UserId = $"race-user-{Guid.CreateVersion7():N}";
        _factory.FakeUser.TenantId = _tenantId;
        await BaseIntegrationTest.SeedUserAndTenantAsync(_factory, _factory.FakeUser);
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDownAsync() => await _factory.DisposeAsync();

    [Test]
    public async Task Create_ShouldWaitForTheDeletionOfItsBase_AndThenBeRefused()
    {
        // Arrange
        using var typed = _factory.CreateTypedClient<IBlueprintsClient>(_tenantId);
        var basis = await typed.Client.SafeCreateEntityDefinitionAsync(NewCreateDto(displayName: "Basis"));
        var deletion = typed.Client.SafeDeleteEntityDefinitionAsync(basis.Value.Id);
        await _factory.Gate.Reached.WaitAsync(GateTimeout);

        // Act
        var creation = typed.Client.SafeCreateEntityDefinitionAsync(
            NewCreateDto(displayName: "Derived", extendsEntityId: basis.Value.Id));
        var firstDone = await Task.WhenAny(creation, Task.Delay(HeldBackFor));
        _factory.Gate.Release();

        // Assert
        firstDone.ShouldNotBeSameAs(creation);
        (await deletion).IsSuccess.ShouldBeTrue();
        AssertFailed(await creation, 400);
    }
}
using Dilcore.Data.Actors.Abstractions;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Orleans.Extensions;
using FluentResults;
using Moq;
using Orleans.Runtime;
using Shouldly;

namespace Dilcore.Data.Actors.Tests;

[TestFixture]
[NonParallelizable]
public class EntityRecordsGrainTests
{
    private readonly Guid _tenantId = Guid.CreateVersion7();
    private DataActorsClusterFixture _fixture = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _fixture = new DataActorsClusterFixture();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _fixture.Dispose();

    [SetUp]
    public void SetUp()
    {
        DataActorsTestStore.Reset();
        SetCurrentTenant(_tenantId);
    }

    [TearDown]
    public void TearDown() => RequestContext.Clear();

    [TestCase(true)]
    [TestCase(false)]
    public async Task HasRecordsAsync_MatchingTenant_ReturnsRepositoryOutcomeInNewScope(bool expected)
    {
        // Arrange
        DataActorsTestStore.Repository
            .Setup(x => x.HasAnyAsync("customer", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(expected));

        // Act
        var hasRecords = await GetGrain(_tenantId).HasRecordsAsync("customer");

        // Assert
        hasRecords.ShouldBe(expected);
        DataActorsTestStore.Resolutions.ShouldBe(1);
    }

    [Test]
    public async Task HasRecordsAsync_TenantMismatch_ThrowsInvalidOperationException()
    {
        // Arrange
        var otherTenant = Guid.CreateVersion7();

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(InvokeWithWrongTenantAsync);

        Task InvokeWithWrongTenantAsync() => GetGrain(otherTenant).HasRecordsAsync("customer");
    }

    [Test]
    public async Task HasRecordsAsync_RepositoryFailure_ThrowsInvalidOperationException()
    {
        // Arrange
        DataActorsTestStore.Repository
            .Setup(x => x.HasAnyAsync("customer", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<bool>("Storage unavailable."));

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(InvokeFailingReadAsync);

        Task InvokeFailingReadAsync() => GetGrain(_tenantId).HasRecordsAsync("customer");
    }

    private IEntityRecordsGrain GetGrain(Guid tenantId) =>
        _fixture.Cluster.GrainFactory.GetGrain<IEntityRecordsGrain>(TenantGrainKey.Format(tenantId));

    private static void SetCurrentTenant(Guid tenantId) =>
        OrleansTenantContextAccessor.SetTenantContext(
            new TenantContext(tenantId, "test-tenant", "test-1234"));
}
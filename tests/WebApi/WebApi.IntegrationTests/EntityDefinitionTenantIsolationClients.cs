using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.IntegrationTests.Infrastructure;

namespace Dilcore.WebApi.IntegrationTests;

internal sealed class EntityDefinitionTenantIsolationClients : IDisposable
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly IDisposable _tenantAClientLifetime;
    private readonly IDisposable _tenantBClientLifetime;
    private bool _disposed;

    public EntityDefinitionTenantIsolationClients(
        CustomWebApplicationFactory factory,
        string tenantAId,
        string tenantBId)
    {
        _factory = factory;
        var tenantAClient = factory.CreateTypedClient<IBlueprintsClient>(tenantAId);
        var tenantBClient = factory.CreateTypedClient<IBlueprintsClient>(tenantBId);
        _tenantAClientLifetime = tenantAClient;
        _tenantBClientLifetime = tenantBClient;
        TenantA = tenantAClient.Client;
        TenantB = tenantBClient.Client;
    }

    public IBlueprintsClient TenantA { get; }

    public IBlueprintsClient TenantB { get; }

    public void UseTenantA(string userId, string tenantId)
    {
        UseCaller(userId, tenantId);
    }

    public void UseTenantB(string userId, string tenantId)
    {
        UseCaller(userId, tenantId);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _tenantAClientLifetime.Dispose();
        _tenantBClientLifetime.Dispose();
        _disposed = true;
    }

    private void UseCaller(string userId, string tenantId)
    {
        _factory.FakeUser.UserId = userId;
        _factory.FakeUser.TenantId = tenantId;
        _factory.FakeUser.IsAuthenticated = true;
    }
}
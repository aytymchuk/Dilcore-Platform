using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Dilcore.WebApp.Bff.Tests;

internal sealed class FakeClerkConfigurationManager(FakeClerk clerk) : IConfigurationManager<OpenIdConnectConfiguration>
{
    public Task<OpenIdConnectConfiguration> GetConfigurationAsync(CancellationToken cancel)
    {
        if (clerk.Unreachable)
        {
            throw new InvalidOperationException("The metadata could not be loaded.");
        }

        return Task.FromResult(clerk.Configuration());
    }

    public void RequestRefresh()
    {
    }
}
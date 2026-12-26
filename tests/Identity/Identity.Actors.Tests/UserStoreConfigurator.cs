using Orleans.TestingHost;

namespace Dilcore.Identity.Actors.Tests;

public class UserStoreConfigurator : ISiloConfigurator
{
    public void Configure(ISiloBuilder siloBuilder)
    {
        siloBuilder.AddMemoryGrainStorage("UserStore");
    }
}

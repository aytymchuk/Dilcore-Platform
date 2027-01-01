using Dilcore.Tests.Common.Fixtures;
using Orleans.TestingHost;

namespace Dilcore.Data.Actors.Tests;

public class DataActorsClusterFixture : CommonClusterFixture<DataActorsSiloConfigurator>
{
    public DataActorsClusterFixture()
        : base(AddClient)
    {
    }

    private static void AddClient(TestClusterBuilder builder) =>
        builder.AddClientBuilderConfigurator<DataActorsClientConfigurator>();
}
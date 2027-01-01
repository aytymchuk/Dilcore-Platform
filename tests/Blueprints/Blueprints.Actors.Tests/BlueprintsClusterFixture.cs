using Dilcore.Tests.Common.Fixtures;
using Orleans.TestingHost;

namespace Dilcore.Blueprints.Actors.Tests;

/// <summary>A cluster whose silo and client can carry records, as the API host does.</summary>
public class BlueprintsClusterFixture<TConfigurator> : CommonClusterFixture<TConfigurator>
    where TConfigurator : class, ISiloConfigurator, new()
{
    public BlueprintsClusterFixture()
        : base(AddRecords)
    {
    }

    private static void AddRecords(TestClusterBuilder builder)
    {
        builder.AddSiloBuilderConfigurator<RecordSerializationConfigurator>();
        builder.AddClientBuilderConfigurator<RecordSerializationConfigurator>();
    }
}
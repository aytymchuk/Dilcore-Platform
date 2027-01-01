using Dilcore.Data.Actors.Abstractions;
using Microsoft.Extensions.Configuration;
using Orleans.TestingHost;

namespace Dilcore.Blueprints.Actors.Tests;

public class RecordSerializationConfigurator : ISiloConfigurator, IClientBuilderConfigurator
{
    public void Configure(ISiloBuilder siloBuilder) => siloBuilder.Services.AddRecordSerialization();

    public void Configure(IConfiguration configuration, IClientBuilder clientBuilder) =>
        clientBuilder.Services.AddRecordSerialization();
}
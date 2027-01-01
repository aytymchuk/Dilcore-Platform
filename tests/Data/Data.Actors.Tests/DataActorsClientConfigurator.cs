using Dilcore.Data.Actors.Abstractions;
using Microsoft.Extensions.Configuration;
using Orleans.Hosting;
using Orleans.TestingHost;

namespace Dilcore.Data.Actors.Tests;

public class DataActorsClientConfigurator : IClientBuilderConfigurator
{
    public void Configure(IConfiguration configuration, IClientBuilder clientBuilder) =>
        clientBuilder.Services.AddRecordSerialization();
}
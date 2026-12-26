using Dilcore.MongoDb.Migrations;
using Dilcore.MongoDB.Abstractions.Keys;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Dilcore.Tenancy.Store;

internal sealed class TenantCollectionIndexInitializer : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public TenantCollectionIndexInitializer(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var collectionFactory = scope.ServiceProvider.GetRequiredService<IMongoDbCollectionFactory>();
        var collection = await collectionFactory.GetCollectionAsync<TenantDocument>(
            new MongoDocumentBindingKey(MongoDbExtensions.TenantsCollectionName),
            cancellationToken);

        var tenants = ResolveCollection(collection);
        await tenants.Indexes.DropIndexesIfExistAsync(MongoDbExtensions.LegacyIndexNames, cancellationToken);
        await tenants.Indexes.CreateManyAsync(MongoDbExtensions.CreateIndexes(), cancellationToken);
    }

    private static IMongoCollection<TenantDocument> ResolveCollection(Result<IMongoCollection<TenantDocument>> collection)
    {
        if (collection.IsSuccess)
        {
            return collection.Value;
        }

        var message = collection.Errors.Count > 0
            ? collection.Errors[0].Message
            : "Failed to resolve the tenants collection.";
        throw new InvalidOperationException(message);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}

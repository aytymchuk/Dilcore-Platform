using Dilcore.MongoDb.Migrations;
using Dilcore.MongoDB.Abstractions;
using Dilcore.MongoDB.Abstractions.Keys;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MongoDB.Driver;

namespace Dilcore.Identity.Store;

internal sealed class UserCollectionIndexInitializer : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public UserCollectionIndexInitializer(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var collectionFactory = scope.ServiceProvider.GetRequiredService<IMongoDbCollectionFactory>();
        var collection = await collectionFactory.GetCollectionAsync<UserDocument>(
            new MongoDocumentBindingKey(MongoDbExtensions.UsersCollectionName),
            cancellationToken);

        var users = ResolveCollection(collection);
        await users.Indexes.DropIndexesIfExistAsync(MongoDbExtensions.LegacyIndexNames, cancellationToken);
        await users.Indexes.CreateManyAsync(MongoDbExtensions.CreateIndexes(), cancellationToken);
    }

    private static IMongoCollection<UserDocument> ResolveCollection(FluentResults.Result<IMongoCollection<UserDocument>> collection)
    {
        if (collection.IsSuccess)
        {
            return collection.Value;
        }

        var message = collection.Errors.Count > 0
            ? collection.Errors[0].Message
            : "Failed to resolve the users collection.";
        throw new InvalidOperationException(message);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}

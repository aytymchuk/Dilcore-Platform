using System.Collections.Concurrent;
using Dilcore.Blueprints.Store.Entities;
using Dilcore.MongoDb.Migrations;
using Dilcore.MongoDB.Abstractions;
using Dilcore.MongoDB.Abstractions.Keys;
using FluentResults;
using Microsoft.Extensions.Logging;

namespace Dilcore.Blueprints.Store;

/// <summary>
/// Creates Blueprints indexes once per tenant storage identifier.
/// The collection factory must come from the current request scope so the tenant prefix resolves.
/// </summary>
public sealed class BlueprintsIndexInitializer
{
    private readonly ConcurrentDictionary<string, Lazy<Task>> _indexesByTenant = new(StringComparer.Ordinal);
    private readonly ILogger<BlueprintsIndexInitializer> _logger;

    public BlueprintsIndexInitializer(ILogger<BlueprintsIndexInitializer> logger)
    {
        _logger = logger;
    }

    public async Task<Result> EnsureAsync(
        string storageIdentifier,
        IMongoDbCollectionFactory collectionFactory,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(storageIdentifier))
        {
            return Result.Fail("Tenant storage identifier is not available.");
        }

        var creation = _indexesByTenant.GetOrAdd(storageIdentifier, CreateIndexLazy);

        Lazy<Task> CreateIndexLazy(string _) => new(CreateIndexes);

        Task CreateIndexes() => CreateIndexesAsync(collectionFactory);

        return await WaitForIndexesAsync(storageIdentifier, creation, cancellationToken);
    }

    private async Task<Result> WaitForIndexesAsync(
        string storageIdentifier,
        Lazy<Task> creation,
        CancellationToken cancellationToken)
    {
        try
        {
            await creation.Value.WaitAsync(cancellationToken);
            return Result.Ok();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return FailIndexCreation(storageIdentifier, creation, exception);
        }
    }

    private Result FailIndexCreation(string storageIdentifier, Lazy<Task> creation, Exception exception)
    {
        _logger.LogBlueprintsIndexCreationFailed(exception, storageIdentifier);
        _indexesByTenant.TryRemove(new KeyValuePair<string, Lazy<Task>>(storageIdentifier, creation));
        return Result.Fail("Failed to create Blueprints indexes.");
    }

    private static async Task CreateIndexesAsync(IMongoDbCollectionFactory collectionFactory)
    {
        var collection = await collectionFactory.GetCollectionAsync<EntityDefinitionDocument>(
            new MongoDocumentBindingKey(MongoDbExtensions.EntityDefinitionsCollectionName));

        if (collection.IsFailed)
        {
            var message = collection.Errors.Count > 0
                ? collection.Errors[0].Message
                : "Failed to resolve the entity definitions collection.";
            throw new InvalidOperationException(message);
        }

        await collection.Value.Indexes.DropIndexesIfExistAsync(
            MongoDbExtensions.LegacyIndexNames,
            CancellationToken.None);
        await collection.Value.Indexes.CreateManyAsync(MongoDbExtensions.CreateIndexes());
    }
}

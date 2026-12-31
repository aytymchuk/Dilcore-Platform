using System.Text.Json.Nodes;
using Dilcore.WebApi.Client.Clients;
using FluentResults;

namespace Dilcore.WebApi.Client.Extensions;

/// <summary>
/// Extension methods for <see cref="IDataClient"/> that provide Result-based error handling.
/// </summary>
public static class DataClientExtensions
{
    /// <summary>
    /// Safely creates a record of the specified entity, returning a Result instead of throwing exceptions.
    /// </summary>
    /// <param name="client">The data client.</param>
    /// <param name="entitySchemaName">Schema name of the target entity.</param>
    /// <param name="record">JSON object containing the record fields.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result containing the created record JSON object or error information with ProblemDetails.</returns>
    public static Task<Result<JsonObject>> SafeCreateRecordAsync(
        this IDataClient client,
        string entitySchemaName,
        JsonObject record,
        CancellationToken cancellationToken = default)
    {
        return SafeApiInvoker.InvokeAsync(CreateAsync);

        Task<JsonObject> CreateAsync() =>
            client.CreateRecordAsync(entitySchemaName, record, cancellationToken);
    }
}
using Newtonsoft.Json.Linq;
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
    public static Task<Result<JObject>> SafeCreateRecordAsync(
        this IDataClient client,
        string entitySchemaName,
        JObject record,
        CancellationToken cancellationToken = default)
    {
        return SafeApiInvoker.InvokeAsync(CreateAsync);

        Task<JObject> CreateAsync() =>
            client.CreateRecordAsync(entitySchemaName, record, cancellationToken);
    }

    /// <summary>
    /// Safely gets a record of the specified entity, returning a Result instead of throwing exceptions.
    /// </summary>
    /// <param name="client">The data client.</param>
    /// <param name="entitySchemaName">Schema name of the target entity.</param>
    /// <param name="id">Id of the record.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result containing the record JSON object or error information with ProblemDetails.</returns>
    public static Task<Result<JObject>> SafeGetRecordAsync(
        this IDataClient client,
        string entitySchemaName,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return SafeApiInvoker.InvokeAsync(GetAsync);

        Task<JObject> GetAsync() =>
            client.GetRecordAsync(entitySchemaName, id, cancellationToken);
    }

    /// <summary>
    /// Safely changes the fields sent of a record, returning a Result instead of throwing exceptions.
    /// </summary>
    /// <param name="client">The data client.</param>
    /// <param name="entitySchemaName">Schema name of the target entity.</param>
    /// <param name="id">Id of the record.</param>
    /// <param name="changes">JSON object with the record's <c>eTag</c> and the fields to change.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result containing the updated record JSON object or error information with ProblemDetails.</returns>
    public static Task<Result<JObject>> SafeUpdateRecordAsync(
        this IDataClient client,
        string entitySchemaName,
        Guid id,
        JObject changes,
        CancellationToken cancellationToken = default)
    {
        return SafeApiInvoker.InvokeAsync(UpdateAsync);

        Task<JObject> UpdateAsync() =>
            client.UpdateRecordAsync(entitySchemaName, id, changes, cancellationToken);
    }

    /// <summary>
    /// Safely deletes a record for good, returning a Result instead of throwing exceptions.
    /// </summary>
    /// <param name="client">The data client.</param>
    /// <param name="entitySchemaName">Schema name of the target entity.</param>
    /// <param name="id">Id of the record.</param>
    /// <param name="eTag">The record's <c>eTag</c>, as a response has it.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result indicating success or error information with ProblemDetails.</returns>
    public static Task<Result> SafeDeleteRecordAsync(
        this IDataClient client,
        string entitySchemaName,
        Guid id,
        string eTag,
        CancellationToken cancellationToken = default)
    {
        return SafeApiInvoker.InvokeAsync(DeleteAsync);

        Task DeleteAsync() =>
            client.DeleteRecordAsync(entitySchemaName, id, eTag, cancellationToken);
    }
}
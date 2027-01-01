using Newtonsoft.Json.Linq;

namespace Dilcore.WebApi.Client.Clients;

/// <summary>
/// Refit client interface for Data module endpoints.
/// </summary>
public interface IDataClient
{
    /// <summary>
    /// Creates a record of the specified entity.
    /// </summary>
    /// <param name="entitySchemaName">Schema name of the target entity.</param>
    /// <param name="record">JSON object containing the record fields.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created flat record JSON object.</returns>
    [Post("/data/{entitySchemaName}")]
    Task<JObject> CreateRecordAsync(
        string entitySchemaName,
        [Body] JObject record,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a record of the specified entity by its id.
    /// </summary>
    /// <param name="entitySchemaName">Schema name of the target entity.</param>
    /// <param name="id">Id of the record.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The flat record JSON object.</returns>
    [Get("/data/{entitySchemaName}/{id}")]
    Task<JObject> GetRecordAsync(
        string entitySchemaName,
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes the fields sent of a record and keeps the rest.
    /// </summary>
    /// <param name="entitySchemaName">Schema name of the target entity.</param>
    /// <param name="id">Id of the record.</param>
    /// <param name="changes">JSON object with the record's <c>eTag</c> and the fields to change.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated flat record JSON object.</returns>
    [Patch("/data/{entitySchemaName}/{id}")]
    Task<JObject> UpdateRecordAsync(
        string entitySchemaName,
        Guid id,
        [Body] JObject changes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a record for good.
    /// </summary>
    /// <param name="entitySchemaName">Schema name of the target entity.</param>
    /// <param name="id">Id of the record.</param>
    /// <param name="eTag">The record's <c>eTag</c>, as a response has it.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [Delete("/data/{entitySchemaName}/{id}")]
    Task DeleteRecordAsync(
        string entitySchemaName,
        Guid id,
        [Query] string eTag,
        CancellationToken cancellationToken = default);
}
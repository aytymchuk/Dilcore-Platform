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
}
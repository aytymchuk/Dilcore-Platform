using System.Text.Json.Nodes;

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
    Task<JsonObject> CreateRecordAsync(
        string entitySchemaName,
        [Body] JsonObject record,
        CancellationToken cancellationToken = default);
}
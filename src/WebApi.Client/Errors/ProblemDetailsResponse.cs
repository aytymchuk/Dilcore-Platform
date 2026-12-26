using System.Text.Json.Serialization;

namespace Dilcore.WebApi.Client.Errors;

internal class ProblemDetailsResponse
{
    public string? Type { get; set; }
    public string? Title { get; set; }
    public int? Status { get; set; }
    public string? Detail { get; set; }
    public string? Instance { get; set; }
    public string? TraceId { get; set; }
    public string? ErrorCode { get; set; }
    public DateTime? Timestamp { get; set; }
    [JsonExtensionData]
    public Dictionary<string, object>? Extensions { get; set; }
}

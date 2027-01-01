using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Shared;

/// <summary>A request that writes values to a record.</summary>
public interface IRecordWriteRequest : IEntityRecordRequest
{
    /// <summary>The body as sent.</summary>
    JObject Sent { get; }
}
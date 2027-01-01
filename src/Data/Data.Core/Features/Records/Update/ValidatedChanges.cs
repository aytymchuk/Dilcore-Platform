using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Update;

public record ValidatedChanges(long ETag, JObject Data);
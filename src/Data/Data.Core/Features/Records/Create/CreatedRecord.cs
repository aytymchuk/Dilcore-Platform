using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Create;

public record CreatedRecord(string EntitySchemaName, Guid Id, JObject Body);
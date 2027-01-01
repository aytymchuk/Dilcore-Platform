using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Create.Validation;

public record ValidatedRecord(Guid Id, JObject Data);
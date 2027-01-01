using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.MediatR.Abstractions;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Get;

public record GetRecordQuery(string EntitySchemaName, Guid Id) : IQuery<JObject>, IEntityRecordRequest;
using Dilcore.MediatR.Abstractions;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Commands.Create;

public record CreateRecordCommand(string EntitySchemaName, JObject Record) : ICommand<CreatedRecord>;
using Dilcore.MediatR.Abstractions;

namespace Dilcore.Data.Core.Features.Records.Commands.Create;

public record CreateRecordCommand(string EntitySchemaName, string RawJson) : ICommand<CreatedRecord>;
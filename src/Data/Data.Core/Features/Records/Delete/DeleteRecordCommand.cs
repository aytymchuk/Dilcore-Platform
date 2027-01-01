using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.MediatR.Abstractions;

namespace Dilcore.Data.Core.Features.Records.Delete;

/// <summary>The <c>eTag</c> is as sent, and null when it was not. Answers the id of the deleted record.</summary>
public record DeleteRecordCommand(string EntitySchemaName, Guid Id, string? ETag) : ICommand<Guid>, IEntityRecordRequest;
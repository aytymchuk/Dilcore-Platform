using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.MediatR.Abstractions;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Update;

/// <summary>The body as sent: the <c>eTag</c> and the values to change.</summary>
public record UpdateRecordCommand(string EntitySchemaName, Guid Id, JObject Body) : ICommand<JObject>, IRecordWriteRequest
{
    public JObject Sent => Body;

    public Guid? ChangedId => Id;
}
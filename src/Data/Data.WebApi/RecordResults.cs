using Dilcore.Data.Core.Features.Records.Commands.Create;
using Microsoft.AspNetCore.Http;

namespace Dilcore.Data.WebApi;

internal static class RecordResults
{
    public const string JsonContentType = "application/json";

    public static IResult Created(CreatedRecord record) =>
        new CreatedRecordResult(record);
}
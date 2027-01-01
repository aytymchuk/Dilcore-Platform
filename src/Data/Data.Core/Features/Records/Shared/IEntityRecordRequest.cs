namespace Dilcore.Data.Core.Features.Records.Shared;

/// <summary>A request about the records of one entity.</summary>
public interface IEntityRecordRequest
{
    string EntitySchemaName { get; }
}
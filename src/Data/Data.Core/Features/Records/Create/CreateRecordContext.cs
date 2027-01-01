using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Data.Core.Features.Records.Create.Validation;

namespace Dilcore.Data.Core.Features.Records.Create;

public class CreateRecordContext
{
    public EntityDefinitionGrainDto? Schema { get; set; }

    public ValidatedRecord? ValidatedRecord { get; set; }
}
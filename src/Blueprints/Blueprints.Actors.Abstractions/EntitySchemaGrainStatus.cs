namespace Dilcore.Blueprints.Actors.Abstractions;

[GenerateSerializer]
[Alias("Dilcore.Blueprints.Actors.Abstractions.EntitySchemaGrainStatus")]
public enum EntitySchemaGrainStatus
{
    Found = 0,
    NotFound = 1,

    /// <summary>The definition could not be read: a storage failure, or a base that is missing or loops.</summary>
    Failed = 2
}
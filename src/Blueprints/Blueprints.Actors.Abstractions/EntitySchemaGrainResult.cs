namespace Dilcore.Blueprints.Actors.Abstractions;

[GenerateSerializer]
[Immutable]
[Alias("Dilcore.Blueprints.Actors.Abstractions.EntitySchemaGrainResult")]
public sealed record EntitySchemaGrainResult
{
    [Id(0)]
    public EntitySchemaGrainStatus Status { get; init; }

    [Id(1)]
    public EntitySchemaGrainDto? Entity { get; init; }

    [Id(2)]
    public string? ErrorMessage { get; init; }

    public bool IsFound => Status == EntitySchemaGrainStatus.Found;

    public static EntitySchemaGrainResult Found(EntitySchemaGrainDto entity) =>
        new() { Status = EntitySchemaGrainStatus.Found, Entity = entity };

    public static EntitySchemaGrainResult NotFound(string error) =>
        new() { Status = EntitySchemaGrainStatus.NotFound, ErrorMessage = error };

    public static EntitySchemaGrainResult Failed(string error) =>
        new() { Status = EntitySchemaGrainStatus.Failed, ErrorMessage = error };
}
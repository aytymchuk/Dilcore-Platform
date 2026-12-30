namespace Dilcore.Blueprints.Contracts.EntityDefinitions;

public class EntityTagsDto
{
    // Every tag of the workspace's entities, once, ignoring case.
    public List<string> Tags { get; set; } = [];
}
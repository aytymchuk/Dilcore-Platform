namespace Dilcore.Blueprints.Actors;

/// <summary>Keeps relationship names unique within this entity.</summary>
public partial class EntityDefinitionGrain
{
    // Only a name that changes is checked, so that sides saved with one name can still be edited.
    // Answers the first side whose new name is taken.
    private EntityReferenceGrainDto? FindRenameClash(
        params (EntityReferenceGrainDto Before, EntityReferenceGrainDto After)[] changes) =>
        ReferenceRenameValidator.FindRenameClash(_state.State.References, changes);

    private EntityDefinitionGrainResult NameTaken(string name) =>
        ReferenceSidePlanner.NameTakenResult(_state.State.DisplayName, name);
}
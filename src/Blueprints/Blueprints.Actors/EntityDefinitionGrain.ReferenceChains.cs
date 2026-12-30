using Dilcore.Blueprints.Domain;

namespace Dilcore.Blueprints.Actors;

/// <summary>Keeps relationship names apart from those of the bases and derived entities.</summary>
public partial class EntityDefinitionGrain
{
    // The other sides that the running create has saved on related entities.
    private readonly List<(Guid OwnerId, string OwnerDisplayName, EntityReferenceGrainDto Side)> _createdSides = [];

    /// <summary>The related entity's chain, with what this create has already named along it.</summary>
    private ReferenceChain ChainOfCreatedReverse(EntityReferenceGrainParameter reference, Guid grainId)
    {
        var chain = reference.RelatedChain;
        if (reference.Chain.BaseIds.Contains(reference.RelatedEntityDefinitionId))
        {
            chain = chain with { DerivedIds = [.. chain.DerivedIds, grainId] };
        }

        var own = _state.State.References.Select(OwnSide);
        return own.Concat(_createdSides).Aggregate(chain, Include);

        (Guid, string, EntityReferenceGrainDto) OwnSide(EntityReferenceGrainDto side) =>
            (grainId, _state.State.DisplayName, side);

        static ReferenceChain Include(
            ReferenceChain chain, (Guid OwnerId, string OwnerDisplayName, EntityReferenceGrainDto Side) created) =>
            chain.Including(created.OwnerId, created.OwnerDisplayName, created.Side);
    }

    /// <summary>Keeps the saved side for the names of the next ones, and answers what compensation needs.</summary>
    private (int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName) RememberCreatedSide(
        (int ForwardReferenceIndex, Guid TargetGrainId, string SchemaName) added, EntityDefinitionGrainDto? owner)
    {
        if (owner?.References.FirstOrDefault(IsSaved) is { } side)
        {
            _createdSides.Add((added.TargetGrainId, owner.DisplayName, side));
        }

        return added;

        bool IsSaved(EntityReferenceGrainDto candidate) => candidate.SchemaName == added.SchemaName;
    }

    private AddEntityReferenceGrainCommand ToReverse(
        AddEntityReferenceGrainCommand reverse, RequestedSide requested, ReferenceChain chain)
    {
        var requestedReverse = reverse.With(requested, _state.State.DisplayName);
        return requestedReverse with { Chain = chain };
    }

    // A schema name the platform chose is numbered instead. A refused name is said before this.
    private EntityDefinitionGrainResult? FindSchemaNameHolder(AddEntityReferenceGrainCommand command)
    {
        var isChosen = command.IsSchemaNameSuggested || string.IsNullOrWhiteSpace(command.SchemaName);
        if (isChosen)
        {
            return null;
        }

        var schemaName = SchemaNameGenerator.SafeResolve(command.SchemaName, command.RelatedEntitySchemaName).Value;
        var holder = command.Chain.FindBySchemaName(schemaName);
        return holder is null ? null : ReferenceChainRefusals.SchemaName(holder, DescribeSubject(command));
    }

    // Only a changed name is checked, so that names that already clash can still be saved.
    private static EntityDefinitionGrainResult? FindChangedNameHolder(
        ReferenceChain chain, EntityReferenceGrainDto before, string? after, string subject)
    {
        var isKept = RelationshipNameExtensions.IsSameName(before.Name, after);
        if (isKept)
        {
            return null;
        }

        var holder = chain.FindByName(after);
        return holder is null ? null : ReferenceChainRefusals.Name(holder, subject);
    }

    // Both sides are on this entity: its own names first, then those along the chain.
    private EntityDefinitionGrainResult? FindSelfRenameRefusal(
        UpdateEntityReferenceGrainCommand command,
        EntityReferenceGrainDto side,
        EntityReferenceGrainDto counterpart)
    {
        var (forward, reverse) = WithTexts(command, side, counterpart);
        if (FindRenameClash((side, forward), (counterpart, reverse)) is { } clash)
        {
            return RefuseSelfRename(clash, counterpart);
        }

        const string subject = ReferenceChainRefusals.ThisEntity;
        return FindChangedNameHolder(command.Chain, side, command.Name, subject)
            ?? FindChangedNameHolder(command.Chain, counterpart, command.ReverseName, subject)?.AsRelated();
    }

    private EntityDefinitionGrainResult? FindRenameRefusal(
        UpdateEntityReferenceGrainCommand command,
        EntityReferenceGrainDto side,
        EntityReferenceGrainDto counterpart,
        string relatedDisplayName)
    {
        if (FindRenameClash((side, side with { Name = command.Name })) is { } clash)
        {
            return NameTaken(clash.Name!);
        }

        return FindRenameHolder(command, side, counterpart, relatedDisplayName);
    }

    private EntityDefinitionGrainResult? FindRenameHolder(
        UpdateEntityReferenceGrainCommand command,
        EntityReferenceGrainDto side,
        EntityReferenceGrainDto counterpart,
        string relatedDisplayName)
    {
        var (grainId, relatedId) = (this.GetPrimaryKey(), side.RelatedEntityDefinitionId);
        var chain = command.Chain
            .Without(relatedId, counterpart.SchemaName)
            .Including(relatedId, relatedDisplayName, counterpart with { Name = command.ReverseName });
        var relatedChain = command.RelatedChain
            .Without(grainId, side.SchemaName)
            .Including(grainId, _state.State.DisplayName, side with { Name = command.Name });

        var relatedSubject = $"\"{relatedDisplayName}\"";
        return FindChangedNameHolder(chain, side, command.Name, ReferenceChainRefusals.ThisEntity)
            ?? FindChangedNameHolder(relatedChain, counterpart, command.ReverseName, relatedSubject)?.AsRelated();
    }
}
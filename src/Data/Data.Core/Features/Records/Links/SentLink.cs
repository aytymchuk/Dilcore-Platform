using Dilcore.Blueprints.Actors.Abstractions;

namespace Dilcore.Data.Core.Features.Records.Links;

/// <summary>A relationship field of a request. No ids means that it is cleared.</summary>
public record SentLink(RelationshipFieldGrainDto Field, IReadOnlyList<SentId> Ids);
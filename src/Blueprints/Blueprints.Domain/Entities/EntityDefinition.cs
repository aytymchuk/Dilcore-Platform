using Dilcore.Blueprints.Domain.Entities.Fields;
using Dilcore.Domain.Abstractions;

namespace Dilcore.Blueprints.Domain.Entities;

public record EntityDefinition : BaseDomain
{
    private readonly List<FieldDefinition> _fields = [];
    private readonly List<EntityReference> _references = [];

    public string SchemaName { get; init; } = string.Empty;
    public required string DisplayName
    {
        get;
        init
        {
            field = value;
            if (string.IsNullOrWhiteSpace(SchemaName))
            {
                // A name that gives no schema name keeps the schema name empty: the caller has to give one.
                SchemaName = SchemaNameGenerator.SafeResolve(null, value).ValueOrDefault ?? string.Empty;
            }
        }
    }
    public string? Description { get; init; }
    public bool IsAbstract { get; init; }
    public Guid? ExtendsEntityId { get; init; }

    public IReadOnlyList<FieldDefinition> Fields => _fields.AsReadOnly();
    public IReadOnlyList<EntityReference> References => _references.AsReadOnly();
    public EntityMetadata Metadata { get; init; } = new();

    /// <summary>Read from other definitions when a definition is returned. Never stored.</summary>
    public EntityInheritance Inheritance { get; init; } = EntityInheritance.None;

    /// <summary>Paths of removed fields, such as <c>address.city</c>. They are never used again.</summary>
    public IReadOnlyList<string> RetiredFieldPaths { get; init; } = [];

    /// <summary>Schema names of removed relationship sides. They are never used again.</summary>
    public IReadOnlyList<string> RetiredReferenceSchemaNames { get; init; } = [];

    public EntityDefinition(IEnumerable<FieldDefinition>? fields = null, IEnumerable<EntityReference>? references = null)
    {
        _fields = fields?.ToList() ?? [];
        _references = references?.ToList() ?? [];
    }

    private List<EntityReference> ReferenceList
    {
        get => _references;
        init => _references = value;
    }

    /// <summary>A copy of this definition with other references.</summary>
    public EntityDefinition WithReferences(IEnumerable<EntityReference> references) =>
        this with { ReferenceList = references.ToList() };

    public void AddField(FieldDefinition field)
    {
        _fields.Add(field);
    }

    public void RemoveField(string schemaName)
    {
        _fields.RemoveAll(f => f.SchemaName == schemaName);
    }

    /// <summary>Whether this side stores the link of one of its own references. Exactly one side of a relationship does.</summary>
    public bool IsLinkOwner(EntityReference reference) => reference.OwnsLink ?? DeriveLinkOwnership(reference);

    /// <summary>The id of one of its own relationship sides. An old side gets the same derived one on every read.</summary>
    public Guid IdOf(EntityReference reference) =>
        reference.RelationshipId ?? RelationshipIds.Derive(Id, reference.SchemaName);

    /// <summary>A copy whose relationship sides all carry their id.</summary>
    public EntityDefinition WithRelationshipIds()
    {
        return WithReferences(References.Select(Identify));

        EntityReference Identify(EntityReference side) => side with { RelationshipId = IdOf(side) };
    }

    public void AddReference(EntityReference reference)
    {
        _references.Add(reference);
    }

    public void RemoveReference(string schemaName)
    {
        _references.RemoveAll(r => r.SchemaName == schemaName);
    }

    private bool DeriveLinkOwnership(EntityReference reference)
    {
        var isOneToOne = reference.ReferenceType == EntityReferenceType.OneToOne;
        var isSelfOneToOne = isOneToOne && reference.RelatedEntityDefinitionId == Id;
        if (isSelfOneToOne)
        {
            return IsFirstOfSelfPair(reference);
        }

        return reference.ReferenceType.OwnsLink(isDeclaringSide: reference.ReverseSchemaName is { });
    }

    private bool IsFirstOfSelfPair(EntityReference reference)
    {
        return ReferenceEquals(_references.FirstOrDefault(BelongsToPair), reference);

        bool BelongsToPair(EntityReference candidate) =>
            ReferenceEquals(candidate, reference) || IsCounterpart(candidate, reference);
    }

    private bool IsCounterpart(EntityReference candidate, EntityReference reference) =>
        candidate.RelatedEntityDefinitionId == Id
        && candidate.SchemaName == reference.ReverseSchemaName
        && candidate.ReverseSchemaName == reference.SchemaName;
}
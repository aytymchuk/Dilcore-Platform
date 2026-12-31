namespace Dilcore.Blueprints.Actors;

/// <summary>In-memory snapshot of an entity's relationship naming state used during pure planning.</summary>
internal sealed class ReferencePlanContext
{
    public ReferencePlanContext(
        Guid id,
        string schemaName,
        string displayName,
        List<EntityReferenceGrainDto> references,
        IReadOnlyList<string> retiredReferenceSchemaNames)
    {
        Id = id;
        SchemaName = schemaName;
        DisplayName = displayName;
        References = references;
        RetiredReferenceSchemaNames = retiredReferenceSchemaNames;
    }

    public Guid Id { get; }

    public string SchemaName { get; }

    public string DisplayName { get; }

    public List<EntityReferenceGrainDto> References { get; }

    public IReadOnlyList<string> RetiredReferenceSchemaNames { get; }

    public bool IsRetired(string referenceSchemaName) =>
        RetiredReferenceSchemaNames.Contains(referenceSchemaName, StringComparer.OrdinalIgnoreCase);

    public bool IsTaken(string referenceSchemaName) =>
        References.ContainsSchemaName(referenceSchemaName) || IsRetired(referenceSchemaName);

    public static ReferencePlanContext FromDto(EntityDefinitionGrainDto dto) =>
        new(
            dto.Id,
            dto.SchemaName,
            dto.DisplayName,
            dto.References.ToList(),
            dto.RetiredReferenceSchemaNames);

    public static ReferencePlanContext FromState(EntityDefinitionState state, Guid id) =>
        new(
            id,
            state.SchemaName,
            state.DisplayName,
            state.References,
            state.RetiredReferenceSchemaNames);
}
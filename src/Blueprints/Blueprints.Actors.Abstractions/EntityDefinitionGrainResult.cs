namespace Dilcore.Blueprints.Actors.Abstractions;

[GenerateSerializer]
[Immutable]
public sealed record EntityDefinitionGrainResult
{
    public const string NotFoundCode = "NOT_FOUND";
    public const string AlreadyExistsCode = "ALREADY_EXISTS";
    public const string ETagMismatchCode = "ETAG_MISMATCH";
    public const string ValidationErrorCode = "VALIDATION_ERROR";
    public const string NameTakenCode = "NAME_TAKEN";
    public const string RelatedNameTakenCode = "RELATED_NAME_TAKEN";
    public const string RetiredSchemaNameCode = "RETIRED_SCHEMA_NAME";
    public const string RelatedRetiredSchemaNameCode = "RELATED_RETIRED_SCHEMA_NAME";
    public const string SchemaNameTakenCode = "SCHEMA_NAME_TAKEN";
    public const string RelatedSchemaNameTakenCode = "RELATED_SCHEMA_NAME_TAKEN";

    [Id(0)]
    public bool IsSuccess { get; init; }

    [Id(1)]
    public EntityDefinitionGrainDto? Entity { get; init; }

    [Id(2)]
    public string? ErrorMessage { get; init; }

    [Id(3)]
    public string? ErrorCode { get; init; }

    [Id(4)]
    public IReadOnlyList<string>? AddedFields { get; init; }

    [Id(5)]
    public IReadOnlyList<string>? RemovedFields { get; init; }

    [Id(6)]
    public EntityReferenceGrainDto? RemovedReference { get; init; }

    /// <summary>Where the rejected field is in the tree that was sent, as <see cref="FieldLocation"/> writes it.</summary>
    [Id(7)]
    public string? ErrorPath { get; init; }

    /// <summary>The message says which entity it is about, so nothing has to be put in front of it.</summary>
    [Id(8)]
    public bool NamesHolder { get; init; }

    /// <summary>The refusal is about the other side of the relationship, not this one.</summary>
    public bool IsAboutRelatedSide =>
        ErrorCode is RelatedNameTakenCode or RelatedRetiredSchemaNameCode or RelatedSchemaNameTakenCode;

    /// <summary>The place of one reference of a create command, as <see cref="ErrorPath"/> names it.</summary>
    public static string ReferencePath(int index) => $"references[{index}]";

    public static EntityDefinitionGrainResult Success(EntityDefinitionGrainDto entity) =>
        new() { IsSuccess = true, Entity = entity };

    public static EntityDefinitionGrainResult Success(
        EntityDefinitionGrainDto entity,
        IReadOnlyList<string> addedFields,
        IReadOnlyList<string> removedFields) =>
        new() { IsSuccess = true, Entity = entity, AddedFields = addedFields, RemovedFields = removedFields };

    public static EntityDefinitionGrainResult Success(
        EntityDefinitionGrainDto entity,
        EntityReferenceGrainDto removedReference) =>
        new() { IsSuccess = true, Entity = entity, RemovedReference = removedReference };

    public static EntityDefinitionGrainResult NotFound(string error) =>
        new() { IsSuccess = false, ErrorMessage = error, ErrorCode = NotFoundCode };

    public static EntityDefinitionGrainResult AlreadyExists(string error) =>
        new() { IsSuccess = false, ErrorMessage = error, ErrorCode = AlreadyExistsCode };

    public static EntityDefinitionGrainResult ETagMismatch(string error) =>
        new() { IsSuccess = false, ErrorMessage = error, ErrorCode = ETagMismatchCode };

    public static EntityDefinitionGrainResult NameTaken(string error) =>
        new() { IsSuccess = false, ErrorMessage = error, ErrorCode = NameTakenCode };

    public static EntityDefinitionGrainResult SchemaNameTaken(string error) =>
        new() { IsSuccess = false, ErrorMessage = error, ErrorCode = SchemaNameTakenCode };

    public static EntityDefinitionGrainResult RetiredSchemaName(string error) =>
        new() { IsSuccess = false, ErrorMessage = error, ErrorCode = RetiredSchemaNameCode };

    public static EntityDefinitionGrainResult Validation(string error, string? path = null) =>
        new() { IsSuccess = false, ErrorMessage = error, ErrorCode = ValidationErrorCode, ErrorPath = path };

    /// <summary>A refusal that is about one reference of a create command.</summary>
    public EntityDefinitionGrainResult AtReference(int index) => this with { ErrorPath = ReferencePath(index) };

    /// <summary>A refusal that depends on the side, said of the other one. Any other result stays as it is.</summary>
    public EntityDefinitionGrainResult AsRelated() => ErrorCode switch
    {
        NameTakenCode => this with { ErrorCode = RelatedNameTakenCode },
        RetiredSchemaNameCode => this with { ErrorCode = RelatedRetiredSchemaNameCode },
        SchemaNameTakenCode => this with { ErrorCode = RelatedSchemaNameTakenCode },
        _ => this
    };
}
namespace Dilcore.Blueprints.Actors;

internal static class RequestedSideExtensions
{
    public static RequestedSide ReverseSide(this AddEntityReferenceGrainCommand command) =>
        new(command.RequestedReverseSchemaName, command.ReverseName, command.ReverseDescription);

    public static RequestedSide ReverseSide(this EntityReferenceGrainParameter parameter) =>
        new(parameter.RequestedReverseSchemaName, parameter.ReverseName, parameter.ReverseDescription);

    /// <summary>Applies the caller's values. A side without a name is suggested the related entity's name.</summary>
    public static AddEntityReferenceGrainCommand With(
        this AddEntityReferenceGrainCommand reverse,
        RequestedSide requested,
        string sourceDisplayName) =>
        reverse with
        {
            SchemaName = requested.SchemaName ?? reverse.SchemaName,
            IsSchemaNameSuggested = requested.SchemaName is null,
            Name = requested.Name,
            RelatedEntityDisplayName = sourceDisplayName,
            Description = requested.Description
        };
}
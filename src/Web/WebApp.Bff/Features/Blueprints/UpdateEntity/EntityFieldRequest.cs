namespace Dilcore.WebApp.Bff.Features.Blueprints.UpdateEntity;

/// <summary>A field as the app sends it. A new field has no schema name.</summary>
internal sealed record EntityFieldRequest(
    string? SchemaName,
    string? Name,
    string? Type,
    string? Description,
    List<EntityFieldRequest?>? Fields)
{
    /// <summary>Whether a list at any depth has <c>null</c> in the place of a field.</summary>
    public static bool HasGap(List<EntityFieldRequest?>? fields) =>
        fields is { } list && list.Any(IsOrHoldsGap);

    private static bool IsOrHoldsGap(EntityFieldRequest? field) => field is null || HasGap(field.Fields);
}
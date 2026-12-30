using System.Globalization;

namespace Dilcore.Blueprints.Actors.Abstractions;

/// <summary>Writes the place of a field in a tree by positions, such as <c>fields[2].fields[0]</c>.</summary>
public static class FieldLocation
{
    private const string FieldsName = "fields";

    /// <summary>The list of fields of the field at <paramref name="parent"/>, or the top one when it is empty.</summary>
    public static string ListOf(string parent) =>
        parent.Length == 0 ? FieldsName : $"{parent}.{FieldsName}";

    public static string At(string parent, int index) =>
        string.Create(CultureInfo.InvariantCulture, $"{ListOf(parent)}[{index}]");
}
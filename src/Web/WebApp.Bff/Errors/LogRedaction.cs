using System.Text.RegularExpressions;

namespace Dilcore.WebApp.Bff.Errors;

/// <summary>Takes email addresses and tokens out of a text before it is logged.</summary>
internal static partial class LogRedaction
{
    private const string Removed = "[removed]";

    public static string Redact(string text) => Sensitive().Replace(text, Removed);

    [GeneratedRegex(@"Bearer\s+[\w.~+/=-]+|eyJ[\w-]+\.[\w-]+\.[\w-]+|[^\s'""<>()]+@[^\s'""<>()]+")]
    private static partial Regex Sensitive();
}
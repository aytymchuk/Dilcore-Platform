using System.Text;
using System.Text.RegularExpressions;
using Dilcore.Results.Abstractions;
using FluentResults;

namespace Dilcore.Blueprints.Domain;

/// <summary>
/// Generates camelCase schema names from display names, suitable for use
/// as SQL column names, MongoDB field names, and other storage identifiers.
/// Shared by <see cref="Entities.EntityDefinition"/> and <see cref="Entities.Fields.FieldDefinition"/>.
/// </summary>
public static partial class SchemaNameGenerator
{
    private static readonly Regex FormatRegex = EntityDefinitionLimits.SchemaNameFormatRegex();

    public static string Generate(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("Display name cannot be null or empty.", nameof(displayName));
        }

        RejectOtherLetters(displayName);

        var words = SplitIntoWords(displayName);

        if (words.Length == 0)
        {
            throw new ArgumentException(
                $"'{displayName}' has no alphanumeric character that a schema name can use. Enter a schema name.");
        }

        return BuildCamelCaseName(words);
    }

    /// <summary>
    /// Resolves a canonical schema name from the given <paramref name="name"/>,
    /// falling back to <paramref name="fallbackName"/> when <paramref name="name"/> is null or whitespace.
    /// Already-valid names are returned as-is; otherwise the input is normalized via <see cref="Generate"/>.
    /// </summary>
    public static string Resolve(string? name, string fallbackName)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Generate(fallbackName);
        }

        if (IsValid(name))
        {
            return name;
        }

        return Generate(name);
    }

    /// <summary>
    /// Resolves a canonical schema name from the given <paramref name="name"/>,
    /// falling back to <paramref name="fallbackName"/> when <paramref name="name"/> is null or whitespace.
    /// Returns a validation error if the input cannot be normalized (e.g., no alphanumeric characters).
    /// Use when the input may not have passed prior validation (e.g., direct command dispatch).
    /// </summary>
    public static Result<string> SafeResolve(string? name, string fallbackName)
    {
        try
        {
            return Result.Ok(Resolve(name, fallbackName));
        }
        catch (ArgumentException ex)
        {
            return Result.Fail<string>(new ValidationError(ex.Message));
        }
    }

    public static bool IsValid(string schemaName) =>
        !string.IsNullOrWhiteSpace(schemaName) &&
        schemaName.Length <= EntityDefinitionLimits.SchemaNameMaxLength &&
        FormatRegex.IsMatch(schemaName) &&
        !IsReserved(schemaName);

    public static bool IsReserved(string schemaName) =>
        EntityDefinitionLimits.ReservedSchemaNames.Contains(schemaName);

    private static string[] SplitIntoWords(string name) =>
        EntityDefinitionLimits.NonAlphanumericRegex()
            .Replace(name, " ")
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

    // Skipping such a letter would cut the word apart, so the caller has to choose the schema name.
    private static void RejectOtherLetters(string name)
    {
        var composed = name.Normalize(NormalizationForm.FormC);
        if (EntityDefinitionLimits.NonEnglishLetterOrDigitRegex().IsMatch(composed))
        {
            throw new ArgumentException(
                $"'{name}' has letters or digits that are not English. Enter a schema name.");
        }
    }

    private static string BuildCamelCaseName(string[] words)
    {
        var sb = new StringBuilder();
        sb.Append(words[0].ToLowerInvariant());

        for (var i = 1; i < words.Length; i++)
        {
            AppendCamelCaseWord(sb, words[i]);
        }

        return sb.ToString();
    }

    private static void AppendCamelCaseWord(StringBuilder sb, string word)
    {
        if (word.Length == 0)
        {
            return;
        }

        sb.Append(char.ToUpperInvariant(word[0]));
        AppendRemainingLowercase(sb, word);
    }

    private static void AppendRemainingLowercase(StringBuilder sb, string word)
    {
        if (word.Length <= 1)
        {
            return;
        }

        sb.Append(word[1..].ToLowerInvariant());
    }
}
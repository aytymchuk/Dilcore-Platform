using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Dilcore.Blueprints.Domain;

/// <summary>
/// Replaces letters with their closest English form. The table covers Ukrainian Cyrillic and the Latin letters
/// that Unicode does not decompose. Other accented letters lose their accents.
/// </summary>
internal static partial class SchemaNameTransliterator
{
    private static readonly Dictionary<char, string> Letters = new()
    {
        ['а'] = "a",
        ['б'] = "b",
        ['в'] = "v",
        ['г'] = "h",
        ['ґ'] = "g",
        ['д'] = "d",
        ['е'] = "e",
        ['є'] = "ye",
        ['ж'] = "zh",
        ['з'] = "z",
        ['и'] = "y",
        ['і'] = "i",
        ['ї'] = "yi",
        ['й'] = "y",
        ['к'] = "k",
        ['л'] = "l",
        ['м'] = "m",
        ['н'] = "n",
        ['о'] = "o",
        ['п'] = "p",
        ['р'] = "r",
        ['с'] = "s",
        ['т'] = "t",
        ['у'] = "u",
        ['ф'] = "f",
        ['х'] = "kh",
        ['ц'] = "ts",
        ['ч'] = "ch",
        ['ш'] = "sh",
        ['щ'] = "shch",
        ['ь'] = "",
        ['ю'] = "yu",
        ['я'] = "ya",
        ['ё'] = "yo",
        ['ъ'] = "",
        ['ы'] = "y",
        ['э'] = "e",
        ['ł'] = "l",
        ['đ'] = "d",
        ['ð'] = "d",
        ['ħ'] = "h",
        ['ø'] = "o",
        ['ı'] = "i",
        ['ß'] = "ss",
        ['æ'] = "ae",
        ['œ'] = "oe",
        ['þ'] = "th"
    };

    public static string ToEnglishLetters(string text)
    {
        // The table goes first, on composed letters: decomposing would turn й into и and ї into і.
        var composed = text.Normalize(NormalizationForm.FormC).ToLowerInvariant();
        var joined = CyrillicApostropheRegex().Replace(composed, string.Empty);
        var replaced = string.Concat(joined.Select(Replace));

        return string.Concat(replaced.Normalize(NormalizationForm.FormD).Where(IsNotAccent));
    }

    private static string Replace(char letter) =>
        Letters.TryGetValue(letter, out var english) ? english : letter.ToString();

    private static bool IsNotAccent(char letter) =>
        CharUnicodeInfo.GetUnicodeCategory(letter) is var category && IsAccent(category) == false;

    private static bool IsAccent(UnicodeCategory category) => category == UnicodeCategory.NonSpacingMark;

    [GeneratedRegex(@"(?<=\p{IsCyrillic})['’ʼ](?=\p{IsCyrillic})")]
    private static partial Regex CyrillicApostropheRegex();
}
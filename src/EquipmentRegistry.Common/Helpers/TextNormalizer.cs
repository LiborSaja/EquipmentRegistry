using System.Globalization;
using System.Text;

namespace EquipmentRegistry.Common.Helpers;

/// <summary>
/// Normalizes user-entered text for storing and for case- and diacritics-insensitive searching.
/// </summary>
public static class TextNormalizer
{
    /// <summary>
    /// Trims the text; returns null when nothing is left.
    /// </summary>
    /// <param name="text">The text to trim.</param>
    /// <returns>The trimmed text, or null for null, empty or whitespace-only text.</returns>
    public static string? TrimToNull(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var trimmed = text.Trim();
        return trimmed;
    }

    /// <summary>
    /// Converts text to a form for searching: without diacritics and in lower case ("Čtečka" → "ctecka").
    /// </summary>
    /// <param name="text">The text to convert.</param>
    /// <returns>The search key; an empty string for null.</returns>
    public static string ToSearchKey(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var withoutDiacritics = RemoveDiacritics(text);
        var searchKey = withoutDiacritics.ToLowerInvariant();
        return searchKey;
    }

    /// <summary>
    /// Removes diacritical marks from letters ("Čtečka" → "Ctecka").
    /// </summary>
    /// <param name="text">The text to convert.</param>
    /// <returns>The text without diacritics.</returns>
    public static string RemoveDiacritics(string text)
    {
        // FormD splits a letter with a diacritic into the base letter and a separate combining mark,
        // so the marks can simply be skipped.
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        var result = builder.ToString().Normalize(NormalizationForm.FormC);
        return result;
    }
}

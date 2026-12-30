using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.FinnishMetadata.Helpers;

/// <summary>
/// Guards against accepting unrelated pages as metadata matches.
/// </summary>
public static class TitleMatcher
{
    // Links in Yle's site-wide menu. They appear on every search page whatever the query is, and earlier
    // plugin versions saved them as the match for unrelated shows.
    private static readonly HashSet<string> YleMenuIds = new(StringComparer.Ordinal)
    {
        "1-71193342", // Yle Somaliga
        "1-71193336", // Yle Arabic
        "1-3253227" // Yle Uutiset viittomakielellä
    };

    public static bool IsYleMenuId(string? id) => id != null && YleMenuIds.Contains(id);

    /// <summary>
    /// True if both titles are the same, ignoring case, accents, punctuation and a trailing "(year)".
    /// </summary>
    public static bool IsSameTitle(string? a, string? b)
    {
        string left = Normalize(a);
        return left.Length > 0 && left == Normalize(b);
    }

    /// <summary>
    /// True if the words of <paramref name="part"/> appear consecutively in <paramref name="title"/>.
    /// </summary>
    public static bool ContainsTitle(string? title, string? part)
    {
        string needle = Normalize(part);
        return needle.Length > 0 && $" {Normalize(title)} ".Contains($" {needle} ", StringComparison.Ordinal);
    }

    /// <summary>
    /// True if a URL slug such as "poliisit-uk-ajojahti" was made from the title. Ignores where the words are split.
    /// </summary>
    public static bool IsSlugOf(string slug, string? title)
    {
        string compactTitle = Normalize(title).Replace(" ", string.Empty, StringComparison.Ordinal);
        return compactTitle.Length > 0 && Normalize(slug).Replace(" ", string.Empty, StringComparison.Ordinal) == compactTitle;
    }

    private static string Normalize(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return string.Empty;
        }

        string text = Regex.Replace(title, @"\s*\(\d{4}\)\s*$", string.Empty).Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ');
            }
        }

        return string.Join(' ', builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}

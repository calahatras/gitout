using System;
using System.Collections.Generic;
using System.Linq;

namespace GitOut.Features.Palette;

public static class PaletteMatcher
{
    private static readonly char[] WordSeparators = [' ', '-', '_', '/', '\\', '.', '('];

    public static IReadOnlyList<PaletteItem> Filter(IEnumerable<PaletteItem> items, string? query)
    {
        string[] terms = (query ?? string.Empty).Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
        );
        string wholeQuery = string.Join(' ', terms);

        return items
            .Select((item, index) => (item, index))
            .Where(entry => terms.All(term => Contains(entry.item, term)))
            .OrderBy(entry => Rank(entry.item.Title, wholeQuery, terms))
            .ThenBy(entry => entry.item.Kind)
            .ThenBy(entry => entry.index)
            .Select(entry => entry.item)
            // GroupBy keeps the order of first appearance, so the group with the best match
            // comes first and rows stay ranked within their group.
            .GroupBy(item => item.Kind)
            .SelectMany(group => group)
            .ToList();
    }

    public static bool Contains(PaletteItem item, string term) =>
        item.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
        || (item.Detail?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)
        || (item.Keywords?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false);

    private static int Rank(string title, string wholeQuery, string[] terms) =>
        terms.Length switch
        {
            0 => 0,
            _ when title.StartsWith(wholeQuery, StringComparison.OrdinalIgnoreCase) => 0,
            _ when terms.All(term => StartsWord(title, term)) => 1,
            _ => 2,
        };

    private static bool StartsWord(string title, string term)
    {
        int index = title.IndexOf(term, StringComparison.OrdinalIgnoreCase);
        while (index >= 0)
        {
            if (index == 0 || WordSeparators.Contains(title[index - 1]))
            {
                return true;
            }
            index = title.IndexOf(term, index + 1, StringComparison.OrdinalIgnoreCase);
        }
        return false;
    }
}

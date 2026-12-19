using System;
using System.Collections.Generic;

namespace GitOut.Features.Palette;

public static class PaletteGroups
{
    public static string Header(PaletteItemKind kind) =>
        kind switch
        {
            PaletteItemKind.Page => "Pages",
            PaletteItemKind.Repository => "Repositories",
            PaletteItemKind.Command => "Commands",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown row kind"),
        };

    public static GroupPosition Position(IReadOnlyList<PaletteItem> items, PaletteItem item)
    {
        for (int index = 0; index < items.Count; index++)
        {
            if (!ReferenceEquals(items[index], item))
            {
                continue;
            }
            return index switch
            {
                0 => GroupPosition.FirstOfFirstGroup,
                _ when items[index - 1].Kind != item.Kind => GroupPosition.FirstOfLaterGroup,
                _ => GroupPosition.Inside,
            };
        }
        return GroupPosition.Inside;
    }
}

public enum GroupPosition
{
    Inside,
    FirstOfFirstGroup,
    FirstOfLaterGroup,
}

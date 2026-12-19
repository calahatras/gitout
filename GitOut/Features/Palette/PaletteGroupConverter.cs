using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace GitOut.Features.Palette;

// The list is bound along with the row so headers are recalculated when the rows change.
public sealed class PaletteGroupConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values is not [PaletteItem item, IReadOnlyList<PaletteItem> items, ..])
        {
            return parameter is "Text" ? string.Empty : Visibility.Collapsed;
        }

        GroupPosition position = PaletteGroups.Position(items, item);
        return parameter switch
        {
            "Text" => PaletteGroups.Header(item.Kind),
            "Divider" => position is GroupPosition.FirstOfLaterGroup
                ? Visibility.Visible
                : Visibility.Collapsed,
            _ => position is GroupPosition.Inside ? Visibility.Collapsed : Visibility.Visible,
        };
    }

    public object[] ConvertBack(
        object value,
        Type[] targetTypes,
        object? parameter,
        CultureInfo culture
    ) => throw new NotSupportedException();
}

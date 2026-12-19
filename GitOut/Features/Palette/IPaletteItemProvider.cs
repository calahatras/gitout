using System.Collections.Generic;

namespace GitOut.Features.Palette;

public interface IPaletteItemProvider
{
    IEnumerable<PaletteItem> GetItems(PaletteContext context);
}

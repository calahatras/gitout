using System;

namespace GitOut.Features.Palette;

// The palette runs the command with the parameter of its key binding, or null when it has none,
// so only mark commands that need no selection.
[AttributeUsage(AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
public sealed class PaletteCommandAttribute(string title) : Attribute
{
    public string Title { get; } = title;

    public string? Keywords { get; init; }

    public CommandEffect Effect { get; init; } = CommandEffect.Safe;

    public PaletteItemKind Kind { get; init; } = PaletteItemKind.Command;
}

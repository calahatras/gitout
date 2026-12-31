using System;
using System.Collections.Generic;
using GitOut.Features.Input;

namespace GitOut.Features.Palette;

public sealed class PaletteItem
{
    private readonly Func<IReadOnlyList<PaletteItem>>? children;

    private PaletteItem(
        PaletteItemKind kind,
        string title,
        string? detail,
        string? keywords,
        IReadOnlyList<KeyStroke> shortcuts,
        PaletteAction? action,
        Func<IReadOnlyList<PaletteItem>>? children
    )
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("A palette item needs a title", nameof(title));
        }
        Kind = kind;
        Title = title;
        Detail = detail;
        Keywords = keywords;
        Shortcuts = shortcuts;
        Action = action;
        this.children = children;
    }

    public PaletteItemKind Kind { get; }

    public string Title { get; }

    public string? Detail { get; }

    public string? Keywords { get; }

    public IReadOnlyList<KeyStroke> Shortcuts { get; }

    public IReadOnlyList<string> ShortcutBadges => Shortcuts.Count > 0 ? Shortcuts[0].Badges : [];

    public PaletteAction? Action { get; }

    public bool HasChildren => children is not null;

    public static PaletteItem Run(
        PaletteItemKind kind,
        string title,
        PaletteAction action,
        string? detail = null,
        string? keywords = null,
        IReadOnlyList<KeyStroke>? shortcuts = null
    ) => new(kind, title, detail, keywords, shortcuts ?? [], action, null);

    public static PaletteItem WithChildren(
        PaletteItemKind kind,
        string title,
        Func<IReadOnlyList<PaletteItem>> children,
        string? detail = null,
        string? keywords = null
    ) => new(kind, title, detail, keywords, [], null, children);

    public IReadOnlyList<PaletteItem> GetChildren() => children?.Invoke() ?? [];

    public override string ToString() => $"{Kind}: {Title}";
}

using System.Collections.Generic;
using System.Windows;
using GitOut.Features.Git;
using GitOut.Features.Input;

namespace GitOut.Features.Palette;

public sealed record PaletteContext(
    object? ShellViewModel,
    object? PageViewModel,
    string? CurrentPage,
    IGitRepository? CurrentRepository,
    IReadOnlyList<CollectedKeyBinding> KeyBindings,
    IInputElement? FocusTarget
);

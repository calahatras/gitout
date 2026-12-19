using System.Collections.Generic;
using System.Windows.Input;

namespace GitOut.Features.Input;

public static class KeyGestureLabels
{
    public static IReadOnlyList<string> Badges(ModifierKeys modifiers, Key key)
    {
        List<string> labels = ModifierLabels(modifiers);
        labels.Add(KeyLabel(key));
        return labels;
    }

    public static string Modifiers(ModifierKeys modifiers) =>
        string.Join("+", ModifierLabels(modifiers));

    public static string Full(ModifierKeys modifiers, Key key) =>
        string.Join("+", Badges(modifiers, key));

    public static string KeyLabel(Key key) =>
        key switch
        {
            Key.Escape => "Esc",
            Key.Return => "Enter",
            Key.Space => "Space",
            Key.Tab => "Tab",
            Key.Back => "Backspace",
            Key.Delete => "Del",
            Key.Home => "Home",
            Key.End => "End",
            Key.PageUp => "PgUp",
            Key.PageDown => "PgDn",
            Key.Left => "←",
            Key.Right => "→",
            Key.Up => "↑",
            Key.Down => "↓",
            Key.OemQuestion => "?",
            Key.OemPeriod => ".",
            Key.OemComma => ",",
            Key.OemPlus => "+",
            Key.OemMinus => "-",
            _ => key.ToString(),
        };

    private static List<string> ModifierLabels(ModifierKeys modifiers)
    {
        var parts = new List<string>(5);
        if (modifiers.HasFlag(ModifierKeys.Control))
        {
            parts.Add("Ctrl");
        }
        if (modifiers.HasFlag(ModifierKeys.Alt))
        {
            parts.Add("Alt");
        }
        if (modifiers.HasFlag(ModifierKeys.Shift))
        {
            parts.Add("Shift");
        }
        if (modifiers.HasFlag(ModifierKeys.Windows))
        {
            parts.Add("Win");
        }
        return parts;
    }
}

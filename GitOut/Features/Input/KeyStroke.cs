using System.Collections.Generic;
using System.Windows.Input;

namespace GitOut.Features.Input;

// KeyGesture rejects keys without modifiers (such as S to stage a file), which KeyBinding allows.
public readonly record struct KeyStroke(Key Key, ModifierKeys Modifiers = ModifierKeys.None)
{
    public IReadOnlyList<string> Badges => KeyGestureLabels.Badges(Modifiers, Key);

    public static KeyStroke From(KeyBinding binding) => new(binding.Key, binding.Modifiers);

    public override string ToString() => KeyGestureLabels.Full(Modifiers, Key);
}

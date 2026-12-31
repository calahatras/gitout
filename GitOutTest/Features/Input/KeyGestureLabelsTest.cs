using System.Windows.Input;
using NUnit.Framework;

namespace GitOut.Features.Input;

public class KeyGestureLabelsTest
{
    [TestCase(
        ModifierKeys.Control | ModifierKeys.Shift,
        Key.OemComma,
        new[] { "Ctrl", "Shift", "," }
    )]
    [TestCase(ModifierKeys.None, Key.F11, new[] { "F11" })]
    [TestCase(ModifierKeys.None, Key.OemQuestion, new[] { "?" })]
    [TestCase(
        ModifierKeys.Shift | ModifierKeys.Alt | ModifierKeys.Control,
        Key.K,
        new[] { "Ctrl", "Alt", "Shift", "K" }
    )]
    [TestCase(ModifierKeys.Shift, Key.Return, new[] { "Shift", "Enter" })]
    public void BadgesShouldListModifiersBeforeKey(
        ModifierKeys modifiers,
        Key key,
        string[] expected
    )
    {
        Assert.That(KeyGestureLabels.Badges(modifiers, key), Is.EqualTo(expected));
    }

    [TestCase(ModifierKeys.Control, Key.P, "Ctrl+P")]
    [TestCase(ModifierKeys.None, Key.OemQuestion, "?")]
    [TestCase(ModifierKeys.Alt, Key.Left, "Alt+←")]
    public void FullShouldJoinBadgesWithPlus(ModifierKeys modifiers, Key key, string expected)
    {
        Assert.That(KeyGestureLabels.Full(modifiers, key), Is.EqualTo(expected));
    }

    [Test]
    public void ModifiersShouldBeEmptyWithoutModifiers()
    {
        Assert.That(KeyGestureLabels.Modifiers(ModifierKeys.None), Is.Empty);
    }
}

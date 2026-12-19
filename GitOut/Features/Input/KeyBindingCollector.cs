using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;

namespace GitOut.Features.Input;

public sealed record CollectedKeyBinding(
    KeyBinding Binding,
    UIElement Owner,
    string? Description,
    string Category
)
{
    public KeyboardShortcutEntry? ToEntry() =>
        Description is { Length: > 0 } description
            ? new KeyboardShortcutEntry(Binding.Key, description, Category, Binding.Modifiers)
            : null;
}

// KeyBinding.Command is null until data binding has run, so collect from a loaded element.
public static class KeyBindingCollector
{
    public static IReadOnlyList<CollectedKeyBinding> Collect(DependencyObject root)
    {
        var result = new List<CollectedKeyBinding>();
        CollectFromElement(root, result);
        return result;
    }

    public static IReadOnlyList<CollectedKeyBinding> CollectOwn(UIElement element)
    {
        var result = new List<CollectedKeyBinding>();
        AddOwnBindings(element, result);
        return result;
    }

    private static void CollectFromElement(
        DependencyObject element,
        List<CollectedKeyBinding> result
    )
    {
        if (element is UIElement ui)
        {
            AddOwnBindings(ui, result);
        }

        foreach (object child in LogicalTreeHelper.GetChildren(element))
        {
            if (child is DependencyObject childObject)
            {
                CollectFromElement(childObject, result);
            }
        }
    }

    private static void AddOwnBindings(UIElement element, List<CollectedKeyBinding> result)
    {
        foreach (InputBinding binding in element.InputBindings)
        {
            if (binding is KeyBinding keyBinding)
            {
                string description = KeyboardShortcutsBehavior.GetDescription(keyBinding);
                result.Add(
                    new CollectedKeyBinding(
                        keyBinding,
                        element,
                        description.Length > 0 ? description : null,
                        KeyboardShortcutsBehavior.GetCategory(keyBinding)
                    )
                );
            }
        }
    }
}

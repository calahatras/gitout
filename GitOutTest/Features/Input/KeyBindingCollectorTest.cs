using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using NUnit.Framework;

namespace GitOut.Features.Input;

public class KeyBindingCollectorTest
{
    [Test]
    [Apartment(ApartmentState.STA)]
    public void CollectShouldReturnBindingsFromNestedElementsInDocumentOrder()
    {
        (UserControl page, ListView list) = CreatePage(new TestViewModel());

        IReadOnlyList<CollectedKeyBinding> collected = KeyBindingCollector.Collect(page);

        Assert.That(collected.Select(c => c.Binding.Key), Is.EqualTo(new[] { Key.K, Key.S }));
        Assert.That(collected[0].Owner, Is.SameAs(page));
        Assert.That(collected[1].Owner, Is.SameAs(list));
    }

    [Test]
    [Apartment(ApartmentState.STA)]
    public void CollectShouldKeepBindingsWithoutDescription()
    {
        (UserControl page, _) = CreatePage(new TestViewModel());

        IReadOnlyList<CollectedKeyBinding> collected = KeyBindingCollector.Collect(page);

        CollectedKeyBinding undescribed = collected.Single(c => c.Binding.Key == Key.S);
        Assert.That(undescribed.Description, Is.Null);
        Assert.That(undescribed.ToEntry(), Is.Null);
    }

    [Test]
    [Apartment(ApartmentState.STA)]
    public void ToEntryShouldCopyKeyModifiersDescriptionAndCategory()
    {
        (UserControl page, _) = CreatePage(new TestViewModel());

        KeyboardShortcutEntry? entry = KeyBindingCollector.Collect(page)[0].ToEntry();

        Assert.That(
            entry,
            Is.EqualTo(new KeyboardShortcutEntry(Key.K, "Open", "Global", ModifierKeys.Control))
        );
    }

    [Test]
    [Apartment(ApartmentState.STA)]
    public void CollectedCommandShouldBeViewModelInstanceAfterBinding()
    {
        var viewModel = new TestViewModel();
        (UserControl page, _) = CreatePage(viewModel);

        // Data binding resolves KeyBinding.Command on a later dispatcher pass, as it does on a
        // loaded page; collecting before that pass would see null commands.
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);
        IReadOnlyList<CollectedKeyBinding> collected = KeyBindingCollector.Collect(page);

        Assert.That(collected[0].Binding.Command, Is.SameAs(viewModel.OpenCommand));
        Assert.That(collected[1].Binding.Command, Is.SameAs(viewModel.StageCommand));
    }

    [Test]
    [Apartment(ApartmentState.STA)]
    public void GlobalShortcutsShouldComeFromWindowBindings()
    {
        var window = new Window();
        var settings = new KeyBinding(new NoOpCommand(), Key.P, ModifierKeys.Control);
        KeyboardShortcutsBehavior.SetDescription(settings, "Open Settings");
        KeyboardShortcutsBehavior.SetCategory(settings, "Global");
        window.InputBindings.Add(settings);
        window.InputBindings.Add(new KeyBinding(new NoOpCommand(), Key.Q, ModifierKeys.Alt));
        (UserControl page, _) = CreatePage(new TestViewModel());
        window.Content = page;
        var pageEntry = new KeyboardShortcutEntry(Key.S, "Stage file", "Workspace");

        IReadOnlyList<KeyboardShortcutEntry> entries =
            KeyboardShortcutsAdornerController.BuildEntries([pageEntry], window);

        Assert.That(
            entries,
            Is.EqualTo(
                new[]
                {
                    pageEntry,
                    new KeyboardShortcutEntry(
                        Key.P,
                        "Open Settings",
                        "Global",
                        ModifierKeys.Control
                    ),
                }.Concat(KeyboardShortcutCommands.ZoomShortcuts)
            )
        );
    }

    [Test]
    public void BuildEntriesWithoutWindowShouldOnlyAddZoomShortcuts()
    {
        IReadOnlyList<KeyboardShortcutEntry> entries =
            KeyboardShortcutsAdornerController.BuildEntries([], null);

        Assert.That(entries, Is.EqualTo(KeyboardShortcutCommands.ZoomShortcuts));
    }

    private static (UserControl Page, ListView List) CreatePage(TestViewModel viewModel)
    {
        var page = new UserControl();
        var described = Bind(Key.K, ModifierKeys.Control, nameof(TestViewModel.OpenCommand));
        KeyboardShortcutsBehavior.SetDescription(described, "Open");
        KeyboardShortcutsBehavior.SetCategory(described, "Global");
        page.InputBindings.Add(described);

        var list = new ListView();
        list.InputBindings.Add(Bind(Key.S, ModifierKeys.None, nameof(TestViewModel.StageCommand)));
        var panel = new StackPanel();
        _ = panel.Children.Add(list);
        page.Content = panel;
        page.DataContext = viewModel;
        return (page, list);
    }

    private static KeyBinding Bind(Key key, ModifierKeys modifiers, string path)
    {
        var binding = new KeyBinding { Key = key, Modifiers = modifiers };
        _ = BindingOperations.SetBinding(binding, InputBinding.CommandProperty, new Binding(path));
        return binding;
    }

    private sealed class TestViewModel
    {
        public ICommand OpenCommand { get; } = new NoOpCommand();
        public ICommand StageCommand { get; } = new NoOpCommand();
    }

    private sealed class NoOpCommand : ICommand
    {
        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) { }
    }
}

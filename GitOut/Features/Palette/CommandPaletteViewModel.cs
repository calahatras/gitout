using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using GitOut.Features.Git;
using GitOut.Features.Input;
using GitOut.Features.Wpf;

namespace GitOut.Features.Palette;

public sealed class CommandPaletteViewModel : INotifyPropertyChanged
{
    public const int PageSize = 8;

    private readonly IEnumerable<IPaletteItemProvider> providers;
    private readonly Stack<Level> levels = new();

    // All rows of the current level, before filtering by the query.
    private IReadOnlyList<PaletteItem> levelItems = [];
    private PaletteContext? context;

    public CommandPaletteViewModel(IEnumerable<IPaletteItemProvider> providers)
    {
        this.providers = providers;
        RunSelectedCommand = new CallbackCommand(RunSelected, () => SelectedItem is not null);
        BackCommand = new CallbackCommand(Back);
        CloseCommand = new CallbackCommand(Close);
        MoveSelectionCommand = new CallbackCommand<object>(parameter =>
            MoveSelection(parameter is string text && int.TryParse(text, out int delta) ? delta : 1)
        );
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ICommand RunSelectedCommand { get; }

    public ICommand BackCommand { get; }

    public ICommand CloseCommand { get; }

    public ICommand MoveSelectionCommand { get; }

    public bool IsEnabled { get; set; } = true;

    public bool IsOpen
    {
        get;
        private set => SetProperty(ref field, value);
    }

    public string Query
    {
        get;
        set
        {
            if (SetProperty(ref field, value ?? string.Empty))
            {
                ApplyQuery();
            }
        }
    } = string.Empty;

    public IReadOnlyList<PaletteItem> Items
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    public PaletteItem? SelectedItem
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>The title of the row whose sub menu is shown, or <see langword="null"/> at the top level.</summary>
    public string? Breadcrumb
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>The element that had focus when the palette opened; the view returns focus to it on close.</summary>
    public IInputElement? FocusTarget => context?.FocusTarget;

    internal Action<Action> Dispatch { get; set; } =
        action => Dispatcher.CurrentDispatcher.BeginInvoke(action, DispatcherPriority.Input);

    public void Open(PaletteContext paletteContext)
    {
        context = paletteContext;
        levels.Clear();
        Breadcrumb = null;
        levelItems = [.. providers.SelectMany(provider => provider.GetItems(paletteContext))];
        Query = string.Empty;
        ApplyQuery();
        IsOpen = true;
    }

    public void Close()
    {
        levels.Clear();
        IsOpen = false;
    }

    public void MoveSelection(int delta)
    {
        if (Items.Count == 0)
        {
            return;
        }
        int index = SelectedItem is null ? -1 : IndexOf(SelectedItem);
        int next = index < 0 ? 0 : (((index + delta) % Items.Count) + Items.Count) % Items.Count;
        SelectedItem = Items[next];
    }

    public void MovePage(int pages)
    {
        if (Items.Count == 0)
        {
            return;
        }
        int index = SelectedItem is null ? -1 : IndexOf(SelectedItem);
        int next = index < 0 ? 0 : Math.Clamp(index + (pages * PageSize), 0, Items.Count - 1);
        SelectedItem = Items[next];
    }

    public static PaletteContext CreateContext(OpenRequest request)
    {
        IReadOnlyList<CollectedKeyBinding> bindings =
        [
            .. request.Page is null ? [] : KeyBindingCollector.Collect(request.Page),
            .. KeyBindingCollector.CollectOwn(request.Window),
        ];
        object? pageViewModel = request.Page?.DataContext;
        return new PaletteContext(
            request.Window.DataContext,
            pageViewModel,
            request.CurrentPage,
            (pageViewModel as IRepositoryContext)?.Repository,
            bindings,
            Keyboard.FocusedElement
        );
    }

    private void RunSelected()
    {
        if (SelectedItem is not { } item)
        {
            return;
        }

        if (item.HasChildren)
        {
            levels.Push(new Level(levelItems, Query, item, Breadcrumb));
            levelItems = item.GetChildren();
            Breadcrumb = item.Title;
            Query = string.Empty;
            ApplyQuery();
            return;
        }

        if (item.Action is not { } action)
        {
            return;
        }
        IInputElement? focusTarget = context?.FocusTarget;
        Close();
        Dispatch(() =>
        {
            if (action.CanExecute(focusTarget))
            {
                action.Execute(focusTarget);
            }
        });
    }

    private void Back()
    {
        if (!levels.TryPop(out Level? previous))
        {
            Close();
            return;
        }
        levelItems = previous.Items;
        Breadcrumb = previous.Breadcrumb;
        Query = previous.Query;
        ApplyQuery();
        SelectedItem = Items.Contains(previous.Selected) ? previous.Selected : SelectedItem;
    }

    private void ApplyQuery()
    {
        Items = PaletteMatcher.Filter(levelItems, Query);
        SelectedItem = Items.Count > 0 ? Items[0] : null;
    }

    private int IndexOf(PaletteItem item)
    {
        for (int i = 0; i < Items.Count; i++)
        {
            if (ReferenceEquals(Items[i], item))
            {
                return i;
            }
        }
        return -1;
    }

    private bool SetProperty<T>(ref T prop, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(prop, value))
        {
            return false;
        }
        prop = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }

    private sealed record Level(
        IReadOnlyList<PaletteItem> Items,
        string Query,
        PaletteItem Selected,
        string? Breadcrumb
    );

    public sealed record OpenRequest(Window Window, ContentControl? Page, string? CurrentPage);
}

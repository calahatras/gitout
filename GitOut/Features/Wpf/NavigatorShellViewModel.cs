using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reactive.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using GitOut.Features.Diagnostics;
using GitOut.Features.Input;
using GitOut.Features.Material.Snackbar;
using GitOut.Features.Navigation;
using GitOut.Features.Palette;
using GitOut.Features.Settings;

namespace GitOut.Features.Wpf;

public sealed class NavigatorShellViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly IDisposable processStreamSubscription;

#pragma warning disable CS8618 // Non-nullable field is uninitialized. Consider declaring as nullable.
    public NavigatorShellViewModel() { }
#pragma warning restore CS8618 // Non-nullable field is uninitialized. Consider declaring as nullable.

    public NavigatorShellViewModel(
        INavigationService navigation,
        ISnackbarService snack,
        IProcessTelemetryCollector processCollection,
        ITitleService titleService,
        CommandPaletteViewModel palette
    )
    {
        Palette = palette;
        navigation.NavigationRequested += (sender, args) => Content = args.Control;
        titleService.TitleChanged += (sender, args) =>
            Title = string.IsNullOrWhiteSpace(args.Title) ? "git out" : $"{args.Title} � git out";

        var snacks = new ObservableCollection<Snack>();
        Snacks = CollectionViewSource.GetDefaultView(snacks);
        Snacks.SortDescriptions.Add(
            new SortDescription("DateAddedUtc", ListSortDirection.Ascending)
        );
        snack.SnackReceived += (sender, args) => ShowSnack(args.Snack, snacks);
        processStreamSubscription = processCollection
            .EventsStream.Select(item =>
                $"{item.ProcessName} {item.Options.Arguments} finished in {item.Duration.TotalMilliseconds}ms"
            )
            .Subscribe(statusText => StatusBarText = statusText);

        OpenSettingsCommand = new NavigateLocalCommand<object>(
            navigation,
            typeof(SettingsPage).FullName!,
            null,
            _ => navigation.CurrentPage != typeof(SettingsPage).FullName
        );
        ToggleFullScreenCommand = new NotNullCallbackCommand<Window>(window =>
        {
            if (window.WindowStyle == WindowStyle.None)
            {
                window.WindowStyle = WindowStyle.SingleBorderWindow;
                window.WindowState = WindowState.Normal;
            }
            else
            {
                window.WindowStyle = WindowStyle.None;
                window.WindowState = WindowState.Maximized;
            }
        });

        // The shell opens the palette rather than the palette itself, because only the shell
        // knows the current page and its name when Ctrl+K is pressed.
        OpenPaletteCommand = new NotNullCallbackCommand<Window>(
            window =>
                Palette.Open(
                    CommandPaletteViewModel.CreateContext(
                        new CommandPaletteViewModel.OpenRequest(
                            window,
                            Content,
                            navigation.CurrentPage
                        )
                    )
                ),
            _ => Palette.IsEnabled && !Palette.IsOpen
        );
    }

    public CommandPaletteViewModel Palette { get; }

    public ICommand OpenPaletteCommand { get; }

    [PaletteCommand("Settings", Kind = PaletteItemKind.Page, Keywords = "options preferences")]
    public ICommand OpenSettingsCommand { get; }

    [PaletteCommand("Toggle full screen", Keywords = "maximize window")]
    public ICommand ToggleFullScreenCommand { get; }

    [PaletteCommand("Navigate back", Keywords = "previous page")]
    public ICommand NavigateBackCommand { get; } = Commands.Navigate.Back;

    [PaletteCommand("Show keyboard shortcuts", Keywords = "help keys hotkeys")]
    public ICommand ShowShortcutsCommand { get; } = KeyboardShortcutCommands.ShowShortcuts;

    public string? Title
    {
        get;
        private set => SetProperty(ref field, value);
    }

    public bool IsStatusBarVisible
    {
        get;
        set => SetProperty(ref field, value);
    } = true;

    public string? StatusBarText
    {
        get;
        private set => SetProperty(ref field, value);
    }

    public ContentControl? Content
    {
        get;
        private set => SetProperty(ref field, value);
    }

    public ICollectionView Snacks { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public void Dispose() => processStreamSubscription.Dispose();

    private void SetProperty<T>(ref T prop, T value, [CallerMemberName] string? propertyName = null)
    {
        if (!ReferenceEquals(prop, value))
        {
            prop = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    private static void ShowSnack(Snack snack, ObservableCollection<Snack> snackStack)
    {
        Application.Current.Dispatcher.Invoke(() => snackStack.Add(snack));
        _ = snack.Canceled.Register(() =>
            Application.Current.Dispatcher.Invoke(() => snackStack.Remove(snack))
        );
    }
}

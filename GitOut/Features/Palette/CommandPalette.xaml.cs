using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace GitOut.Features.Palette;

public partial class CommandPalette : UserControl
{
    private CommandPaletteViewModel? viewModel;

    public CommandPalette()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        PreviewKeyDown += OnPreviewKeyDown;
        PART_Items.SelectionChanged += (_, _) =>
        {
            if (PART_Items.SelectedItem is { } selected)
            {
                PART_Items.ScrollIntoView(selected);
            }
        };
        // ListBoxItem marks the mouse events handled while selecting, so listen to handled ones too.
        PART_Items.AddHandler(
            MouseLeftButtonUpEvent,
            new MouseButtonEventHandler(OnItemClicked),
            handledEventsToo: true
        );
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        viewModel?.PropertyChanged -= OnViewModelPropertyChanged;
        viewModel = e.NewValue as CommandPaletteViewModel;
        viewModel?.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(CommandPaletteViewModel.IsOpen) || viewModel is null)
        {
            return;
        }

        if (viewModel.IsOpen)
        {
            // Visibility is bound to IsOpen, so wait until layout makes the text box focusable.
            _ = Dispatcher.BeginInvoke(
                () =>
                {
                    _ = PART_Query.Focus();
                    _ = Keyboard.Focus(PART_Query);
                    PART_Query.SelectAll();
                },
                DispatcherPriority.Input
            );
        }
        else
        {
            // Hand focus back synchronously, before the selected action runs on the dispatcher,
            // so routed commands and page key bindings work again straight away.
            RestoreFocus(viewModel.FocusTarget);
        }
    }

    private void RestoreFocus(IInputElement? target)
    {
        if (
            target is DependencyObject element
            && PresentationSource.FromDependencyObject(element) is not null
        )
        {
            _ = Keyboard.Focus(target);
            return;
        }

        // The element is gone (the page navigated); focus the window's content instead.
        if (Window.GetWindow(this) is { Content: UIElement root })
        {
            _ = root.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (viewModel is null || !viewModel.IsOpen)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Down:
                viewModel.MoveSelection(1);
                e.Handled = true;
                break;
            case Key.Up:
                viewModel.MoveSelection(-1);
                e.Handled = true;
                break;
            case Key.PageDown:
                viewModel.MovePage(1);
                e.Handled = true;
                break;
            case Key.PageUp:
                viewModel.MovePage(-1);
                e.Handled = true;
                break;
            case Key.Enter:
                // Ctrl+Enter is passed through as is: NavigateLocalCommand opens a new window
                // when Ctrl is held while it runs.
                viewModel.RunSelectedCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Escape:
                viewModel.BackCommand.Execute(null);
                e.Handled = true;
                break;
        }
    }

    private void OnItemClicked(object sender, MouseButtonEventArgs e)
    {
        if (
            viewModel is not null
            && e.OriginalSource is DependencyObject source
            && ItemsControl.ContainerFromElement(PART_Items, source) is ListBoxItem
        )
        {
            viewModel.RunSelectedCommand.Execute(null);
            e.Handled = true;
        }
    }
}

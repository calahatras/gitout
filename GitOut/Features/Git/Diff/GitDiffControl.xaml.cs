using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using GitOut.Features.Collections;
using GitOut.Features.Git.Patch;

namespace GitOut.Features.Git.Diff;

public partial class GitDiffControl : UserControl, INotifyPropertyChanged, IHunkLineVisitorProvider
{
    private static readonly TimeSpan DefaultParseTimeout = TimeSpan.FromSeconds(30);

    private static readonly string[] ImageFileExtensions = new[]
    {
        ".bmp",
        ".gif",
        ".png",
        ".jpg",
        ".jpeg",
        ".tiff",
        ".webp",
    };

    public static readonly DependencyProperty DiffProperty = DependencyProperty.Register(
        nameof(Diff),
        typeof(DiffContext),
        typeof(GitDiffControl),
        new PropertyMetadata(OnDiffChangesAsync)
    );

    public static readonly DependencyProperty ShowSpacesAsDotsProperty =
        DependencyProperty.Register(
            nameof(ShowSpacesAsDots),
            typeof(bool),
            typeof(GitDiffControl),
            new PropertyMetadata(false, OnSpacesViewModeChangedAsync)
        );

    public static readonly DependencyProperty CurrentContentProperty = DependencyProperty.Register(
        nameof(CurrentContent),
        typeof(object),
        typeof(GitDiffControl),
        new PropertyMetadata(null)
    );

    public static readonly DependencyProperty IsParsingProperty = DependencyProperty.Register(
        nameof(IsParsing),
        typeof(bool),
        typeof(GitDiffControl),
        new PropertyMetadata(false)
    );

    private CancellationTokenSource? parseCancellationTokenSource;

    public GitDiffControl() => InitializeComponent();

    internal TimeSpan ParseTimeout { get; set; } = DefaultParseTimeout;

    public bool IsParsing
    {
        get => (bool)GetValue(IsParsingProperty);
        set => SetValue(IsParsingProperty, value);
    }

    public object? CurrentContent
    {
        get => GetValue(CurrentContentProperty);
        set => SetValue(CurrentContentProperty, value);
    }

    public DiffContext Diff
    {
        get => (DiffContext)GetValue(DiffProperty);
        set => SetValue(DiffProperty, value);
    }

    public bool ShowSpacesAsDots
    {
        get => (bool)GetValue(ShowSpacesAsDotsProperty);
        set => SetValue(ShowSpacesAsDotsProperty, value);
    }

    public Rect SelectionPosition =>
        CurrentContent is GitDiffViewModel document && document.Selection is TextRange selection
            ? new Rect(
                selection.Start.GetCharacterRect(LogicalDirection.Forward).TopLeft,
                selection.End.GetCharacterRect(LogicalDirection.Forward).BottomRight
            )
            : Rect.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public IHunkLineVisitor? GetHunkVisitor(PatchMode mode)
    {
        if (
            CurrentContent is GitDiffViewModel document
            && document.Selection is TextRange selection
        )
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectionPosition)));
            Paragraph start = selection.Start.Paragraph;
            Paragraph end = selection.End.Paragraph;
            IReadOnlyCollection<(Paragraph, HunkLine)> diffContexts = document.DiffContexts;

            int contextOffset = diffContexts.FindIndex(context => context.Item1 == start);
            if (contextOffset == -1)
            {
                throw new InvalidOperationException(
                    "Invalid state, could not find matching paragraph"
                );
            }
            int endOffset = diffContexts.FindIndex(contextOffset, context => context.Item1 == end);
            if (endOffset == -1)
            {
                endOffset = diffContexts.Count - 1;
            }
            return new DiffHunkLineVisitor(
                mode,
                diffContexts.Select(item => item.Item2),
                contextOffset,
                endOffset
            );
        }
        return null;
    }

    /// <summary>
    /// Cancels an in-progress diff document parse or image load, if any.
    /// </summary>
    public void CancelParsing() => parseCancellationTokenSource?.Cancel();

    private async Task ParseCurrentContentAsync(IEnumerable<GitDiffHunk> hunks)
    {
        parseCancellationTokenSource?.Cancel();
        var cts = new CancellationTokenSource(ParseTimeout);
        parseCancellationTokenSource = cts;
        IsParsing = true;
        try
        {
            double pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            DiffDisplayOptions display = ShowSpacesAsDots
                ? new DiffDisplayOptions(
                    pixelsPerDip,
                    (Brush)Application.Current.Resources["MaterialLightDividers"],
                    (Brush)Application.Current.Resources["MaterialGray400"],
                    new ShowSpacesAsDotsTransform()
                )
                : new DiffDisplayOptions(
                    pixelsPerDip,
                    (Brush)Application.Current.Resources["MaterialLightDividers"],
                    (Brush)Application.Current.Resources["MaterialGray400"]
                );
            GitDiffViewModel vm = await GitDiffViewModel.ParseDiffAsync(hunks, display, cts.Token);
            if (!cts.IsCancellationRequested)
            {
                CurrentContent = vm;
                if (SynchronizationContext.Current is DispatcherSynchronizationContext)
                {
                    await Dispatcher.Yield(DispatcherPriority.Loaded);
                }
            }
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // Parsing timed out or was cancelled
        }
        finally
        {
            if (ReferenceEquals(parseCancellationTokenSource, cts))
            {
                parseCancellationTokenSource = null;
                IsParsing = false;
            }
            cts.Dispose();
        }
    }

    private async Task LoadImageContentAsync(DiffContext context)
    {
        parseCancellationTokenSource?.Cancel();
        var cts = new CancellationTokenSource(ParseTimeout);
        parseCancellationTokenSource = cts;
        IsParsing = true;
        try
        {
            if (
                context.DestinationId is not null
                && context.SourceId is not null
                && !context.SourceId.IsEmpty
            )
            {
                Stream sourceImage = await context.Blob!.GetSourceStreamAsync(cts.Token);
                if (!cts.IsCancellationRequested)
                {
                    CurrentContent = new ImageViewModel(
                        context.Blob.GetBaseStream(),
                        sourceImage
                    );
                }
            }
            else
            {
                CurrentContent = new ImageViewModel(context.Blob!.GetBaseStream());
            }
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // Image loading timed out or was cancelled
        }
        finally
        {
            if (ReferenceEquals(parseCancellationTokenSource, cts))
            {
                parseCancellationTokenSource = null;
                IsParsing = false;
            }
            cts.Dispose();
        }
    }

    private static async void OnDiffChangesAsync(
        DependencyObject d,
        DependencyPropertyChangedEventArgs e
    )
    {
        if (d is GitDiffControl control)
        {
            if (e.NewValue is null)
            {
                control.CancelParsing();
                control.CurrentContent = null;
            }
            else if (e.NewValue is DiffContext context)
            {
                string extension = context.FileExtension;
                if (context.Blob is not null)
                {
                    if (IsImageFile(extension))
                    {
                        await control.LoadImageContentAsync(context);
                    }
                }
                else if (context.Text is not null)
                {
                    await control.ParseCurrentContentAsync(context.Text.Hunks);
                }
            }
        }

        static bool IsImageFile(string extension) => ImageFileExtensions.Contains(extension);
    }

    private static async void OnSpacesViewModeChangedAsync(
        DependencyObject d,
        DependencyPropertyChangedEventArgs e
    )
    {
        if (
            d is GitDiffControl control
            && control.Diff is DiffContext context
            && context.Text is not null
        )
        {
            await control.ParseCurrentContentAsync(context.Text.Hunks);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using GitOut.Features.Text;

namespace GitOut.Features.Git.Diff;

public class GitDiffViewModel : IDocumentSelectionViewModel
{
    private const string FontFamilyName = "Consolas sans-serif";

    private GitDiffViewModel(
        FlowDocument document,
        IEnumerable<LineNumberViewModel> lineNumbers,
        List<(Paragraph, HunkLine)> diffContexts
    )
    {
        DiffContexts = diffContexts;
        Document = document;
        LineNumbers = lineNumbers;
    }

    public FlowDocument Document { get; }
    public IEnumerable<LineNumberViewModel> LineNumbers { get; }
    public TextRange? Selection { get; set; }

    public IReadOnlyCollection<(Paragraph, HunkLine)> DiffContexts { get; }

    public static async Task<GitDiffViewModel> ParseDiffAsync(
        IEnumerable<GitDiffHunk> result,
        DiffDisplayOptions display,
        CancellationToken cancellationToken = default
    )
    {
        const long yieldIntervalMs = 4;
        (List<ParsedHunk> parsedHunks, double maxWidth) = await Task.Run(
            () => PrecomputeHunks(result, display, cancellationToken),
            cancellationToken
        );

        var document = new FlowDocument
        {
            FontFamily = new FontFamily(FontFamilyName),
            FontSize = 12,
            PagePadding = new Thickness(0),
            PageWidth = maxWidth + 20,
        };
        var lineNumbers = new List<LineNumberViewModel>();
        var diffContexts = new List<(Paragraph, HunkLine)>();
        var stopwatch = Stopwatch.StartNew();

        foreach (ParsedHunk hunk in parsedHunks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var section = new Section
            {
                BorderBrush = display.DividerBrush,
                BorderThickness = new Thickness(0, 0, 0, 1),
            };
            Paragraph header = CreateHeaderParagraph(
                hunk.HeaderText,
                display.HeaderForeground
            );
            section.Blocks.Add(header);
            diffContexts.Add((header, hunk.Header));
            lineNumbers.Add(new LineNumberViewModel(null, null));

            for (int i = 0; i < hunk.Lines.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ParsedLine parsedLine = hunk.Lines[i];
                HunkLine text = parsedLine.Line;
                lineNumbers.Add(new LineNumberViewModel(text.FromIndex, text.ToIndex));

                var paragraph = new Paragraph { Margin = new Thickness(0) };
                foreach ((string tokenText, Brush? foreground) in parsedLine.Tokens)
                {
                    paragraph.Inlines.Add(
                        foreground is null
                            ? new Run(tokenText)
                            : new Run(tokenText) { Foreground = foreground }
                    );
                }
                DiffLineHighlighter.DecorateParagraph(paragraph, text);
                section.Blocks.Add(paragraph);
                diffContexts.Add((paragraph, text));

                if (stopwatch.ElapsedMilliseconds >= yieldIntervalMs)
                {
                    await YieldAsync();
                    cancellationToken.ThrowIfCancellationRequested();
                    stopwatch.Restart();
                }
            }
            document.Blocks.Add(section);
        }

        return new GitDiffViewModel(document, lineNumbers, diffContexts);

        static async Task YieldAsync()
        {
            if (SynchronizationContext.Current is DispatcherSynchronizationContext)
            {
                await Dispatcher.Yield(DispatcherPriority.ContextIdle);
            }
            else
            {
                await Task.Yield();
            }
        }

        static (List<ParsedHunk> Hunks, double MaxWidth) PrecomputeHunks(
            IEnumerable<GitDiffHunk> hunks,
            DiffDisplayOptions displayOptions,
            CancellationToken token
        )
        {
            var typeface = new Typeface(FontFamilyName);
            var parsedHunks = new List<ParsedHunk>();
            double maxLineWidth = 0;

            foreach (GitDiffHunk hunk in hunks)
            {
                token.ThrowIfCancellationRequested();
                string headerText = displayOptions.Transform.Transform(hunk.Header.StrippedLine);
                maxLineWidth = Math.Max(maxLineWidth, CalculateLineWidth(headerText, typeface, displayOptions));

                var parsedLines = new List<ParsedLine>();
                foreach (HunkLine line in hunk.Lines)
                {
                    token.ThrowIfCancellationRequested();
                    string transformedLine = displayOptions.Transform.Transform(line.StrippedLine);
                    maxLineWidth = Math.Max(
                        maxLineWidth,
                        CalculateLineWidth(transformedLine, typeface, displayOptions)
                    );
                    IReadOnlyList<(string Text, Brush? Foreground)> rawTokens =
                        CSharpSyntaxHighlighter.TokenizeLine(line.StrippedLine);
                    var transformedTokens = new (string Text, Brush? Foreground)[rawTokens.Count];
                    for (int i = 0; i < rawTokens.Count; i++)
                    {
                        transformedTokens[i] = (
                            displayOptions.Transform.Transform(rawTokens[i].Text),
                            rawTokens[i].Foreground
                        );
                    }
                    parsedLines.Add(new ParsedLine(line, transformedTokens));
                }
                parsedHunks.Add(new ParsedHunk(headerText, hunk.Header, parsedLines));
            }
            return (parsedHunks, maxLineWidth);
        }

        static double CalculateLineWidth(
            string transformedText,
            Typeface typeface,
            DiffDisplayOptions displayOptions
        ) =>
            new FormattedText(
                transformedText,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                typeface,
                12,
                Brushes.White,
                displayOptions.PixelsPerDip
            ).Width;

        static Paragraph CreateHeaderParagraph(string text, Brush foreground) =>
            new(new Run(text))
            {
                Background = Brushes.Transparent,
                Foreground = foreground,
                FontSize = 11,
                Margin = new Thickness(0),
            };
    }

    private sealed record ParsedHunk(
        string HeaderText,
        HunkLine Header,
        IReadOnlyList<ParsedLine> Lines
    );

    private sealed record ParsedLine(
        HunkLine Line,
        IReadOnlyList<(string Text, Brush? Foreground)> Tokens
    );

    private static class DiffLineHighlighter
    {
        private static readonly Brush RemovedLineBackground = new SolidColorBrush(
            Color.FromArgb(128, 200, 90, 90)
        );
        private static readonly Brush AddedLineBackground = new SolidColorBrush(
            Color.FromArgb(90, 90, 200, 90)
        );

        public static void DecorateParagraph(TextElement paragraph, HunkLine line) =>
            paragraph.Background = line.Type switch
            {
                DiffLineType.Added => AddedLineBackground,
                DiffLineType.Removed => RemovedLineBackground,
                _ => Brushes.Transparent,
            };
    }
}

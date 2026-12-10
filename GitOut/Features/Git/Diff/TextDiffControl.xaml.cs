using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace GitOut.Features.Git.Diff;

public partial class TextDiffControl : UserControl
{
    public static readonly DependencyProperty DocumentProperty = DependencyProperty.Register(
        nameof(Document),
        typeof(FlowDocument),
        typeof(TextDiffControl),
        new PropertyMetadata(OnDocumentUpdated)
    );

    public static readonly DependencyProperty LineNumbersProperty = DependencyProperty.Register(
        nameof(LineNumbers),
        typeof(IEnumerable<LineNumberViewModel>),
        typeof(TextDiffControl),
        new PropertyMetadata(null, OnLineNumbersUpdated)
    );

    public TextDiffControl() => InitializeComponent();

    public FlowDocument? Document
    {
        get => (FlowDocument?)GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    public IEnumerable<LineNumberViewModel>? LineNumbers
    {
        get => (IEnumerable<LineNumberViewModel>?)GetValue(LineNumbersProperty);
        set => SetValue(LineNumbersProperty, value);
    }

    private void TunnelEventToParentScroll(object sender, MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Shift)
        {
            DocumentScroll.ScrollToHorizontalOffset(DocumentScroll.HorizontalOffset - e.Delta);
        }
        else
        {
            DocumentScroll.ScrollToVerticalOffset(DocumentScroll.VerticalOffset - e.Delta);
        }
    }

    private void CopySelectedText(object sender, ExecutedRoutedEventArgs e)
    {
        e.Handled = true;
        Clipboard.SetText(
            HunksViewer.Selection.Text.Replace('\u00B7', ' '),
            TextDataFormat.UnicodeText
        );
    }

    private static void OnLineNumbersUpdated(
        DependencyObject d,
        DependencyPropertyChangedEventArgs e
    )
    {
        if (d is not TextDiffControl textControl)
        {
            return;
        }
        if (e.NewValue is not IEnumerable<LineNumberViewModel> lineNumbers)
        {
            textControl.WorkingTreeLinesText.Text = string.Empty;
            textControl.IndexLinesText.Text = string.Empty;
            textControl.IndexLinesText.Visibility = Visibility.Collapsed;
            return;
        }

        var workingTreeBuilder = new StringBuilder();
        var indexBuilder = new StringBuilder();
        bool hasAnyDifference = false;
        bool isFirst = true;
        foreach (LineNumberViewModel line in lineNumbers)
        {
            if (!isFirst)
            {
                _ = workingTreeBuilder.AppendLine();
                _ = indexBuilder.AppendLine();
            }
            isFirst = false;

            _ = workingTreeBuilder.Append(
                line.WorkingTreeLineNumber?.ToString(CultureInfo.InvariantCulture) ?? " "
            );
            if (line.IsDifferent)
            {
                hasAnyDifference = true;
                _ = indexBuilder.Append(
                    line.IndexLineNumber?.ToString(CultureInfo.InvariantCulture) ?? string.Empty
                );
            }
        }

        textControl.WorkingTreeLinesText.Text = workingTreeBuilder.ToString();
        textControl.IndexLinesText.Text = indexBuilder.ToString();
        textControl.IndexLinesText.Visibility = hasAnyDifference
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private static void OnDocumentUpdated(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextDiffControl textControl)
        {
            SynchronizationContext.Current?.Post(
                d =>
                {
                    var control = (TextDiffControl)d!;
                    if (
                        control.DataContext is IDocumentSelectionViewModel vm
                        && control.HunksViewer.Document == e.NewValue
                    )
                    {
                        vm.Selection = control.HunksViewer.Selection;
                    }
                },
                textControl
            );
        }
    }
}

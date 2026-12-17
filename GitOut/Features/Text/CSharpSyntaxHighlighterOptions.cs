using System.Windows.Media;

namespace GitOut.Features.Text;

public static class CSharpSyntaxHighlighterOptions
{
    public static readonly Brush CommentForegroundColor = CreateFrozenBrush(86, 214, 156);
    public static readonly Brush KeywordForegroundColor = CreateFrozenBrush(86, 156, 214);
    public static readonly Brush ControlKeywordForegroundColor = CreateFrozenBrush(216, 160, 223);
    public static readonly Brush StringForegroundColor = Brushes.PeachPuff;

    private static SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}

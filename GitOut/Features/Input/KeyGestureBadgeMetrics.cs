using System.Windows;

namespace GitOut.Features.Input;

public static class KeyGestureBadgeMetrics
{
    public const double PaddingHorizontal = 8;

    public const double PaddingVertical = 3;

    public const double CornerRadius = 4;

    public const double FontSize = 11;

    public const double SeparatorGapBefore = 2;

    public const double SeparatorGapAfter = 2;

    public const string FillBrushKey = "MaterialGray700";

    public const string BorderBrushKey = "MaterialGray500";

    public const string TextBrushKey = "MaterialForegroundBase";

    public static Thickness Padding { get; } =
        new(PaddingHorizontal, PaddingVertical, PaddingHorizontal, PaddingVertical);

    public static CornerRadius BadgeCornerRadius { get; } = new(CornerRadius);

    public static Thickness SeparatorMargin { get; } =
        new(SeparatorGapBefore, 0, SeparatorGapAfter, 0);
}

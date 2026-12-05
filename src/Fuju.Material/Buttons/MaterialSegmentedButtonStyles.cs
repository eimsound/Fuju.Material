using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The shared styles and corner geometry of a segmented button's row.</summary>
public static class MaterialSegmentedButtonStyles
{
    // OutlinedSegmentedButtonTokens disabled text is OnSurface at 38%; disabled outline is OnSurface at 12%.
    // ColorToken cannot express alpha from a theme role, so these source-matched values retain the system WindowText role.
    // Source: MaterialColors.OnSurface light and dark values, alpha from
    // OutlinedSegmentedButtonTokens.DisabledLabelTextOpacity.
    private static readonly ColorToken DisabledContent = ColorToken.Define(
        Color.Hex(0x1D1B20).WithAlpha(0.38f),
        Color.Hex(0xE6E0E9).WithAlpha(0.38f), HighContrastRole.WindowText);
    // Source: MaterialColors.OnSurface light and dark values, alpha from
    // OutlinedSegmentedButtonTokens.DisabledOutlineOpacity.
    private static readonly ColorToken DisabledOutline = ColorToken.Define(
        Color.Hex(0x1D1B20).WithAlpha(0.12f),
        Color.Hex(0xE6E0E9).WithAlpha(0.12f), HighContrastRole.WindowText);
    private static readonly Style?[] s_styles = new Style?[16];

    /// <summary>The corner radii of one segment in the row, mirrored for right-to-left.</summary>
    /// <param name="index">The segment's position in the row.</param>
    /// <param name="count">How many segments the row has.</param>
    /// <param name="rtl">Whether the row is mirrored.</param>
    public static CornerRadii Corners(int index, int count, bool rtl)
    {
        const float radius = 20; // Compose CornerFull, clamped to half the 40 px container.
        int edge = count <= 1 ? 0 : index == 0 ? 1 : index == count - 1 ? 2 : 3;
        return (edge, rtl) switch
        {
            (1, false) => new CornerRadii(radius, 0, 0, radius),
            (2, false) => new CornerRadii(0, radius, radius, 0),
            (1, true) => new CornerRadii(0, radius, radius, 0),
            (2, true) => new CornerRadii(radius, 0, 0, radius),
            (0, _) => new CornerRadii(radius),
            _ => new CornerRadii(0),
        };
    }

    /// <summary>The style of one segment, selected or not, in its place in the row.</summary>
    /// <param name="selected">Whether the segment is selected.</param>
    /// <param name="index">The segment's position in the row.</param>
    /// <param name="count">How many segments the row has.</param>
    /// <param name="rtl">Whether the row is mirrored.</param>
    public static Style For(bool selected, int index, int count, bool rtl)
    {
        int edge = count <= 1 ? 0 : index == 0 ? 1 : index == count - 1 ? 2 : 3;
        int key = (selected ? 4 : 0) + edge;
        int cacheKey = key + (rtl ? 8 : 0);
        return s_styles[cacheKey] ??= Build(selected, Corners(index, count, rtl));
    }

    private static Style Build(bool selected, CornerRadii corners)
    {
        ColorToken content = selected ? MaterialColors.OnSecondaryContainer : MaterialColors.OnSurface;
        var style = new Style().Foreground(content)
            .Border(MaterialSegmentedButton.BorderWidth, MaterialColors.Outline).CornerRadius(corners)
            .Padding(new Fuju.Insets(0))
            .Disabled(static s => s.Foreground(DisabledContent).BorderColor(DisabledOutline))
            .FocusVisible(static s => s.FocusVisual());
        if (selected)
            style.Background(MaterialColors.SecondaryContainer);
        else
            style.Background(Color.Transparent);
        style.Freeze();
        return style;
    }
}

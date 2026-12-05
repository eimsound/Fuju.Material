using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The shared, frozen plain tooltip style and its content surface.</summary>
internal static class MaterialTooltipStyles
{
    private static readonly Style s_plain = CreatePlainStyle();

    private static Style CreatePlainStyle()
    {
        var style = new Style()
        .Background(MaterialColors.InverseSurface)
        .Foreground(MaterialColors.InverseOnSurface)
        .CornerRadius(MaterialCorners.ExtraSmall)
        .TextStyle(MaterialTypography.BodySmall);
        style.Freeze();
        return style;
    }

    internal static Node Plain(Node content) => UI.Stack(content)
        .Padding(8, 4, 8, 4)
        .Style(s_plain)
        .MinWidth(40)
        .MinHeight(24)
        // Source: androidx.compose.material3 TooltipDefaults.plainTooltipMaxWidth (Tooltip.kt), 200.dp.
        .MaxWidth(200);
}

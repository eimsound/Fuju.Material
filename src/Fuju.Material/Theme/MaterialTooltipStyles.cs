using Fuju.Styling;
using Fuju.Theming;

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

    // Source: Tooltip.kt, PlainTooltip, TooltipMinWidth and TooltipMinHeight, PlainTooltipContentPadding
    // and TooltipDefaults.plainTooltipMaxWidth. The core presenter and a TooltipBox share the same tokens.
    private const float MinWidth = 40;
    internal const float MaxWidth = 200;

    internal static Node Plain(Node content) => Decorate(UI.Stack(content), MaxWidth);

    internal static Node Anchored(Node content, bool showCaret, float maxWidth, ColorToken? container, ColorToken? ink)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (!float.IsFinite(maxWidth) || maxWidth < MinWidth)
            throw new ArgumentOutOfRangeException(nameof(maxWidth));

        Node surface = Decorate(new PlainLayout(content, showCaret, container ?? MaterialColors.InverseSurface), maxWidth);
        if (container is { } background)
            surface.Background(background);
        if (ink is { } foreground)
            surface.Foreground(foreground);
        return surface.TestId("material-plain-tooltip");
    }

    private static Node Decorate(Node node, float maxWidth) =>
        node.Padding(8, 4, 8, 4).Style(s_plain).MinWidth(MinWidth).MinHeight(24).MaxWidth(maxWidth);

    private sealed class PlainLayout : MaterialTooltipSurface
    {
        public PlainLayout(Node content, bool showCaret, ColorToken container)
            : base(showCaret, container, MaterialCorners.ExtraSmall)
        {
            AddChild(UI.Stack(content));
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size size = children[0].Measure(constraints);
            children[0].Place(0, 0);
            return size;
        }
    }
}

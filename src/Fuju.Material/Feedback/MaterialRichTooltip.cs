using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// Creates an anchored, interactive Material rich tooltip. It opens when the pointer rests on its anchor, when the
/// anchor takes the keyboard focus, on a long press by a finger or pen, and when the caller opens it.
/// </summary>
public static class MaterialRichTooltip
{
    // Source: Tooltip.kt, TooltipDefaults.richTooltipMaxWidth (320.dp), TooltipMinWidth (40.dp), TooltipMinHeight (24.dp).
    internal const float MaxWidth = 320;
    private const float MinWidth = 40;
    private const float MinHeight = 24;

    /// <summary>Builds a fresh rich surface for each opening.</summary>
    internal static Node Surface(Node text, Node? title, Node? action, bool showCaret = false,
        MaterialRichTooltipColors? colors = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        MaterialRichTooltipColors roles = colors ?? MaterialRichTooltipColors.Default;
        // Source: Tooltip.kt, RichTooltip, and RichTooltipTokens: the title in SubheadFont (TitleSmall) and SubheadColor
        // (OnSurfaceVariant), the text in SupportingTextFont (BodyMedium) and SupportingTextColor (OnSurfaceVariant),
        // the action in ActionLabelTextFont (LabelLarge) and ActionLabelTextColor (Primary); the container in
        // ContainerColor (SurfaceContainer), ContainerShape (CornerMedium) and ContainerElevation (Level2) as its shadow.
        // Ours: the reference has no close control, and neither has this: Escape, a press outside and the pointer
        // leaving dismiss it.
        Node? heading = title is null ? null
            : Stack(title).TextStyle(MaterialTypography.TitleSmall).Foreground(roles.Title);
        Node body = Stack(text).TextStyle(MaterialTypography.BodyMedium).Foreground(roles.Content);
        Node? button = action is null ? null
            : Stack(action).TextStyle(MaterialTypography.LabelLarge).Foreground(roles.Action);
        return new RichTooltipLayout(heading, body, button, showCaret, roles.Container)
            .Background(roles.Container).CornerRadius(MaterialCorners.Medium)
            .Elevation(ContainerElevation).TestId("material-rich-tooltip");
    }

    // Source: Tooltip.kt, RichTooltip: a Surface sized in (TooltipMinWidth, maxWidth, TooltipMinHeight) around a Column
    // padded RichTooltipHorizontalPadding at each side.
    private sealed class RichTooltipLayout : MaterialTooltipSurface
    {
        private const float HorizontalPadding = 16; // Source: Tooltip.kt, RichTooltipHorizontalPadding.
        private const float HeightToSubheadFirstLine = 28; // Source: Tooltip.kt, HeightToSubheadFirstLine.
        private const float HeightFromSubheadToTextFirstLine = 24; // Source: Tooltip.kt, HeightFromSubheadToTextFirstLine.
        private const float TextBottomPadding = 16; // Source: Tooltip.kt, TextBottomPadding.
        private const float PlainTooltipVerticalPadding = 4; // Source: Tooltip.kt, PlainTooltipVerticalPadding.
        private const float ActionLabelMinHeight = 36; // Source: Tooltip.kt, ActionLabelMinHeight.
        private const float ActionLabelBottomPadding = 8; // Source: Tooltip.kt, ActionLabelBottomPadding.

        private readonly bool _hasTitle, _hasAction;

        public RichTooltipLayout(Node? title, Node text, Node? action, bool showCaret, ColorToken container)
            : base(showCaret, container, MaterialCorners.Medium)
        {
            _hasTitle = title is not null;
            _hasAction = action is not null;
            if (title is not null)
                AddChild(title);
            AddChild(text);
            if (action is not null)
                AddChild(action);
        }

        /// <inheritdoc/>
        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            // Each child is measured once.
            float maxWidth = MathF.Min(MaxWidth, constraints.MaxWidth);
            var inner = new Constraints(0, MathF.Max(0, maxWidth - (2 * HorizontalPadding)), 0, float.PositiveInfinity);
            int index = 0;
            float y = 0, width = 0;
            if (_hasTitle)
            {
                // Modifier.paddingFromBaseline(top = HeightToSubheadFirstLine).
                LayoutChild title = children[index++];
                Size size = title.Measure(inner);
                TextLine line = title.FirstLine;
                float top = line.IsNone ? 0 : MathF.Max(0, HeightToSubheadFirstLine - line.Baseline);
                title.Place(HorizontalPadding, top);
                y = top + size.Height;
                width = size.Width;
            }

            LayoutChild text = children[index++];
            Size textSize = text.Measure(inner);
            width = MathF.Max(width, textSize.Width);
            if (!_hasTitle && !_hasAction)
            {
                // Modifier.textVerticalPadding: PlainTooltipVerticalPadding above and below a text on its own.
                text.Place(HorizontalPadding, PlainTooltipVerticalPadding);
                y = textSize.Height + (2 * PlainTooltipVerticalPadding);
            }
            else
            {
                // Modifier.textVerticalPadding: paddingFromBaseline(top = HeightFromSubheadToTextFirstLine), then
                // TextBottomPadding under it.
                TextLine line = text.FirstLine;
                float top = y + (line.IsNone ? 0 : MathF.Max(0, HeightFromSubheadToTextFirstLine - line.Baseline));
                text.Place(HorizontalPadding, top);
                y = top + textSize.Height + TextBottomPadding;
            }

            if (_hasAction)
            {
                // Modifier.requiredHeightIn(min = ActionLabelMinHeight).padding(bottom = ActionLabelBottomPadding).
                LayoutChild action = children[index];
                Size size = action.Measure(inner);
                action.Place(HorizontalPadding, y);
                y += MathF.Max(ActionLabelMinHeight, size.Height + ActionLabelBottomPadding);
                width = MathF.Max(width, size.Width);
            }

            return constraints.Constrain(new Size(
                Math.Clamp(width + (2 * HorizontalPadding), MathF.Min(MinWidth, maxWidth), maxWidth), MathF.Max(MinHeight, y)));
        }
    }

    /// <summary>The first or last tab stop of a subtree, in tree order.</summary>
    // Source: Tooltip.kt, RichTooltip: shadowElevation = RichTooltipTokens.ContainerElevation, ElevationTokens.Level2
    // (3 dp), in MaterialElevation's shadow for the level, and none in a high-contrast theme.
    private static readonly ElevationToken ContainerElevation = MaterialElevation.Level2Popup;
}

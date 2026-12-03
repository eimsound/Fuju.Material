using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 status badges and logical top-end badge attachment.</summary>
public static class MaterialBadge
{
    /// <summary>Creates the small, decorative status dot.</summary>
    public static Node Dot() => Stack().Width(MaterialBadgeTokens.Size).Height(MaterialBadgeTokens.Size)
        .Background(MaterialBadgeTokens.Container).CornerRadius(MaterialShapes.Full);

    /// <summary>Creates a content badge. Text is read dynamically when <paramref name="value"/> changes.</summary>
    public static Node Content(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return BuildContent(value);
    }

    /// <summary>Creates a content badge whose value is read reactively by Fuju.</summary>
    public static Node Content(Func<string> value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Dynamic(() => BuildContent(value()));
    }

    /// <summary>Places a badge at the anchor's logical top-end corner, preserving anchor measurement.</summary>
    public static Node Attached(Node anchor, Node badge)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(badge);
        return new BadgedLayout(anchor, badge);
    }

    private static Node BuildContent(string value) =>
        Text(value).TextStyle(MaterialTypography.LabelSmall).Foreground(MaterialBadgeTokens.Content)
            .Padding(new Insets(MaterialBadgeTokens.HorizontalPadding, 0))
            .MinWidth(MaterialBadgeTokens.LargeSize).MinHeight(MaterialBadgeTokens.LargeSize)
            .Background(MaterialBadgeTokens.Container).CornerRadius(MaterialShapes.Full)
            .AccessibleName(value);

    private sealed class BadgedLayout : Layout
    {
        private readonly Node _anchor, _badge;
        public BadgedLayout(Node anchor, Node badge) { _anchor = anchor; _badge = badge; AddChild(anchor); AddChild(badge); }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            LayoutChild anchor = children[0], badge = children[1];
            Size anchorSize = anchor.Measure(constraints);
            Size badgeSize = badge.Measure(new Constraints(0, constraints.MaxWidth, 0, constraints.MaxHeight));
            anchor.Place(0, 0);
            bool hasContent = badgeSize.Width > MaterialBadgeTokens.Size;
            float xOffset = hasContent ? MaterialBadgeTokens.ContentHorizontalOffset : MaterialBadgeTokens.DotOffset;
            float yOffset = hasContent ? MaterialBadgeTokens.ContentVerticalOffset : MaterialBadgeTokens.DotOffset;
            // Layout places flow-relative coordinates and mirrors them after Arrange for RTL.
            float x = anchorSize.Width - xOffset;
            // Compose anchors the badge by its center: content can overhang above its anchor.
            badge.Place(x, -badgeSize.Height + yOffset);
            return anchorSize;
        }
    }
}

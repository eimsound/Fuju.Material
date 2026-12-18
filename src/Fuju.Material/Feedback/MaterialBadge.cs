using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 status badges and logical top-end badge attachment.</summary>
public static class MaterialBadge
{
    /// <summary>
    /// The most characters a badge shows, four: the official badges spec states the limit and its example for a count
    /// that outgrows it is "999+". Ours: the pinned source's <c>Badge</c> takes arbitrary content and states no limit.
    /// </summary>
    public const int MaxLength = 4;

    /// <summary>Creates the small, decorative status dot.</summary>
    /// <param name="container">The dot's role, or <see langword="null"/> for the error role.</param>
    internal static Node Dot(ColorToken? container = null) =>
        Stack().Width(MaterialBadgeTokens.Size).Height(MaterialBadgeTokens.Size)
            .Background(container ?? MaterialBadgeTokens.Container).CornerRadius(MaterialCorners.Full);

    /// <summary>Creates a content badge. Text is read dynamically when <paramref name="value"/> changes.</summary>
    internal static Node Content(string value, ColorToken? container = null, ColorToken? content = null)
    {
        ArgumentNullException.ThrowIfNull(value);
        return BuildContent(value, container, content);
    }

    /// <summary>Creates a content badge whose value is read reactively by Fuju.</summary>
    internal static Node Content(Func<string> value, ColorToken? container = null, ColorToken? content = null)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Dynamic(() => BuildContent(value(), container, content));
    }

    /// <summary>Creates a count badge, which shows "999+" once the count outgrows four characters.</summary>
    /// <param name="count">The count; tracked.</param>
    /// <param name="container">The container role, or <see langword="null"/> for the error role.</param>
    /// <param name="content">The text role, or <see langword="null"/> for on-error.</param>
    internal static Node Number(Func<int> count, ColorToken? container = null, ColorToken? content = null)
    {
        ArgumentNullException.ThrowIfNull(count);
        return Content(() => Format(count()), container, content);
    }

    /// <summary>Creates a count badge for a count that does not change.</summary>
    /// <param name="count">The count.</param>
    /// <param name="container">The container role, or <see langword="null"/> for the error role.</param>
    /// <param name="content">The text role, or <see langword="null"/> for on-error.</param>
    internal static Node Number(int count, ColorToken? container = null, ColorToken? content = null) =>
        Content(Format(count), container, content);

    /// <summary>A count as a badge shows it: three digits and a plus past 999, as the spec's example does.</summary>
    private static string Format(int count) => count > 999 ? "999+" : count.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// The text a badge shows for a value: the value itself up to four characters, else its first three and a plus, so the
    /// badge never grows past the four characters the spec allows.
    /// </summary>
    private static string Shorten(string value) =>
        value.Length <= MaxLength ? value : string.Concat(value.AsSpan(0, MaxLength - 1), "+");

    /// <summary>Creates a badge around any content: Badge.kt's <c>Badge(content = ...)</c>.</summary>
    internal static Node Around(Node content, ColorToken? container = null, ColorToken? contentColor = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        return Frame(content, container, contentColor);
    }

    /// <summary>Places a badge at the anchor's logical top-end corner, preserving anchor measurement.</summary>
    internal static Node Attached(Node anchor, Node badge)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(badge);
        return new BadgedLayout(anchor, badge);
    }

    // Source: Badge.kt, Badge: a Row at least LargeSize each way, its content centred along both axes
    // (verticalAlignment = CenterVertically, horizontalArrangement = Center) inside BadgeWithContentHorizontalPadding,
    // set in BadgeTokens.LargeLabelTextFont (LabelSmall). A single digit is narrower than the 8 px the padding leaves it.
    private static Node BuildContent(string value, ColorToken? container, ColorToken? content) =>
        Frame(Text(Shorten(value)).AccessibleName(value), container, content);

    // Source: Badge.kt, Badge: the content takes `contentColor` and BadgeTokens.LargeLabelTextFont.
    private static Node Frame(Node inner, ColorToken? container, ColorToken? content) =>
        Stack(inner)
            .TextStyle(MaterialTypography.LabelSmall).Foreground(content ?? MaterialBadgeTokens.Content)
            .AlignItems(Align.Center)
            .Padding(new Insets(MaterialBadgeTokens.HorizontalPadding, 0))
            .MinWidth(MaterialBadgeTokens.LargeSize).MinHeight(MaterialBadgeTokens.LargeSize)
            .Background(container ?? MaterialBadgeTokens.Container).CornerRadius(MaterialCorners.Full);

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

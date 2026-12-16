using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Creates standard and short Material 3 navigation bars.</summary>
public static class MaterialNavigationBar
{
    // The reference's measurements for this control: fixed values, so they sit here rather than in the styles,
    // which draw with them. Each names the token it comes from.
    /// <summary>
    /// The bar's container height, from NavigationBarTokens.ContainerHeight: the short bar's own, and the baseline the
    /// other measurements are taken against.
    /// </summary>
    public const float ContainerHeight = 64;

    /// <summary>The expressive bar's taller container, from NavigationBarTokens.TallContainerHeight.</summary>
    public const float TallContainerHeight = 80;

    /// <summary>Creates the standard bar: vertically stacked icon and label, with selected indicator and single selection.</summary>
    internal static Node Create(Func<int> selectedIndex, Action<int> onSelected, MaterialNavigationEntry[] entries,
        bool alwaysShowLabel = true, string? accessibleName = null) =>
        Reactive.Untracked(() => Build(selectedIndex, onSelected, entries, false, alwaysShowLabel,
            MaterialNavigationIconPosition.Top, MaterialShortNavigationArrangement.EqualWeight, accessibleName));
    /// <summary>Creates the short bar with top or start-positioned icons and equal-weight or centered arrangement.</summary>
    internal static Node CreateShort(Func<int> selectedIndex, Action<int> onSelected, MaterialNavigationEntry[] entries,
        MaterialNavigationIconPosition iconPosition = MaterialNavigationIconPosition.Top,
        MaterialShortNavigationArrangement arrangement = MaterialShortNavigationArrangement.EqualWeight,
        string? accessibleName = null) =>
        Reactive.Untracked(() => Build(selectedIndex, onSelected, entries, true, true, iconPosition, arrangement,
            accessibleName));

    private static Node Build(Func<int> selected, Action<int> select, MaterialNavigationEntry[] entries, bool shortBar, bool alwaysLabel,
        MaterialNavigationIconPosition position, MaterialShortNavigationArrangement arrangement, string? name)
    {
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(select);
        ArgumentNullException.ThrowIfNull(entries);
        if (name is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (entries.Length == 0)
        {
            throw new ArgumentException("A navigation bar needs at least one destination.", nameof(entries));
        }
        bool start = shortBar && position == MaterialNavigationIconPosition.Start;
        var group = new MaterialNavigationGroup(horizontal: true);
        var items = new Node[entries.Length];
        for (int i = 0; i < entries.Length; i++)
        {
            MaterialNavigationEntry entry = entries[i] ?? throw new ArgumentException("Destinations cannot be null.", nameof(entries));
            int index = i;
            bool Selected() => selected() == index;
            // Source: NavigationBarItemDefaults.colors and ShortNavigationBarItemDefaults.colors: a disabled destination's
            // icon and label are the unselected roles at DisabledAlpha; its indicator is not dimmed.
            float contentOpacity = entry.IsEnabled ? 1 : MaterialStateLayer.Disabled;
            Node icon = (entry.Icon is { } path ? (Node)Icon(path) : Stack()).Width(24).Height(24)
                .Style(() => MaterialNavigationBarStyles.Icon(Selected(), animated: !shortBar))
                .Opacity(contentOpacity);
            TextNode label = Text(entry.Label).TextStyle(MaterialTypography.LabelMedium).MaxLines(1)
                .Style(() => MaterialNavigationBarStyles.Label(Selected(), start, animated: !shortBar));
            Node indicator = Stack().TestId($"navigation-indicator-{index}").Style(MaterialNavigationBarStyles.Indicator);
            // Source: NavigationBar.kt and NavigationItem.kt, the indicator ripple: a box of the indicator's full size,
            // clipped to its shape, over the icon; ripple() takes no colour, so it resolves LocalContentColor where the
            // box is composed, outside the icon's and the label's own providers: the bar's content colour, onSurface.
            var ripple = new MaterialRipple(MaterialNavigationBarStyles.ContentColor, MaterialCorners.Full);
            var itemNode = new MaterialNavigationBarItemNode(!shortBar, start, alwaysLabel, Selected, indicator, label,
                MaterialNavigationBadge.Attach(icon, entry.Badge));
            Node surface = ripple.Wrap(Stack(), itemNode);
            itemNode.AttachRipple(surface);
            indicator.Opacity(() => itemNode.AlphaValue);
            // Source: NavigationBar.kt, NavigationBarItemLayout: the label's alpha is alphaAnimationProgress unless it
            // always shows.
            if (alwaysLabel)
                label.Opacity(contentOpacity);
            else
                label.Opacity(() => itemNode.AlphaValue * contentOpacity);
            Node item = MaterialNavigationItem.Destination(itemNode,
                new MaterialNavigationItemLook { Ripple = ripple, Surface = surface },
                Selected, () => select(index), () => entry.IsEnabled, entry.Label);
            item.TestId($"navigation-item-{index}");
            items[i] = group.Add(item, Selected, () => entry.IsEnabled);
        }
        bool centered = shortBar && arrangement == MaterialShortNavigationArrangement.Centered;
        return new MaterialNavigationBarLayout(items, tall: !shortBar, centered)
            .Style(MaterialNavigationBarStyles.Container)
            .Role(SemanticRole.Navigation).DefaultName(() => name ?? MaterialText.PrimaryNavigation);
    }
}

using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Creates primary and secondary Material 3 tab rows.</summary>
public static class MaterialTabRow
{
    /// <summary>The height of a tab with a label, an icon or a leading icon: Tab.kt's SmallTabHeight.</summary>
    public const float TabHeight = 48;

    /// <summary>The height of a tab with an icon above its label: Tab.kt's LargeTabHeight.</summary>
    public const float IconAboveTabHeight = 72;

    /// <summary>The padding at each side of a tab's text: Tab.kt's HorizontalTextPadding.</summary>
    public const float HorizontalTextPadding = 16;

    /// <summary>The space at both ends of a scrollable row: TabRowDefaults.ScrollableTabRowEdgeStartPadding.</summary>
    public const float ScrollableEdgePadding = 52;

    /// <summary>The least width of a tab in a scrollable row: TabRowDefaults.ScrollableTabRowMinTabWidth.</summary>
    public const float ScrollableMinTabWidth = 90;

    /// <summary>The indicator's height: PrimaryNavigationTabTokens.ActiveIndicatorHeight, which both indicators use.</summary>
    public const float IndicatorHeight = 3;

    /// <summary>Builds a labeled tab row. Selection is externally owned and updates through <paramref name="onSelected"/>.</summary>
    internal static Node Create(Func<int> selectedIndex, Action<int> onSelected, MaterialTab[] tabs,
        MaterialTabKind kind = MaterialTabKind.Primary, MaterialTabLayout layout = MaterialTabLayout.Fixed,
        string? accessibleName = null, ColorToken? unselectedContentColor = null, Func<Node?>? indicator = null,
        Func<Node?>? divider = null, ColorToken? containerColor = null, ColorToken? contentColor = null)
    {
        ArgumentNullException.ThrowIfNull(selectedIndex);
        ArgumentNullException.ThrowIfNull(onSelected);
        ArgumentNullException.ThrowIfNull(tabs);
        if (accessibleName is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        if (tabs.Length == 0)
            throw new ArgumentException("At least one tab is required.", nameof(tabs));

        // Source: TabRow.kt, TabRowDefaults.primaryContentColor and secondaryContentColor: the row's content colour is
        // PrimaryNavigationTabTokens.ActiveLabelTextColor (Primary) or SecondaryNavigationTabTokens' (OnSurface).
        // Source: Tab.kt, Tab: `selectedContentColor = LocalContentColor.current` and
        // `unselectedContentColor = selectedContentColor`, so a tab built with the defaults has the row's content colour
        // whether it is selected or not. The tokens' inactive colour, OnSurfaceVariant, is what a caller passes.
        ColorToken selectedColor = contentColor ?? (kind == MaterialTabKind.Primary ? MaterialColors.Primary : MaterialColors.OnSurface);
        ColorToken unselectedColor = unselectedContentColor ?? selectedColor;
        Style selectedStyle = MaterialTabRowStyles.Tab(selectedColor, true);
        Style unselectedStyle = MaterialTabRowStyles.Tab(unselectedColor, false);

        Node[] items = new Node[tabs.Length];
        var contents = new MaterialTabContent[tabs.Length];
        bool iconAbove = false;
        for (int i = 0; i < tabs.Length; i++)
        {
            MaterialTab tab = tabs[i] ?? throw new ArgumentException("Tab entries cannot be null.", nameof(tabs));
            ArgumentException.ThrowIfNullOrWhiteSpace(tab.Label);
            int index = i;
            iconAbove |= tab is { Icon: not null, IconAbove: true };
            // Source: Tab.kt, Tab and LeadingIconTab: PrimaryNavigationTabTokens.LabelTextFont (TitleSmall), centred.
            Node text = Text(tab.Label).TextStyle(MaterialTypography.TitleSmall).TextAlign(TextAlignment.Center);
            contents[i] = new MaterialTabContent(text, tab.Icon, tab.IconAbove);
            // Source: Tab.kt, Tab: `ripple(bounded = true, color = selectedContentColor)`, "as we want to show the color
            // before the item is considered selected".
            var ripple = MaterialRipple.WithCorners(selectedColor, new CornerRadii(0));
            Node item = ripple.Wrap(contents[i])
                .Style(() => selectedIndex() == index ? selectedStyle : unselectedStyle)
                .Selectable(() => selectedIndex() == index, () => onSelected(index))
                .Role(SemanticRole.Tab).AccessibleName(tab.Label).Enabled(tab.IsEnabled)
                .OnControlKeyDown(e =>
                {
                    // Ours: Compose's tabs are separate focus stops and an arrow key only moves focus between them. A
                    // tab list here follows the desktop pattern instead: the arrows move focus and selection together,
                    // skip disabled tabs and wrap at the ends.
                    if (e.Kind != KeyEventKind.Down || e.Handled || !tab.IsEnabled)
                        return;
                    bool rtl = items[index].IsRightToLeft;
                    int step = e.Key.Named switch
                    {
                        NamedKey.ArrowRight => rtl ? -1 : 1,
                        NamedKey.ArrowLeft => rtl ? 1 : -1,
                        _ => 0,
                    };
                    if (step == 0)
                        return;
                    int next = index;
                    for (int n = 0; n < tabs.Length; n++)
                    {
                        next = (next + step + tabs.Length) % tabs.Length;
                        if (!tabs[next].IsEnabled)
                            continue;
                        onSelected(next);
                        items[next].Focus();
                        break;
                    }
                    e.Handled = true;
                }, first: true);
            items[i] = item;
        }

        // Source: TabRow.kt, TabRowImpl: the row is as tall as its tallest tab.
        // Ours: Fuju has no intrinsic measurement, so the row takes the taller of the two heights Tab.kt gives its tabs.
        float height = iconAbove ? IconAboveTabHeight : TabHeight;
        bool scrollable = layout == MaterialTabLayout.Scrollable;
        // Source: TabRow.kt, PrimaryTabRow and its siblings: `divider = { HorizontalDivider() }`, and the caller's
        // `divider` in its place. A builder that returns null leaves the divider out.
        Node? line = divider is null ? MaterialDivider.Horizontal().TestId("material-tab-divider") : divider();
        // Source: TabRow.kt, TabRowDefaults.PrimaryIndicator and SecondaryIndicator: both are
        // PrimaryNavigationTabTokens.ActiveIndicatorHeight (3 dp) tall and ActiveIndicatorColor (Primary); the primary
        // one has ActiveIndicatorShape, RoundedCornerShape(3.dp), and the secondary one is a plain box. The caller's
        // `indicator` takes its place.
        Node? mark = indicator is null ? DefaultIndicator(kind) : indicator();
        MaterialTabRowLayoutNode content = new(selectedIndex, items, contents, kind, scrollable, height,
            scrollable ? null : line, mark, ownIndicator: indicator is not null);
        content.Role(SemanticRole.TabList).DefaultName(() => accessibleName ?? MaterialText.Tabs);
        // Source: TabRow.kt, TabRowDefaults.primaryContainerColor and secondaryContainerColor, Surface.
        ColorToken container = containerColor ?? MaterialColors.Surface;
        if (!scrollable)
            return content.Background(container);

        // Source: TabRow.kt, ScrollableTabRowImpl: a Box with the divider at its bottom and the scrolling row over it.
        ScrollViewNode scroller = ScrollView(content, ScrollAxes.Horizontal).ScrollBars(false).Clip();
        content.Scroller = scroller;
        // Runs after the scroller's own handler, which has by then taken the event if it was the row's.
        scroller.OnScroll(e =>
        {
            if (e.Handled)
                content.StopCentring();
        });
        return new MaterialScrollableTabRowHost(line, scroller).Background(container);
    }

    private static Node DefaultIndicator(MaterialTabKind kind)
    {
        Node indicator = Stack().Background(MaterialColors.Primary).TestId("material-tab-indicator");
        if (kind == MaterialTabKind.Primary)
            indicator.CornerRadius(IndicatorHeight);
        return indicator;
    }
}

using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 top app bar dimensions from AppBarSmall/MediumFlexible/LargeFlexibleTokens in pinned Compose Material3 1.5.0: 64, 112/136 and 120/152 logical pixels, respectively, with/without subtitle.</summary>
public static class MaterialAppBarTokens
{
    /// <summary>Small and collapsed app bar height (AppBarSmallTokens.ContainerHeight).</summary>
    public const float SmallHeight = 64;
    /// <summary>Medium flexible expanded height without subtitle (AppBarMediumFlexibleTokens.ContainerHeight).</summary>
    public const float MediumFlexibleHeight = 112;
    /// <summary>Large flexible expanded height without subtitle (AppBarLargeFlexibleTokens.ContainerHeight).</summary>
    public const float LargeFlexibleHeight = 120;
    /// <summary>Large title inset.</summary>
    public const float LargeTitleInset = 16;
}

/// <summary>Scroll-linked app bar state that a scroll host can bind to with <see cref="Bind(Node)"/>.</summary>
public sealed class MaterialAppBarScrollBehavior
{
    private readonly Signal<float> _collapse = new(0);
    private float _limit = 88;

    internal void SetCollapseDistance(float distance) => _limit = Math.Max(0, distance);
    /// <summary>Gets the collapse fraction from zero (expanded) to one (collapsed).</summary>
    public float CollapseFraction => _limit == 0 ? 0 : _collapse.Value / _limit;
    /// <summary>Gets the current vertical offset, clamped at the collapse distance.</summary>
    public float Offset => _collapse.Value;
    /// <summary>Whether upward content scroll collapses the bar until fully collapsed.</summary>
    public bool ExitUntilCollapsed { get; init; } = true;

    /// <summary>Attaches scroll deltas from a Fuju host node to this bar behavior.</summary>
    public Node Bind(Node host)
    {
        ArgumentNullException.ThrowIfNull(host);
        return host.OnScroll(e =>
        {
            if (ExitUntilCollapsed)
                _collapse.Value = Math.Clamp(_collapse.Value + e.DeltaY, 0, _limit);
        }, first: true);
    }

    internal float Progress(float distance) => Math.Clamp(_collapse.Value / Math.Max(1, distance), 0, 1);
}

/// <summary>Material 3 top app bar factories. Slots are caller-owned Fuju nodes.</summary>
public static class MaterialAppBar
{
    /// <summary>Creates the 64-pixel small app bar with navigation, actions, and a title that an optional search field replaces.</summary>
    public static Node Small(Node title, Node? navigation = null, Node? actions = null, Node? search = null,
        string accessibleName = "App bar") => Build(title, navigation, actions, search, 64, 64, null, accessibleName);

    /// <summary>Creates a medium flexible app bar, collapsing from 112 pixels to the 64-pixel small bar.</summary>
    public static Node MediumFlexible(Node title, Node? navigation = null, Node? actions = null, Node? subtitle = null,
        MaterialAppBarScrollBehavior? scrollBehavior = null, string accessibleName = "App bar") =>
        Build(title, navigation, actions, null, 64, subtitle is null ? 112 : 136, scrollBehavior, accessibleName, subtitle);

    /// <summary>Creates a large flexible app bar, collapsing from 152 pixels to the 64-pixel small bar.</summary>
    public static Node LargeFlexible(Node title, Node? navigation = null, Node? actions = null, Node? subtitle = null,
        MaterialAppBarScrollBehavior? scrollBehavior = null, string accessibleName = "App bar") =>
        Build(title, navigation, actions, null, 64, subtitle is null ? 120 : 152, scrollBehavior, accessibleName, subtitle);

    /// <summary>Creates a compact search app bar with caller-provided search field and optional navigation/actions.</summary>
    public static Node Search(Node searchField, Node? navigation = null, Node? actions = null,
        string accessibleName = "Search app bar") => Build(searchField, navigation, actions, null, 64, 64, null, accessibleName);

    private static Node Build(Node title, Node? navigation, Node? actions, Node? search, float collapsed, float expanded,
        MaterialAppBarScrollBehavior? behavior, string name, Node? subtitle = null)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        behavior?.SetCollapseDistance(expanded - collapsed);
        Node root = expanded == collapsed
            ? Row(navigation ?? Spacer().Width(0), (search ?? title).Grow(), actions ?? Spacer().Width(0))
                .AlignItems(Align.Center).Gap(8).Padding(start: 16, end: 16).MinHeight(collapsed)
            : new FlexibleLayout(title, navigation, actions, subtitle, collapsed, expanded, behavior).Clip();
        return root
            .Background(MaterialColors.Surface).Foreground(MaterialColors.OnSurface)
            .Role(SemanticRole.Toolbar).AccessibleName(name);
    }

    private sealed class FlexibleLayout : Layout
    {
        private readonly float _collapsed, _expanded;
        private readonly MaterialAppBarScrollBehavior? _behavior;
        private readonly bool _hasNavigation, _hasActions;

        internal FlexibleLayout(Node title, Node? navigation, Node? actions, Node? subtitle,
            float collapsed, float expanded, MaterialAppBarScrollBehavior? behavior)
        {
            _collapsed = collapsed;
            _expanded = expanded;
            _behavior = behavior;
            _hasNavigation = navigation is not null;
            _hasActions = actions is not null;
            AddChild(navigation is null ? Spacer().Width(0) : Stack(navigation).AlignItems(Align.Start));
            AddChild(actions is null ? Spacer().Width(0) : Stack(actions).AlignItems(Align.Start));
            AddChild(Stack(title).AlignItems(Align.Start));
            if (subtitle is not null)
                AddChild(subtitle.Visible(() => behavior is null || behavior.CollapseFraction < 1));
            if (behavior is not null)
                Binding<float>.Start(this, () => behavior.CollapseFraction, static (node, _) => ((FlexibleLayout)node).InvalidateLayout());
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            const float inset = MaterialAppBarTokens.LargeTitleInset;
            const float gap = 8;
            float progress = _behavior?.Progress(_expanded - _collapsed) ?? 0;
            float available = Math.Max(0, constraints.MaxWidth - 2 * inset);
            Size navigation = children[0].Measure(new Constraints(0, available, 0, _collapsed));
            float actionLimit = Math.Max(0, available - navigation.Width);
            Size actions = children[1].Measure(new Constraints(0, actionLimit, 0, _collapsed));
            // Reserve the complete leading and trailing slots before measuring the compact title.
            // Measuring against the interpolated edges alone let a long title's intrinsic width
            // protrude back into navigation/actions at intermediate collapse fractions.
            float compactStart = inset + navigation.Width + (_hasNavigation ? gap : 0);
            float compactEnd = inset + actions.Width + (_hasActions ? gap : 0);
            float titleStart = inset + (compactStart - inset) * progress;
            float titleEnd = inset + (compactEnd - inset) * progress;
            float titleLimit = Math.Max(0, constraints.MaxWidth - titleStart - titleEnd);
            float compactTitleLimit = Math.Max(0, constraints.MaxWidth - compactStart - compactEnd);
            titleLimit = Math.Min(titleLimit, compactTitleLimit + (titleLimit - compactTitleLimit) * (1 - progress));
            Size title = children[2].Measure(new Constraints(0, titleLimit, 0, _collapsed));
            Size subtitle = children.Count > 3
                ? children[3].Measure(new Constraints(0, titleLimit, 0, _collapsed))
                : default;
            float h = _expanded - (_expanded - _collapsed) * progress;
            float naturalWidth = Math.Max(title.Width + titleStart + titleEnd, navigation.Width + actions.Width + 2 * inset);
            Size size = constraints.Constrain(new Size(
                constraints.HasBoundedWidth ? constraints.MaxWidth : naturalWidth, h));

            // Compose uses two copies of the title and crossfades them. A single caller-owned Fuju node
            // instead moves between the same two layout regions and remains one accessibility element.
            float compactY = Math.Max(0, (_collapsed - title.Height) / 2);
            float expandedY = Math.Max(_collapsed, _expanded - title.Height - subtitle.Height - inset);
            float titleY = expandedY + (compactY - expandedY) * progress;
            children[0].Place(inset, Math.Max(0, (_collapsed - navigation.Height) / 2));
            children[1].Place(Math.Max(inset, size.Width - inset - actions.Width), Math.Max(0, (_collapsed - actions.Height) / 2));
            children[2].Place(titleStart, titleY);
            if (children.Count > 3)
            {
                // The legacy single-title API has no separate compact/expanded title nodes to
                // crossfade. Keep its subtitle in the expanded row and remove it before that row
                // clips against the collapsing viewport.
                children[3].Place(titleStart, progress < 0.5f ? titleY + title.Height : size.Height);
            }
            return size;
        }
    }
}

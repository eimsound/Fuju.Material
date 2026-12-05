using Fuju.Accessibility;
using Fuju.Animation;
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
    private static readonly Easing TopTitleAlphaEasing = Easing.CubicBezier(0.8f, 0, 0.8f, 0.15f); // Source: pinned AppBar.kt.
    /// <summary>The small bar's height, from AppBar.kt's TopAppBarDefaults.TopAppBarExpandedHeight.</summary>
    public const float CollapsedHeight = 64;

    /// <summary>The bar's own horizontal padding, from AppBar.kt's TopAppBarHorizontalPadding.</summary>
    public const float HorizontalPadding = 4;

    /// <summary>The room a slot keeps beside the centred title: a 48 dp navigation icon plus the title's 16 dp inset.</summary>
    public const float SlotReserve = 56;

    /// <summary>Creates the 64-pixel small app bar with navigation, actions, and a title that an optional search field replaces.</summary>
    public static Node Small(Node title, Node? navigation = null, Node? actions = null, Node? search = null,
        string accessibleName = "App bar") => Build(title, navigation, actions, search, 64, 64, null, accessibleName);

    /// <summary>
    /// Creates the 64-pixel small app bar whose title is centred in the bar, with the navigation icon and the actions
    /// flanking it: AppBar.kt's <c>CenterAlignedTopAppBar</c>. The title keeps its centre wherever the two slots end, and
    /// the slots keep their own heights.
    /// </summary>
    /// <param name="title">The title, centred in the bar.</param>
    /// <param name="navigation">The navigation icon at the bar's start, or <see langword="null"/>.</param>
    /// <param name="actions">The actions at the bar's end, or <see langword="null"/>.</param>
    /// <param name="accessibleName">The toolbar's name.</param>
    public static Node SmallCentered(Node title, Node? navigation = null, Node? actions = null,
        string accessibleName = "App bar")
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        return new CentredLayout(title, navigation, actions).MinHeight(CollapsedHeight)
            .Background(MaterialColors.Surface).Foreground(MaterialColors.OnSurface)
            .Role(SemanticRole.Toolbar).AccessibleName(accessibleName);
    }

    /// <summary>Creates a medium flexible app bar, collapsing from 112 pixels to the 64-pixel small bar.</summary>
    public static Node MediumFlexible(Node title, Node? navigation = null, Node? actions = null, Node? subtitle = null,
        MaterialAppBarScrollBehavior? scrollBehavior = null, string accessibleName = "App bar") =>
        Build(title, navigation, actions, null, 64, subtitle is null ? 112 : 136, scrollBehavior, accessibleName, subtitle);

    /// <summary>Creates a large flexible app bar, collapsing from 152 pixels to the 64-pixel small bar.</summary>
    public static Node LargeFlexible(Node title, Node? navigation = null, Node? actions = null, Node? subtitle = null,
        MaterialAppBarScrollBehavior? scrollBehavior = null, string accessibleName = "App bar") =>
        Build(title, navigation, actions, null, 64, subtitle is null ? 120 : 152, scrollBehavior, accessibleName, subtitle);

    /// <summary>Creates a medium flexible app bar with caller-owned expanded and compact title slots.</summary>
    public static Node MediumFlexibleWithTitles(Node expandedTitle, Node compactTitle, Node? navigation = null,
        Node? actions = null, Node? subtitle = null, MaterialAppBarScrollBehavior? scrollBehavior = null,
        string accessibleName = "App bar") =>
        Build(expandedTitle, navigation, actions, null, 64, subtitle is null ? 112 : 136,
            scrollBehavior, accessibleName, subtitle, compactTitle);

    /// <summary>Creates a large flexible app bar with caller-owned expanded and compact title slots.</summary>
    public static Node LargeFlexibleWithTitles(Node expandedTitle, Node compactTitle, Node? navigation = null,
        Node? actions = null, Node? subtitle = null, MaterialAppBarScrollBehavior? scrollBehavior = null,
        string accessibleName = "App bar") =>
        Build(expandedTitle, navigation, actions, null, 64, subtitle is null ? 120 : 152,
            scrollBehavior, accessibleName, subtitle, compactTitle);

    /// <summary>Creates a compact search app bar with caller-provided search field and optional navigation/actions.</summary>
    public static Node Search(Node searchField, Node? navigation = null, Node? actions = null,
        string accessibleName = "Search app bar") => Build(searchField, navigation, actions, null, 64, 64, null, accessibleName);

    private static Node Build(Node title, Node? navigation, Node? actions, Node? search, float collapsed, float expanded,
        MaterialAppBarScrollBehavior? behavior, string name, Node? subtitle = null, Node? compactTitle = null)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        behavior?.SetCollapseDistance(expanded - collapsed);
        Node root = expanded == collapsed
            ? Row(navigation ?? Spacer().Width(0), (search ?? title).Grow(), actions ?? Spacer().Width(0))
                .AlignItems(Align.Center).Gap(8).Padding(start: 16, end: 16).MinHeight(collapsed)
            : new FlexibleLayout(title, navigation, actions, subtitle, collapsed, expanded, behavior, compactTitle).Clip();
        return root
            .Background(MaterialColors.Surface).Foreground(MaterialColors.OnSurface)
            .Role(SemanticRole.Toolbar).AccessibleName(name);
    }

    /// <summary>
    /// A bar whose title is centred in the whole bar while the two slots sit at its ends, which is what
    /// AppBar.kt's <c>CenterAlignedTopAppBar</c> lays out: the title is centred first and the slots are placed over it, so
    /// a wider navigation icon narrows the title rather than moving it.
    /// </summary>
    private sealed class CentredLayout : Layout
    {
        private const int TitleIndex = 0, NavigationIndex = 1, ActionsIndex = 2;
        private readonly bool _hasNavigation, _hasActions;

        internal CentredLayout(Node title, Node? navigation, Node? actions)
        {
            _hasNavigation = navigation is not null;
            _hasActions = actions is not null;
            AddChild(title);
            AddChild(navigation ?? Spacer());
            AddChild(actions ?? Spacer());
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            float width = constraints.HasBoundedWidth ? constraints.MaxWidth : children[TitleIndex].Measure(constraints).Width;
            float height = constraints.HasBoundedHeight ? constraints.MaxHeight : CollapsedHeight;
            Size size = constraints.Constrain(new Size(width, height));
            children[TitleIndex].Measure(new Constraints(0, Math.Max(0, width - (2 * (HorizontalPadding + SlotReserve))), 0, size.Height));
            Size title = children[TitleIndex].Size;
            children[TitleIndex].Place((size.Width - title.Width) / 2, Math.Max(0, (size.Height - title.Height) / 2));
            if (_hasNavigation)
            {
                children[NavigationIndex].Measure(new Constraints(0, size.Width / 2, 0, size.Height));
                children[NavigationIndex].Place(HorizontalPadding,
                    Math.Max(0, (size.Height - children[NavigationIndex].Size.Height) / 2));
            }

            if (_hasActions)
            {
                children[ActionsIndex].Measure(new Constraints(0, size.Width / 2, 0, size.Height));
                children[ActionsIndex].Place(size.Width - HorizontalPadding - children[ActionsIndex].Size.Width,
                    Math.Max(0, (size.Height - children[ActionsIndex].Size.Height) / 2));
            }

            return size;
        }
    }

    private sealed class FlexibleLayout : Layout
    {
        private readonly float _collapsed, _expanded;
        private readonly MaterialAppBarScrollBehavior? _behavior;
        private readonly bool _hasNavigation, _hasActions;
        private readonly Node? _expandedTitle, _compactTitle;
        private readonly Node? _subtitle;

        internal FlexibleLayout(Node title, Node? navigation, Node? actions, Node? subtitle,
            float collapsed, float expanded, MaterialAppBarScrollBehavior? behavior, Node? compactTitle)
        {
            _collapsed = collapsed;
            _expanded = expanded;
            _behavior = behavior;
            _expandedTitle = title;
            _compactTitle = compactTitle;
            _subtitle = subtitle;
            _hasNavigation = navigation is not null;
            _hasActions = actions is not null;
            AddChild(navigation is null ? Spacer().Width(0) : Stack(navigation).AlignItems(Align.Start));
            AddChild(actions is null ? Spacer().Width(0) : Stack(actions).AlignItems(Align.Start));
            if (compactTitle is null)
                AddChild(Stack(title).AlignItems(Align.Start));
            else
            {
                compactTitle.AccessibilityHidden(true);
                compactTitle.Opacity(() => TopTitleAlphaEasing.Evaluate(_behavior?.CollapseFraction ?? 0));
                title.AccessibilityHidden(false);
                title.Opacity(() => 1 - (_behavior?.CollapseFraction ?? 0));
                subtitle?.Opacity(() => 1 - (_behavior?.CollapseFraction ?? 0));
                AddChild(Stack(compactTitle).AlignItems(Align.Start));
                AddChild(new ExpandedTitleViewport(title, subtitle, _expanded - _collapsed).Clip()
                    .TestId("appbar-expanded-title-viewport"));
                UpdateTitleSemantics();
            }
            if (subtitle is not null && compactTitle is null)
                AddChild(subtitle.Visible(() => behavior is null || behavior.CollapseFraction < 1));
            if (behavior is not null)
                Binding<float>.Start(this, () => behavior.CollapseFraction, static (node, _) =>
                {
                    var layout = (FlexibleLayout)node;
                    layout.UpdateTitleSemantics();
                    layout.InvalidateLayout();
                });
        }

        private void UpdateTitleSemantics()
        {
            if (_compactTitle is null || _expandedTitle is null) return;
            bool compact = (_behavior?.CollapseFraction ?? 0) >= 0.5f;
            _expandedTitle.AccessibilityHidden(compact);
            _compactTitle.AccessibilityHidden(!compact);
            _subtitle?.AccessibilityHidden(compact);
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
            bool dualTitle = _compactTitle is not null;
            if (dualTitle)
            {
                titleStart = inset;
                titleLimit = available;
                compactTitleLimit = Math.Max(0, constraints.MaxWidth - compactStart - compactEnd);
            }
            else
                titleLimit = Math.Min(titleLimit, compactTitleLimit + (titleLimit - compactTitleLimit) * (1 - progress));
            int titleIndex = dualTitle ? 2 : 2;
            int lowerIndex = 3;
            int subtitleIndex = 3;
            Size title = dualTitle
                ? children[titleIndex].Measure(new Constraints(0, compactTitleLimit, 0, _collapsed))
                : children[titleIndex].Measure(new Constraints(0, titleLimit, 0, _collapsed));
            Size subtitle = !dualTitle && children.Count > subtitleIndex
                ? children[subtitleIndex].Measure(new Constraints(0, titleLimit, 0, _collapsed))
                : default;
            float h = _expanded - (_expanded - _collapsed) * progress;
            float naturalWidth = Math.Max(title.Width + titleStart + titleEnd, navigation.Width + actions.Width + 2 * inset);
            Size size = constraints.Constrain(new Size(
                constraints.HasBoundedWidth ? constraints.MaxWidth : naturalWidth, h));

            // Compose uses two copies of the title and crossfades them. A single caller-owned Fuju node
            // instead moves between the same two layout regions and remains one accessibility element.
            float compactY = Math.Max(0, (_collapsed - title.Height) / 2);
            float expandedY = Math.Max(_collapsed, _expanded - title.Height - subtitle.Height - inset);
            float titleY = dualTitle ? expandedY : expandedY + (compactY - expandedY) * progress;
            children[0].Place(inset, Math.Max(0, (_collapsed - navigation.Height) / 2));
            children[1].Place(Math.Max(inset, size.Width - inset - actions.Width), Math.Max(0, (_collapsed - actions.Height) / 2));
            if (dualTitle)
            {
                float compactTitleY = Math.Max(0, (_collapsed - title.Height) / 2);
                children[2].Place(compactStart, compactTitleY);
                float lowerHeight = _expanded - _collapsed - ((_expanded - _collapsed) * progress);
                children[lowerIndex].Measure(Constraints.Tight(new Size(titleLimit, lowerHeight)));
                children[lowerIndex].Place(inset, _collapsed);
            }
            else
            {
                children[2].Place(titleStart, titleY);
                if (children.Count > subtitleIndex)
                    children[subtitleIndex].Place(titleStart, progress < 0.5f ? titleY + title.Height : size.Height);
            }
            return size;
        }
    }

    private sealed class ExpandedTitleViewport : Layout
    {
        private readonly float _fullHeight;

        internal ExpandedTitleViewport(Node title, Node? subtitle, float fullHeight)
        {
            _fullHeight = fullHeight;
            AddChild(title);
            if (subtitle is not null) AddChild(subtitle);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size titleSize = children[0].Measure(new Constraints(0, constraints.MaxWidth, 0, _fullHeight));
            Size subtitleSize = children.Count > 1
                ? children[1].Measure(new Constraints(0, constraints.MaxWidth, 0, _fullHeight))
                : default;
            float viewportHeight = MathF.Min(_fullHeight, constraints.MaxHeight);
            Size result = constraints.Constrain(new Size(constraints.MaxWidth, viewportHeight));
            // Match TopAppBarLayout's bottom arrangement. Its subtitle participates in the same
            // alpha/layout column, and Compose only applies bottom padding to the title baseline.
            float y = viewportHeight - titleSize.Height - subtitleSize.Height;
            children[0].Place(0, y);
            if (children.Count > 1) children[1].Place(0, y + titleSize.Height);
            return result;
        }
    }
}

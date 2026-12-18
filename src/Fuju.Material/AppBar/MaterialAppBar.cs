using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 top app bar factories. Slots are caller-owned Fuju nodes.</summary>
public static class MaterialAppBar
{
    private static readonly Easing TopTitleAlphaEasing = Easing.CubicBezier(0.8f, 0, 0.8f, 0.15f); // Source: AppBar.kt, TopTitleAlphaEasing.
    // Source: AppBar.kt, TopAppBarColors.containerColor: FastOutLinearInEasing, which Easing.kt defines as
    // CubicBezierEasing(0.4f, 0.0f, 1.0f, 1.0f).
    private static readonly Easing ContainerColorEasing = Easing.CubicBezier(0.4f, 0, 1, 1);

    /// <summary>The small bar's height, from AppBar.kt's TopAppBarDefaults.TopAppBarExpandedHeight.</summary>
    public const float CollapsedHeight = MaterialAppBarTokens.SmallHeight;

    /// <summary>The bar's own horizontal padding, from AppBar.kt's TopAppBarHorizontalPadding.</summary>
    public const float HorizontalPadding = 4;

    /// <summary>
    /// Where a title starts in a bar without a navigation icon, before its own <see cref="HorizontalPadding"/>:
    /// AppBar.kt's TopAppBarTitleInset, 16 dp less the bar's padding.
    /// </summary>
    public const float TitleInset = 16 - HorizontalPadding;

    /// <summary>The expanded title's baseline above the bar's bottom edge in a medium bar: AppBar.kt's MediumTitleBottomPadding.</summary>
    public const float MediumTitleBottomPadding = 24;

    /// <summary>The expanded title's baseline above the bar's bottom edge in a large bar: AppBar.kt's LargeTitleBottomPadding.</summary>
    public const float LargeTitleBottomPadding = 28;

    // Ours: how far the pointer moves before a press on the bar becomes a drag of the bar, so that a press on one of its
    // buttons stays a click. Compose's draggable waits for the platform's touch slop, which Fuju does not expose.
    private const float DragThreshold = 8;

    /// <summary>
    /// Creates the 64-pixel small app bar, AppBar.kt's <c>TopAppBar</c>: a navigation icon, a title an optional search
    /// field replaces, an optional subtitle under it, and the actions.
    /// </summary>
    internal static Node Small(Node title, Node? navigation = null, Node? actions = null, Node? search = null,
        string? accessibleName = null, Node? subtitle = null, MaterialAppBarScrollBehavior? scrollBehavior = null) =>
        SingleRow(title, navigation, actions, search, subtitle, scrollBehavior, accessibleName, centred: false);

    /// <summary>
    /// Creates the 64-pixel small app bar whose title is centred in the bar, AppBar.kt's <c>CenterAlignedTopAppBar</c>.
    /// The title is centred on the whole bar and then moved clear of the navigation icon or the actions where it would
    /// reach under them.
    /// </summary>
    /// <param name="title">The title.</param>
    /// <param name="navigation">The navigation icon at the bar's start, or <see langword="null"/>.</param>
    /// <param name="actions">The actions at the bar's end, or <see langword="null"/>.</param>
    /// <param name="accessibleName">The toolbar's name.</param>
    /// <param name="subtitle">A subtitle under the title, or <see langword="null"/>.</param>
    /// <param name="scrollBehavior">What the bar does while the content scrolls, or <see langword="null"/>.</param>
    internal static Node SmallCentered(Node title, Node? navigation = null, Node? actions = null,
        string? accessibleName = null, Node? subtitle = null, MaterialAppBarScrollBehavior? scrollBehavior = null) =>
        SingleRow(title, navigation, actions, null, subtitle, scrollBehavior, accessibleName, centred: true);

    // Source: AppBar.kt, MediumTopAppBar and LargeTopAppBar compose the title twice, with the fonts in
    // AppBarMediumTokens.TitleFont and AppBarLargeTokens.TitleFont, respectively, and AppBarSmallTokens.TitleFont.
    internal static Node Standard(Func<Node> title, Node? navigation, Node? actions,
        MaterialAppBarScrollBehavior? behavior, string? name, float collapsedHeight, float expandedHeight, bool large)
    {
        ArgumentNullException.ThrowIfNull(title);
        float height = ExpandedHeight(expandedHeight, large ? MaterialAppBarTokens.LargeHeight : MaterialAppBarTokens.MediumHeight);
        var spec = large
            ? new BarSpec(height, LargeTitleBottomPadding, MaterialTypography.HeadlineMedium)
            : new BarSpec(height, MediumTitleBottomPadding, MaterialTypography.HeadlineSmall);
        return TwoRows(title(), title(), navigation, actions, null, null, spec, behavior, name, collapsedHeight);
    }

    // Source: AppBar.kt, TwoRowsTopAppBar uses the medium flexible roles and heights with no bottom padding.
    internal static Node Custom(Node expandedTitle, Node compactTitle, Node? navigation, Node? actions, Node? subtitle,
        Node? compactSubtitle, MaterialAppBarScrollBehavior? behavior, string? name, Align titleAlignment,
        float collapsedHeight, float? expandedHeight)
    {
        BarSpec medium = Medium(subtitle is not null);
        BarSpec spec = medium with
        {
            Expanded = ExpandedHeight(expandedHeight ?? medium.Expanded, medium.Expanded),
            TitleBottomPadding = 0,
        };
        return TwoRows(expandedTitle, compactTitle, navigation, actions, subtitle, compactSubtitle,
            spec, behavior, name, collapsedHeight, titleAlignment);
    }

    private static float ExpandedHeight(float height, float fallback) =>
        float.IsNaN(height) || float.IsPositiveInfinity(height) ? fallback : height;

    /// <summary>Creates a medium flexible app bar, collapsing from 112 pixels (136 with a subtitle) to the 64-pixel small bar.</summary>
    internal static Node MediumFlexible(Node title, Node? navigation = null, Node? actions = null, Node? subtitle = null,
        MaterialAppBarScrollBehavior? scrollBehavior = null, string? accessibleName = null) =>
        Travelling(title, navigation, actions, subtitle, Medium(subtitle is not null), scrollBehavior, accessibleName);

    /// <summary>Creates a large flexible app bar, collapsing from 120 pixels (152 with a subtitle) to the 64-pixel small bar.</summary>
    internal static Node LargeFlexible(Node title, Node? navigation = null, Node? actions = null, Node? subtitle = null,
        MaterialAppBarScrollBehavior? scrollBehavior = null, string? accessibleName = null) =>
        Travelling(title, navigation, actions, subtitle, Large(subtitle is not null), scrollBehavior, accessibleName);

    /// <summary>Creates a medium flexible app bar with caller-owned expanded and compact title slots.</summary>
    internal static Node MediumFlexibleWithTitles(Node expandedTitle, Node compactTitle, Node? navigation = null,
        Node? actions = null, Node? subtitle = null, MaterialAppBarScrollBehavior? scrollBehavior = null,
        string? accessibleName = null, Node? compactSubtitle = null) =>
        TwoRows(expandedTitle, compactTitle, navigation, actions, subtitle, compactSubtitle, Medium(subtitle is not null),
            scrollBehavior, accessibleName);

    /// <summary>Creates a large flexible app bar with caller-owned expanded and compact title slots.</summary>
    internal static Node LargeFlexibleWithTitles(Node expandedTitle, Node compactTitle, Node? navigation = null,
        Node? actions = null, Node? subtitle = null, MaterialAppBarScrollBehavior? scrollBehavior = null,
        string? accessibleName = null, Node? compactSubtitle = null) =>
        TwoRows(expandedTitle, compactTitle, navigation, actions, subtitle, compactSubtitle, Large(subtitle is not null),
            scrollBehavior, accessibleName);

    /// <summary>Creates a search app bar, SearchBar.kt's <c>AppBarWithSearch</c>: a search bar between an optional navigation icon and actions.</summary>
    internal static Node Search(Node searchField, Node? navigation = null, Node? actions = null,
        string? accessibleName = null, MaterialAppBarScrollBehavior? scrollBehavior = null)
    {
        ArgumentNullException.ThrowIfNull(searchField);
        if (accessibleName is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        // Source: SearchBar.kt, AppBarWithSearchImpl: a Row, centred vertically and padded by
        // SearchBarDefaults.AppBarContentPadding (zero), of the navigation icon 4 dp from the start
        // (AppBarWithSearchHorizontalPadding) under AppBarTokens.LeadingIconColor, a Box with weight 1 around the search
        // bar, and the actions 4 dp from the end under AppBarTokens.TrailingIconColor. The row has no height of its
        // own: it is as tall as its tallest slot, 64 with a 56 dp search bar.
        var slots = new List<Node>(3);
        if (navigation is not null)
            slots.Add(Stack(navigation).Padding(start: HorizontalPadding).Foreground(MaterialColors.OnSurface));
        // Ours: the caller owns the field. Supply the overlap to just this slot, including a
        // Material search bar wrapped in a layout, without changing other fields or overlay surfaces.
        slots.Add(new SearchSlot(searchField).Provide(MaterialSearchPill.AppBarScroll, scrollBehavior).Grow());
        if (actions is not null)
            slots.Add(Stack(actions).Padding(end: HorizontalPadding).Foreground(MaterialColors.OnSurfaceVariant));
        Node row = Row([.. slots]).AlignItems(Align.Center);
        Node? scrolled = null;
        if (scrollBehavior is not null)
        {
            // Source: SearchBar.kt, AppBarWithSearchImpl: the container is scrolledAppBarContainerColor
            // (AppBarTokens.OnScrollContainerColor) once overlappedFraction passes 0.01, animated with
            // MotionSchemeKeyTokens.DefaultEffects.
            scrolled = Stack().Background(MaterialColors.SurfaceContainer)
                .Opacity(() => scrollBehavior.IsOverlapped ? 1f : 0f)
                .Transition(StyleProperties.Opacity, MaterialMotion.EffectsDefault);
        }

        return Finish(new BarRoot(scrolled, new SearchRow(row, scrollBehavior)), scrollBehavior, accessibleName, search: true);
    }

    /// <summary>
    /// The search bar's place in a search app bar: the weighted Box of SearchBar.kt's AppBarWithSearchImpl, which pads
    /// the bar 8 dp at its sides (SearchBarAsTopBarPadding) and 4 dp above and below (AppBarWithSearchVerticalPadding),
    /// keeps it between SearchBarMinWidth and SearchBarMaxWidth wide and centres it.
    /// </summary>
    private sealed class SearchSlot : Layout
    {
        private const float Horizontal = 8, Vertical = 4;

        internal SearchSlot(Node searchBar) => AddChild(searchBar);

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            if (children.Count == 0)
                return default;
            // `padding(…).widthIn(min = SearchBarMinWidth, max = SearchBarMaxWidth).align(Alignment.Center)`: the
            // width limits give way to the room there is.
            bool bounded = constraints.HasBoundedWidth;
            float room = bounded ? MathF.Max(0, constraints.MaxWidth - (2 * Horizontal)) : float.PositiveInfinity;
            float min = MathF.Min(MaterialSearchBarDefaults.MinWidth, room);
            float max = MathF.Min(MaterialSearchBarDefaults.MaxWidth, room);
            float maxHeight = MathF.Max(0, constraints.MaxHeight - (2 * Vertical));
            Size bar = children[0].Measure(new Constraints(min, max, 0, maxHeight));
            // The Box has `weight(1f)`, so it takes the room the row gives it.
            float width = bounded ? MathF.Max(constraints.MaxWidth, constraints.MinWidth) : bar.Width + (2 * Horizontal);
            float height = bar.Height + (2 * Vertical);
            children[0].Place((width - bar.Width) / 2, Vertical);
            return new Size(width, height);
        }
    }

    /// <summary>
    /// A search app bar's row under a scroll behaviour: SearchBar.kt's searchBarScrollBehaviorModifier, which makes the
    /// layout as tall as the row less what has scrolled away, moves the row up by as much and clips it.
    /// </summary>
    private sealed class SearchRow : Layout
    {
        private readonly MaterialAppBarScrollBehavior? _behavior;

        internal SearchRow(Node row, MaterialAppBarScrollBehavior? behavior)
        {
            _behavior = behavior;
            AddChild(row);
            ClipsContent = true;
            if (_behavior is { IsPinned: false } moving)
                Binding<float>.Start(this, () => moving.HeightOffset, static (node, _) => ((SearchRow)node).InvalidateLayout());
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            if (children.Count == 0)
                return default;
            Size row = children[0].Measure(new Constraints(constraints.MinWidth, constraints.MaxWidth, 0, float.PositiveInfinity));
            if (_behavior is null)
            {
                children[0].Place(0, 0);
                return row;
            }

            // Source: SearchBar.kt, EnterAlwaysSearchBarScrollBehavior.searchBarScrollBehaviorModifier:
            // `scrollOffsetLimit = -size.height`, `scrolledHeight = (placeable.height + scrollOffset).coerceAtLeast(0)`
            // and `placeable.placeWithLayer(0, scrollOffset)`.
            _behavior.SetHeightOffsetLimit(-row.Height);
            float offset = _behavior.IsPinned ? 0 : _behavior.HeightOffset;
            children[0].Place(0, offset);
            return new Size(row.Width, MathF.Max(0, row.Height + offset));
        }
    }

    // Source: AppBar.kt, MediumFlexibleTopAppBar and LargeFlexibleTopAppBar: the title and subtitle fonts are
    // AppBarMediumFlexibleTokens' and AppBarLargeFlexibleTokens', the heights TopAppBarDefaults' (112/136 and 120/152).
    private static BarSpec Medium(bool subtitle) => new(subtitle ? 136 : MaterialAppBarTokens.MediumFlexibleHeight,
        MediumTitleBottomPadding, MaterialTypography.HeadlineMedium, MaterialTypography.LabelLarge);

    private static BarSpec Large(bool subtitle) => new(subtitle ? 152 : MaterialAppBarTokens.LargeFlexibleHeight,
        LargeTitleBottomPadding, MaterialTypography.DisplaySmall, MaterialTypography.TitleMedium);

    private readonly struct BarSpec(float expanded, float titleBottomPadding, TextStyleToken title,
        TextStyleToken subtitle = default)
    {
        internal float Expanded { get; init; } = expanded;
        internal float TitleBottomPadding { get; init; } = titleBottomPadding;
        internal TextStyleToken Title { get; } = title;
        internal TextStyleToken Subtitle { get; } = subtitle;
    }

    // Source: AppBar.kt, TopAppBarLayout: each slot is composed under its own content colour, which
    // TopAppBarDefaults.topAppBarColors takes from AppBarTokens: LeadingIconColor and TitleColor are OnSurface,
    // TrailingIconColor and SubtitleColor OnSurfaceVariant. The slots carry the bar's 4 dp padding.
    private static Node NavigationBox(Node? navigation) =>
        (navigation is null ? Stack() : Stack(navigation)).Padding(start: HorizontalPadding).Foreground(MaterialColors.OnSurface);

    private static Node ActionsBox(Node? actions) =>
        (actions is null ? Stack() : Stack(actions)).Padding(end: HorizontalPadding).Foreground(MaterialColors.OnSurfaceVariant);

    private static StackLayout TitleSlot(Node title, TextStyleToken style) =>
        Stack(title).TextStyle(style).Foreground(MaterialColors.OnSurface);

    private static Node SubtitleSlot(Node subtitle, TextStyleToken style) =>
        Stack(subtitle).TextStyle(style).Foreground(MaterialColors.OnSurfaceVariant);

    private static Node SingleRow(Node title, Node? navigation, Node? actions, Node? search, Node? subtitle,
        MaterialAppBarScrollBehavior? behavior, string? name, bool centred)
    {
        ArgumentNullException.ThrowIfNull(title);
        if (name is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
        // Source: AppBar.kt, TopAppBar: AppBarSmallTokens.TitleFont (TitleLarge) and SubtitleFont (LabelMedium).
        StackLayout titleSlot = TitleSlot(search ?? title, MaterialTypography.TitleLarge);
        if (search is not null)
            titleSlot.AlignItems(Align.Stretch);
        var titleBox = new TitleBox(titleSlot,
            subtitle is null || search is not null ? null : SubtitleSlot(subtitle, MaterialTypography.LabelMedium),
            centred ? Align.Center : Align.Start, fill: search is not null);
        var row = new SlotRow(NavigationBox(navigation), titleBox, ActionsBox(actions), CollapsedHeight,
            behavior is null ? null : () => behavior.HeightOffset, bottom: false, 0, behavior);
        // Source: AppBar.kt, SingleRowTopAppBar: the layout is clipped to its bounds, so a bar that leaves slides out.
        row.Clip();
        Node? scrolled = null;
        if (behavior is not null)
        {
            // Source: AppBar.kt, SingleRowTopAppBar: the container is the scrolled colour once overlappedFraction passes
            // 0.01, animated with MotionSchemeKeyTokens.DefaultEffects.
            scrolled = Stack().Background(MaterialColors.SurfaceContainer)
                .Opacity(() => behavior.IsOverlapped ? 1f : 0f)
                .Transition(StyleProperties.Opacity, MaterialMotion.EffectsDefault);
        }

        return Finish(new BarRoot(scrolled, row), behavior, name);
    }

    private static Node TwoRows(Node expandedTitle, Node compactTitle, Node? navigation, Node? actions, Node? subtitle,
        Node? compactSubtitle, BarSpec spec, MaterialAppBarScrollBehavior? behavior, string? name,
        float collapsedHeight = CollapsedHeight, Align titleAlignment = Align.Start)
    {
        ArgumentNullException.ThrowIfNull(expandedTitle);
        ArgumentNullException.ThrowIfNull(compactTitle);
        if (name is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
        // Source: AppBar.kt, TwoRowsTopAppBar requires the expanded height to cover the compact row.
        if (float.IsNaN(collapsedHeight) || float.IsPositiveInfinity(collapsedHeight))
            collapsedHeight = CollapsedHeight;
        ArgumentOutOfRangeException.ThrowIfNegative(collapsedHeight);
        if (spec.Expanded < collapsedHeight)
            throw new ArgumentOutOfRangeException("expandedHeight", "The expanded bar must be at least as tall as the compact bar.");
        if (titleAlignment is not (Align.Start or Align.Center or Align.End))
            throw new ArgumentOutOfRangeException(nameof(titleAlignment));
        if (ReferenceEquals(expandedTitle, compactTitle))
            throw new ArgumentException("The two rows need separate title nodes.", nameof(compactTitle));
        behavior?.SetHeightOffsetLimit(collapsedHeight - spec.Expanded);
        Func<float> fraction = behavior is null ? static () => 0f : () => behavior.CollapsedFraction;

        // Source: AppBar.kt, TwoRowsTopAppBar: a Column of two TopAppBarLayouts. The top one is the small bar, with the
        // navigation icon, the actions and the small title, whose alpha is TopTitleAlphaEasing of the collapsed
        // fraction; the bottom one holds the large title, arranged to the bottom, fading out as 1 - fraction, and is
        // the part whose height the scroll takes.
        var topTitle = new TitleBox(TitleSlot(compactTitle, MaterialTypography.TitleLarge),
            compactSubtitle is null ? null : SubtitleSlot(compactSubtitle, MaterialTypography.LabelMedium), titleAlignment);
        topTitle.Opacity(() => TopTitleAlphaEasing.Evaluate(fraction()));
        var bottomTitle = new TitleBox(TitleSlot(expandedTitle, spec.Title),
            subtitle is null ? null : SubtitleSlot(subtitle, spec.Subtitle), titleAlignment);
        bottomTitle.Opacity(() => 1 - fraction());

        var top = new SlotRow(NavigationBox(navigation), topTitle, ActionsBox(actions), collapsedHeight, null,
            bottom: false, 0, null);
        var bottom = new SlotRow(NavigationBox(null), bottomTitle, ActionsBox(null), spec.Expanded - collapsedHeight,
            behavior is null ? null : () => behavior.HeightOffset, bottom: true, spec.TitleBottomPadding,
            behavior);
        top.Clip();
        bottom.Clip().TestId("appbar-expanded-title-viewport");

        // Source: AppBar.kt, TwoRowsTopAppBar: `hideTopRowSemantics = colorTransitionFraction() < 0.5f`, and the bottom
        // row's are hidden when the top row's are not, so one title is read at a time.
        var root = new BarRoot(ScrolledLayer(fraction), top, bottom);
        Binding<bool>.Start(root, () => fraction() < 0.5f, (_, expanded) =>
        {
            topTitle.AccessibilityHidden(expanded);
            bottomTitle.AccessibilityHidden(!expanded);
        });
        return Finish(root, behavior, name);
    }

    private static Node Travelling(Node title, Node? navigation, Node? actions, Node? subtitle, BarSpec spec,
        MaterialAppBarScrollBehavior? behavior, string? name)
    {
        ArgumentNullException.ThrowIfNull(title);
        if (name is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
        behavior?.SetHeightOffsetLimit(CollapsedHeight - spec.Expanded);
        Func<float> fraction = behavior is null ? static () => 0f : () => behavior.CollapsedFraction;

        // Ours: Compose composes the title twice, large in the bottom row and small in the top row, and cross-fades the
        // two. A Fuju node has one parent, so the one title given here travels from the large title's place to the small
        // title's and its type size goes from the expanded role's to TitleLarge's (the subtitle's to LabelMedium's) with
        // the collapsed fraction, both read from the theme the bar is shown in. The two-title factories lay out what
        // Compose does.
        var fonts = new TravellingFonts(spec);
        Node titleSlot = TitleSlot(title, spec.Title)
            .FontSize(() => MaterialMath.Lerp(fonts.Title.Value.Expanded, fonts.Title.Value.Collapsed, fraction()));
        Node? subtitleSlot = subtitle is null
            ? null
            : SubtitleSlot(subtitle, spec.Subtitle)
                .FontSize(() => MaterialMath.Lerp(fonts.Subtitle.Value.Expanded, fonts.Subtitle.Value.Collapsed, fraction()));
        var titleBox = new TitleBox(titleSlot, subtitleSlot, Align.Start);
        var layout = new TravellingLayout(NavigationBox(navigation), ActionsBox(actions), titleBox, spec, behavior, fonts);
        layout.Clip();
        return Finish(new BarRoot(ScrolledLayer(fraction), layout), behavior, name);
    }

    // Source: AppBar.kt, TwoRowsTopAppBar: the container colour is TopAppBarColors.containerColor(collapsedFraction),
    // a lerp from the container colour to the scrolled one along FastOutLinearInEasing.
    // Ours: the scrolled colour is laid over the container at that fraction's opacity, which mixes the two in sRGB
    // where Compose's lerp mixes them in Oklab; the two colours are neighbouring surface tones.
    private static Node ScrolledLayer(Func<float> fraction) =>
        Stack().Background(MaterialColors.SurfaceContainer).Opacity(() => ContainerColorEasing.Evaluate(fraction()));

    private static Node Finish(BarRoot root, MaterialAppBarScrollBehavior? behavior, string? name, bool search = false)
    {
        if (behavior is { IsPinned: false })
        {
            // Source: AppBar.kt, appBarDragModifier: a bar whose behaviour is not pinned is resized by a vertical drag
            // on it and settles when the drag stops.
            root.Draggable(e => behavior.Drag(e, root.WindowHost?.Clock), DragThreshold, axis: Orientation.Vertical);
        }

        // Source: AppBar.kt, TopAppBarDefaults.topAppBarColors: AppBarTokens.ContainerColor is Surface.
        return root.Background(MaterialColors.Surface).Foreground(MaterialColors.OnSurface)
            .Role(SemanticRole.Toolbar).DefaultName(() => name ?? (search ? MaterialText.SearchAppBar : MaterialText.AppBar));
    }

    /// <summary>The bar itself: its rows one under another over the layer that carries the scrolled colour.</summary>
    private sealed class BarRoot : Layout
    {
        private readonly bool _hasLayer;

        internal BarRoot(Node? scrolledLayer, params Node[] rows)
        {
            _hasLayer = scrolledLayer is not null;
            if (scrolledLayer is not null)
                AddChild(scrolledLayer);
            foreach (Node row in rows)
                AddChild(row);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            int first = _hasLayer ? 1 : 0;
            float width = 0, y = 0;
            for (int i = first; i < children.Count; i++)
            {
                Size row = children[i].Measure(new Constraints(constraints.MinWidth, constraints.MaxWidth, 0, float.PositiveInfinity));
                children[i].Place(0, y);
                y += row.Height;
                width = MathF.Max(width, row.Width);
            }

            Size size = constraints.Constrain(new Size(width, y));
            if (_hasLayer)
            {
                children[0].Measure(Constraints.Tight(new Size(size.Width, y)));
                children[0].Place(0, 0);
            }

            return new Size(size.Width, y);
        }
    }

    /// <summary>
    /// A title with an optional subtitle under it, inside the bar's 4 dp horizontal padding: the "title" child of
    /// AppBar.kt's TopAppBarLayout, a Box or a Column.
    /// </summary>
    private sealed class TitleBox : Layout
    {
        private readonly Align _alignment;
        private readonly bool _fill;

        internal TitleBox(Node title, Node? subtitle, Align alignment, bool fill = false)
        {
            _alignment = alignment;
            _fill = fill;
            AddChild(title);
            if (subtitle is not null)
                AddChild(subtitle);
        }

        /// <summary>The last child's baseline from the box's top, or 0 when it has no text: Compose's LastBaseline.</summary>
        // Ours: Fuju reports a child's first line only, so a title that wraps is placed by its first line's baseline
        // where Compose uses its last line's.
        internal float LastBaseline { get; private set; }

        // Source: AppBar.kt, TopAppBarLayout uses the same alignment within the title column and across the row.
        // Fuju mirrors Place in RTL, so the distances here are always measured from the logical start.
        internal float Offset(float free) => _alignment switch
        {
            Align.Center => free / 2,
            Align.End => free,
            _ => 0,
        };

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            const float pad = HorizontalPadding;
            float max = MathF.Max(0, constraints.MaxWidth - (2 * pad));
            bool fill = _fill && constraints.HasBoundedWidth;
            float width = fill ? max : 0, y = 0;
            for (int i = 0; i < children.Count; i++)
            {
                Size child = children[i].Measure(new Constraints(fill ? max : 0, max, 0, float.PositiveInfinity));
                width = MathF.Max(width, child.Width);
            }

            float baseline = 0;
            for (int i = 0; i < children.Count; i++)
            {
                Size child = children[i].Size;
                children[i].Place(pad + Offset(width - child.Width), y);
                TextLine line = children[i].FirstLine;
                baseline = line.IsNone ? 0 : y + line.Baseline;
                y += child.Height;
            }

            LastBaseline = baseline;
            return new Size(width + (2 * pad), y);
        }
    }

    /// <summary>One row of a bar: AppBar.kt's TopAppBarLayout and its TopAppBarMeasurePolicy.</summary>
    private sealed class SlotRow : Layout
    {
        private const int NavigationIndex = 0, TitleIndex = 1, ActionsIndex = 2;
        private readonly TitleBox _title;
        private readonly float _height, _titleBottomPadding;
        private readonly Func<float>? _scrolledOffset;
        private readonly bool _bottom;
        private readonly MaterialAppBarScrollBehavior? _behavior;

        internal SlotRow(Node navigation, TitleBox title, Node actions, float height, Func<float>? scrolledOffset,
            bool bottom, float titleBottomPadding, MaterialAppBarScrollBehavior? behavior)
        {
            _title = title;
            _height = height;
            _scrolledOffset = scrolledOffset;
            _bottom = bottom;
            _titleBottomPadding = titleBottomPadding;
            _behavior = scrolledOffset is null ? null : behavior;
            AddChild(navigation);
            AddChild(title);
            AddChild(actions);
            if (scrolledOffset is not null)
                Binding<float>.Start(this, scrolledOffset, static (node, _) => ((SlotRow)node).InvalidateLayout());
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            // Source: AppBar.kt, TopAppBarMeasurePolicy.measure. The content padding is TopAppBarDefaults.ContentPadding,
            // which is zero.
            bool bounded = constraints.HasBoundedWidth;
            float maxWidth = constraints.MaxWidth;
            var slot = new Constraints(0, maxWidth, 0, constraints.MaxHeight);
            Size navigation = children[NavigationIndex].Measure(slot);
            Size actions = children[ActionsIndex].Measure(slot);
            float start = MathF.Max(TitleInset, navigation.Width);
            float maxTitleWidth = bounded ? MathF.Max(0, maxWidth - start - actions.Width) : float.PositiveInfinity;
            Size title = children[TitleIndex].Measure(new Constraints(0, maxTitleWidth, 0, constraints.MaxHeight));

            float maxLayoutHeight = MathF.Max(_height, title.Height);
            // Source: AppBar.kt, adjustHeightOffsetLimit: the limit is the layout's height before the offset is taken off.
            _behavior?.SetHeightOffsetLimit(-maxLayoutHeight);
            // Ours: Compose leaves the offset out when the height is unbounded; a Fuju column measures its children
            // unbounded, so the offset always applies.
            float layoutHeight = MathF.Max(0, maxLayoutHeight + (_scrolledOffset?.Invoke() ?? 0));
            // Ours: a bar measured without a width limit, which Compose does not allow, is as wide as its slots.
            float width = bounded ? maxWidth : start + title.Width + actions.Width;

            // Source: AppBar.kt, TopAppBarMeasurePolicy.placeTopAppBar.
            children[NavigationIndex].Place(0, (layoutHeight - navigation.Height) / 2);

            float titleX = _title.Offset(width - title.Width);
            if (titleX < start)
                titleX = start;
            else if (titleX + title.Width > width - actions.Width)
                titleX = width - actions.Width - title.Width;

            float titleY;
            if (!_bottom)
                titleY = (layoutHeight - title.Height) / 2;
            else if (_titleBottomPadding == 0)
                titleY = layoutHeight - title.Height;
            else
                titleY = layoutHeight - title.Height - BottomPadding(title.Height, _title.LastBaseline, _titleBottomPadding, maxLayoutHeight);
            children[TitleIndex].Place(titleX, titleY);

            children[ActionsIndex].Place(width - actions.Width, (layoutHeight - actions.Height) / 2);
            return new Size(width, layoutHeight);
        }
    }

    // Source: AppBar.kt, TopAppBarMeasurePolicy.placeTopAppBar, Arrangement.Bottom: the padding is measured from the
    // title's baseline, and gives way when the title would not fit the row.
    private static float BottomPadding(float titleHeight, float baseline, float titleBottomPadding, float maxLayoutHeight)
    {
        float paddingFromBottom = titleBottomPadding - (titleHeight - baseline);
        float heightWithPadding = paddingFromBottom + titleHeight;
        float adjusted = heightWithPadding > maxLayoutHeight
            ? paddingFromBottom - (heightWithPadding - maxLayoutHeight)
            : paddingFromBottom;
        return MathF.Max(0, adjusted);
    }

    /// <summary>A flexible bar with one title, which travels between the large title's place and the small title's.</summary>
    /// <summary>
    /// The sizes the travelling title and subtitle go between, read from the theme the bar is in: four probes, which
    /// draw nothing, carry the expanded and collapsed roles.
    /// </summary>
    private sealed class TravellingFonts
    {
        internal readonly Signal<(float Expanded, float Collapsed)> Title;
        internal readonly Signal<(float Expanded, float Collapsed)> Subtitle;
        internal readonly Node[] Probes;

        internal TravellingFonts(BarSpec spec)
        {
            // Before the first layout: the baseline theme's sizes.
            Title = new((MaterialTheme.Light.Get(spec.Title).Size, MaterialTheme.Light.Get(MaterialTypography.TitleLarge).Size));
            Subtitle = new((MaterialTheme.Light.Get(spec.Subtitle).Size,
                MaterialTheme.Light.Get(MaterialTypography.LabelMedium).Size));
            Probes =
            [
                Probe(spec.Title), Probe(MaterialTypography.TitleLarge),
                Probe(spec.Subtitle), Probe(MaterialTypography.LabelMedium),
            ];
        }

        private static Node Probe(TextStyleToken role) => Stack().TextStyle(role).AccessibilityHidden();

        /// <summary>Reads the four roles again, in the sizes a text node there is given before the system's text scale.</summary>
        internal void Resolve(WindowHost host)
        {
            float scale = host.SystemAppearance.TextScale;
            if (!(scale > 0) || !float.IsFinite(scale))
                scale = 1;
            float Size(int probe) => Probes[probe].ResolveInheritedFont(host.TextSystem).Size / scale;
            Title.Value = (Size(0), Size(1));
            Subtitle.Value = (Size(2), Size(3));
        }
    }

    private sealed class TravellingLayout : Layout
    {
        private const int NavigationIndex = 0, ActionsIndex = 1, TitleIndex = 2, ProbesIndex = 3;
        private readonly TitleBox _title;
        private readonly BarSpec _spec;
        private readonly MaterialAppBarScrollBehavior? _behavior;
        private readonly TravellingFonts _fonts;
        private float _titleHeight, _titleBottomPadding;

        internal TravellingLayout(Node navigation, Node actions, TitleBox title, BarSpec spec,
            MaterialAppBarScrollBehavior? behavior, TravellingFonts fonts)
        {
            _title = title;
            _spec = spec;
            _behavior = behavior;
            _fonts = fonts;
            // Before the first pass: the expanded fonts' line heights and the padding from the bottom edge.
            _titleHeight = spec.Expanded - CollapsedHeight - 8;
            _titleBottomPadding = spec.TitleBottomPadding / 2;
            AddChild(navigation);
            AddChild(actions);
            AddChild(title);
            foreach (Node probe in fonts.Probes)
                AddChild(probe);
            if (behavior is not null)
                Binding<float>.Start(this, () => behavior.HeightOffset, static (node, _) => ((TravellingLayout)node).InvalidateLayout());
        }

        /// <inheritdoc/>
        protected override void OnMount() => ReadFonts();

        /// <inheritdoc/>
        protected override void OnInheritedTextChanged() => ReadFonts();

        private void ReadFonts()
        {
            if (WindowHost is { } host)
                _fonts.Resolve(host);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            const float collapsed = CollapsedHeight;
            float lower = _spec.Expanded - collapsed;
            _behavior?.SetHeightOffsetLimit(-lower);
            float offset = _behavior?.HeightOffset ?? 0;
            float fraction = _behavior?.CollapsedFraction ?? 0;
            bool bounded = constraints.HasBoundedWidth;
            float maxWidth = constraints.MaxWidth;
            float height = collapsed + MathF.Max(0, lower + offset);

            var slot = new Constraints(0, maxWidth, 0, collapsed);
            Size navigation = children[NavigationIndex].Measure(slot);
            Size actions = children[ActionsIndex].Measure(slot);

            // Source: AppBar.kt, TopAppBarMeasurePolicy: the small title starts at max(TopAppBarTitleInset, the
            // navigation icon's width) and ends at the actions; the large title's row has neither, so it starts at the
            // inset and ends at the row's 4 dp padding.
            float compactStart = MathF.Max(TitleInset, navigation.Width);
            float compactEnd = actions.Width;
            const float expandedStart = TitleInset, expandedEnd = HorizontalPadding;

            // Ours: the travelling title has left the large title's column for the small title's by the time it reaches
            // the navigation icon and the actions, so that it never passes under them on its way up: it moves sideways
            // over half the room it has under them when the bar is expanded. That room depends on the title's height,
            // which depends on the width this decides, so the height of the last pass is used.
            float slotsBottom = MathF.Max((collapsed + navigation.Height) / 2, (collapsed + actions.Height) / 2);
            float room = _spec.Expanded - _titleHeight - _titleBottomPadding - slotsBottom;
            float travelled = Math.Clamp(-offset / MathF.Max(1, room / 2), 0, 1);
            float titleStart = expandedStart + ((compactStart - expandedStart) * travelled);
            float titleEnd = expandedEnd + ((compactEnd - expandedEnd) * travelled);
            float maxTitleWidth = bounded ? MathF.Max(0, maxWidth - titleStart - titleEnd) : float.PositiveInfinity;
            Size title = children[TitleIndex].Measure(new Constraints(0, maxTitleWidth, 0, float.PositiveInfinity));
            float width = bounded ? maxWidth : MathF.Max(titleStart + title.Width + titleEnd, compactStart + compactEnd);

            float expandedY = height - title.Height
                - BottomPadding(title.Height, _title.LastBaseline, _spec.TitleBottomPadding, MathF.Max(lower, title.Height));
            float compactY = (collapsed - title.Height) / 2;
            float titleY = expandedY + ((compactY - expandedY) * fraction);
            _titleHeight = title.Height;
            _titleBottomPadding = BottomPadding(title.Height, _title.LastBaseline, _spec.TitleBottomPadding, MathF.Max(lower, title.Height));

            children[NavigationIndex].Place(0, (collapsed - navigation.Height) / 2);
            children[ActionsIndex].Place(width - actions.Width, (collapsed - actions.Height) / 2);
            children[TitleIndex].Place(titleStart, titleY);
            for (int i = ProbesIndex; i < children.Count; i++)
            {
                children[i].Measure(Constraints.Tight(default));
                children[i].Place(0, 0);
            }

            return new Size(width, height);
        }
    }
}

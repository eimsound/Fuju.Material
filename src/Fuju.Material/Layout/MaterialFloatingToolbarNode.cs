using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A floating toolbar with a floating action button after it (below it when vertical), or before it.</summary>
/// <remarks>
/// <para>
/// The node keeps one size whatever its state: the toolbar's full length, the gap and the FAB's smaller size. Collapsing
/// narrows the toolbar toward the FAB until nothing of it is left, and grows the FAB from 56 to 80. A scroll behaviour
/// moves the two inside that size, off the edge of the node's parent. The collapsed
/// toolbar's actions stay in the tree; they are hidden from assistive technology at once and disabled when the toolbar
/// has closed.
/// </para>
/// <para>
/// The state is the caller's: the node shows what the <c>expanded</c> function returns and asks for a change through
/// <c>onExpandedChange</c>, nothing else.
/// </para>
/// </remarks>
public sealed class MaterialFloatingToolbarNode : Layout, IAnimator
{
    private readonly Func<bool> _readExpanded;
    private readonly Action<bool> _changed;
    private readonly bool _vertical, _fabFirst;
    private readonly MaterialFloatingToolbarScrollBehavior? _behavior;
    private readonly ToolbarSurface _surface;
    private readonly Node _strip;
    private readonly Signal<bool> _expanded;
    private readonly Scope _bindingScope;
    private Track _progress;
    private AnimationClock? _clock;
    private AppBarContent? _scrollHost;
    private float _lastScrollOffset, _contentOffset, _threshold;

    internal MaterialFloatingToolbarNode(Func<bool> expanded, Action<bool> changed, Node strip, Node fab, bool vertical,
        MaterialFloatingToolbarLook look)
        : this(expanded, changed, strip, (_, _) => fab, vertical, look)
    {
    }

    /// <summary>Creates the node around a FAB built from the node's own tracked state and its request for a change.</summary>
    internal MaterialFloatingToolbarNode(Func<bool> expanded, Action<bool> changed, Node strip,
        Func<Func<bool>, Action<bool>, Node> fab, bool vertical, MaterialFloatingToolbarLook look, bool fabFirst = false,
        MaterialFloatingToolbarScrollBehavior? scrollBehavior = null)
    {
        _readExpanded = expanded;
        _changed = changed;
        _vertical = vertical;
        _fabFirst = fabFirst;
        _behavior = scrollBehavior;
        // Source: FloatingToolbar.kt, HorizontalFloatingToolbarWithFabLayout: the Layout carries
        // `scrollBehavior?.floatingScrollBehaviorModifier`.
        scrollBehavior?.Attach(this, InvalidateLayout);
        _strip = strip;
        bool initial = expanded();
        _expanded = new Signal<bool>(initial);
        _progress.SnapTo(new Vector4(initial ? 1 : 0, 0, 0, 0));
        _surface = MaterialFloatingToolbar.Colours(new ToolbarSurface(strip, vertical, look.Padding), look);
        _surface.Progress = initial ? 1 : 0;
        Style expandedShadow = MaterialFloatingToolbar.ShadowStyle(look.ExpandedElevation);
        Style collapsedShadow = MaterialFloatingToolbar.ShadowStyle(look.CollapsedElevation);
        _surface.Style(() => _expanded.Value ? expandedShadow : collapsedShadow);
        Toggle = fab(() => _expanded.Value, SetExpanded);
        // Source: FloatingToolbar.kt, HorizontalFloatingToolbarWithFabLayout: the toolbar is the first measurable and the
        // FAB the second, so the FAB is drawn over the toolbar's end while it is larger than 56.
        AddChild(_surface);
        AddChild(Toggle);
        // Source: FloatingToolbar.kt, customToolbarActions: a custom accessibility action expands a collapsed toolbar
        // and collapses an expanded one.
        // Ours: Compose's actions override the caller's state inside the toolbar, which also stays expanded while touch
        // exploration is on. Fuju has no signal that a screen reader is running, so the actions ask the caller for
        // the change as the FAB does, and both are always listed because an action's name cannot follow the state.
        this.AccessibleAction(static () => MaterialText.FloatingToolbarExpand, () => SetExpanded(true));
        this.AccessibleAction(static () => MaterialText.FloatingToolbarCollapse, () => SetExpanded(false));
        ApplyReachability(initial, closed: !initial);
        _bindingScope = new Scope(Scope.Current, this);
        _bindingScope.Run(() => Effect.Start(() =>
        {
            bool value = _readExpanded();
            if (value != _expanded.Peek())
                Apply(value);
        }));
    }

    /// <summary>The floating action button.</summary>
    public Node Toggle { get; }

    /// <summary>The toolbar's container, which carries its role and its accessible name.</summary>
    public Node Toolbar => _surface;

    /// <summary>Whether the toolbar is expanded.</summary>
    public bool IsExpanded => _expanded.Value;

    /// <summary>
    /// Collapses the toolbar when the content of <paramref name="scroller"/> has scrolled 40 toward its end and expands
    /// it when the content has scrolled 40 back, as <c>Modifier.floatingToolbarVerticalNestedScroll</c> does.
    /// </summary>
    /// <remarks>
    /// The toolbar asks for each change through its <c>onExpandedChange</c>; the scrolling container is not touched.
    /// Bind once.
    /// </remarks>
    public void BindScrollHost(Scroller scroller)
    {
        ArgumentNullException.ThrowIfNull(scroller);
        if (_scrollHost is { } bound)
        {
            if (!ReferenceEquals(bound.Scroller, scroller))
                throw new InvalidOperationException("This toolbar is already bound to a scroll host.");
            return;
        }
        var content = new AppBarContent(scroller);
        scroller.NestedScroll(content);
        _scrollHost = content;
        _lastScrollOffset = -content.ContentOffset;
        UpdateThreshold();
        // Ours: keys, the scrollbar and programmatic changes count towards the same
        // expansion threshold as touch, pen and wheel scrolling.
        Binding<float>.Start(this, () => -content.ContentOffset, static (node, offset) => ((MaterialFloatingToolbarNode)node).OnContentScrolled(offset));
    }

    /// <summary>Asks the caller to expand or collapse the toolbar, then shows the state the caller holds.</summary>
    public void SetExpanded(bool expanded)
    {
        if (expanded == _expanded.Peek())
            return;
        _changed(expanded);
        bool value = _readExpanded();
        if (value != _expanded.Peek())
            Apply(value);
    }

    // Source: FloatingToolbar.kt, VerticalNestedScrollExpansionNode.onPostScroll. Compose's delta is negative when the
    // content moves toward its end, which is a growing offset here.
    private void OnContentScrolled(float offset)
    {
        float delta = _lastScrollOffset - offset;
        _lastScrollOffset = offset;
        if (delta == 0)
            return;
        _contentOffset += delta;
        if (delta < 0 && _contentOffset <= _threshold)
        {
            _threshold = _contentOffset + MaterialFloatingToolbar.ScrollDistanceThreshold;
            SetExpanded(false);
        }
        else if (delta > 0 && _contentOffset >= _threshold)
        {
            _threshold = _contentOffset - MaterialFloatingToolbar.ScrollDistanceThreshold;
            SetExpanded(true);
        }
    }

    // Source: FloatingToolbar.kt, VerticalNestedScrollExpansionNode.updateThreshold.
    private void UpdateThreshold() => _threshold = _expanded.Peek()
        ? _contentOffset - MaterialFloatingToolbar.ScrollDistanceThreshold
        : _contentOffset + MaterialFloatingToolbar.ScrollDistanceThreshold;

    private void Apply(bool expanded)
    {
        Node? focused = WindowHost?.FocusedNode;
        _expanded.Value = expanded;
        UpdateThreshold();
        InvalidateSemantics();
        Toggle.InvalidateSemantics();
        float target = expanded ? 1 : 0;
        if (_clock is null || _clock.ReducesMotion)
        {
            _progress.SnapTo(new Vector4(target, 0, 0, 0));
            SetProgress(target);
            ApplyReachability(expanded, closed: !expanded);
        }
        else
        {
            ApplyReachability(expanded, closed: false);
            // Source: FloatingToolbar.kt, FloatingToolbarDefaults.animationSpec: MotionSchemeKeyTokens.FastSpatial.
            _progress.StartSpring(_progress.Value, new Vector4(target, 0, 0, 0), MaterialMotionTokens.SpatialFast.At(this));
            _clock.Add(this);
        }

        // Ours: focus inside a toolbar that collapses moves to the FAB, so that it is not left on a control that can no
        // longer be seen.
        if (!expanded && focused is not null && _surface.IsAncestorOrSelf(focused))
            Toggle.Focus();
    }

    // Ours: Compose leaves a collapsed toolbar's actions focusable and in the semantics tree at zero width. Here they
    // leave the accessibility tree as soon as the toolbar starts to collapse and are disabled once it has closed, so
    // that Tab does not stop on a control nobody can see; they are not disabled sooner because a disabled control
    // would be drawn dimmed while it slides away.
    private void ApplyReachability(bool expanded, bool closed)
    {
        _surface.AccessibilityHidden(!expanded);
        _strip.Enabled(!closed);
    }

    private void SetProgress(float value)
    {
        _surface.Progress = value;
        InvalidateLayout();
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        _clock = WindowHost?.Clock;
        if (_progress.IsActive)
            _clock?.Add(this);
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _clock?.Remove(this);
        _clock = null;
        float target = _expanded.Peek() ? 1 : 0;
        _progress.SnapTo(new Vector4(target, 0, 0, 0));
        _surface.Progress = target;
        ApplyReachability(target > 0, closed: target == 0);
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        if (!_progress.IsActive)
            return false;
        bool active = _progress.Advance(now, reduceMotion);
        SetProgress(_progress.Value.X);
        if (!active && !_expanded.Peek())
            ApplyReachability(expanded: false, closed: true);
        return active;
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        if (children.Count < 2)
            return default;
        LayoutChild toolbar = children[0], fab = children[1];
        float progress = _surface.Progress;
        // Source: FloatingToolbar.kt, HorizontalFloatingToolbarWithFabLayout: `FabSizeRange.lerp(1f - expandedProgress)`,
        // which a spring that overshoots takes a little past either end.
        float fabSize = MathF.Max(0, MaterialFloatingToolbar.ExpandedFabSize
            + ((MaterialFloatingToolbar.CollapsedFabSize - MaterialFloatingToolbar.ExpandedFabSize) * (1 - progress)));
        float reserved = MaterialFloatingToolbar.ToolbarToFabGap + MaterialFloatingToolbar.ExpandedFabSize;
        float maxMain = _vertical ? constraints.MaxHeight : constraints.MaxWidth;
        float maxCross = _vertical ? constraints.MaxWidth : constraints.MaxHeight;
        float minCross = _vertical ? constraints.MinWidth : constraints.MinHeight;
        // Ours: Compose lets the toolbar take the whole of the space offered and the FAB fall outside it. The toolbar
        // here takes what is left beside the FAB, and its content scrolls within that, so the FAB stays in reach.
        float room = MathF.Max(0, maxMain - reserved);
        Size bar = toolbar.Measure(_vertical
            ? new Constraints(0, maxCross, 0, room)
            : new Constraints(0, room, 0, maxCross));
        Size button = fab.Measure(Constraints.Tight(new Size(fabSize, fabSize)));
        float full = _surface.FullLength;
        // Source: the same layout: `width = maxToolbarPlaceableWidth + toolbarToFabGap + FabSizeRange.start` and
        // `height = constraints.minHeight` under `defaultMinSize(minHeight = FabSizeRange.endInclusive)`.
        float main = full + reserved;
        float cross = minCross > 0 ? minCross : MaterialFloatingToolbar.CollapsedFabSize;
        // Ours: content taller than the default keeps its room.
        cross = MathF.Min(MathF.Max(cross, _vertical ? bar.Width : bar.Height), maxCross);
        float barMain = _vertical ? bar.Height : bar.Width;
        float barCross = _vertical ? bar.Width : bar.Height;
        // Source: the same layout: with the FAB at the end (the bottom), `toolbarX = maxToolbarPlaceableWidth -
        // toolbarPlaceable.width` and `fabX = width - fabPlaceable.width`; with it at the start (the top), `fabX = 0`
        // and `toolbarX = width - maxToolbarPlaceableWidth`. Both are centred across.
        float barAt = _fabFirst ? main - full : full - barMain;
        float fabAt = _fabFirst ? 0 : main - fabSize;
        // Source: FloatingToolbar.kt, floatingScrollBehaviorModifier: the whole layout is placed by the offset.
        Point moved = _behavior?.Placement ?? default;
        if (_vertical)
        {
            toolbar.Place(moved.X + ((cross - barCross) / 2), moved.Y + barAt);
            fab.Place(moved.X + ((cross - fabSize) / 2), moved.Y + fabAt);
            return constraints.Constrain(new Size(cross, main));
        }

        toolbar.Place(moved.X + barAt, moved.Y + ((cross - barCross) / 2));
        fab.Place(moved.X + fabAt, moved.Y + ((cross - fabSize) / 2));
        return constraints.Constrain(new Size(main, cross));
    }

    /// <summary>
    /// The toolbar's container: as long as <see cref="Progress"/> of its content's length, with the content at its start
    /// and cut off at its end, and scrolling when there is less room than the content needs.
    /// </summary>
    private sealed class ToolbarSurface : Layout
    {
        private readonly bool _vertical;
        private readonly Insets _padding;
        private float _progress = 1;

        public ToolbarSurface(Node strip, bool vertical, Insets padding)
        {
            _vertical = vertical;
            _padding = padding;
            // Source: FloatingToolbar.kt, HorizontalFloatingToolbarWithFabLayout: the toolbar's Row has
            // `padding(toolbarContentPadding).horizontalScroll(rememberScrollState())` (verticalScroll in the vertical one).
            AddChild(ScrollView(strip, vertical ? ScrollAxes.Vertical : ScrollAxes.Horizontal).ScrollBars(false).Focusable(false));
        }

        /// <summary>The length the toolbar has when fully expanded, from the last pass.</summary>
        public float FullLength { get; private set; }

        public float Progress
        {
            get => _progress;
            set
            {
                if (_progress == value)
                    return;
                _progress = value;
                InvalidateLayout();
            }
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            // Source: the toolbar's `padding(toolbarContentPadding)`, FloatingToolbarDefaults.ContentPadding by default.
            float mainPadding = _vertical ? _padding.Top + _padding.Bottom : _padding.Start + _padding.End;
            float crossPadding = _vertical ? _padding.Start + _padding.End : _padding.Top + _padding.Bottom;
            float maxMain = _vertical ? constraints.MaxHeight : constraints.MaxWidth;
            float maxCross = _vertical ? constraints.MaxWidth : constraints.MaxHeight;
            Size content = default;
            if (children.Count > 0)
            {
                float main = MathF.Max(0, maxMain - mainPadding), across = MathF.Max(0, maxCross - crossPadding);
                content = children[0].Measure(_vertical ? new Constraints(0, across, 0, main) : new Constraints(0, main, 0, across));
            }

            float contentMain = _vertical ? content.Height : content.Width;
            float contentCross = _vertical ? content.Width : content.Height;
            FullLength = MathF.Min(contentMain + mainPadding, maxMain);
            // Source: the same layout: `targetWidth = (maxToolbarPlaceableWidth * expandedProgress).toInt()` coerced to
            // no less than zero, and `minHeight = ContainerSize`.
            float length = Math.Clamp(FullLength * _progress, 0, FullLength);
            float cross = MathF.Min(MathF.Max(MaterialFloatingToolbar.ContainerSize, contentCross + crossPadding), maxCross);
            if (children.Count > 0)
            {
                // The content is centred across the toolbar, within its padding on either side.
                float before = _vertical ? _padding.Start : _padding.Top;
                float at = MathF.Max(before, before + (cross - crossPadding - contentCross) / 2);
                if (_vertical)
                    children[0].Place(at, _padding.Top);
                else
                    children[0].Place(_padding.Start, at);
            }

            return _vertical ? new Size(cross, length) : new Size(length, cross);
        }
    }
}

using System.Numerics;
using Fuju.Animation;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A tab's content, centred in the tab: its text, its text after a leading icon, or its text under an icon.</summary>
internal sealed class MaterialTabContent : Layout
{
    // Source: Tab.kt: TextDistanceFromLeadingIcon, SingleLineTextBaselineWithIcon and IconDistanceFromBaseline (20.sp).
    private const float TextDistanceFromLeadingIcon = 8;
    private const float SingleLineTextBaselineWithIcon = 14;
    private const float IconDistanceFromBaseline = 20;
    private readonly bool _hasIcon, _iconAbove;

    internal MaterialTabContent(Node text, Node? icon, bool iconAbove)
    {
        _hasIcon = icon is not null;
        _iconAbove = _hasIcon && iconAbove;
        if (icon is not null)
            AddChild(icon);
        AddChild(text);
    }

    /// <summary>
    /// The width of what the tab shows, without the padding at its sides: what TabRow.kt takes the tab's intrinsic
    /// width less twice HorizontalTextPadding to be, and sizes a primary indicator to.
    /// </summary>
    internal float ContentWidth { get; private set; }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        const float pad = MaterialTabRow.HorizontalTextPadding;
        bool hasIcon = _hasIcon && children.Count > 1;
        int textIndex = children.Count - 1;
        float maxWidth = constraints.MaxWidth;
        Size icon = hasIcon ? children[0].Measure(new Constraints(0, maxWidth, 0, constraints.MaxHeight)) : default;
        float beside = hasIcon && !_iconAbove ? icon.Width + TextDistanceFromLeadingIcon : 0;
        Size text = children[textIndex].Measure(
            new Constraints(0, MathF.Max(0, maxWidth - (2 * pad) - beside), 0, constraints.MaxHeight));

        if (hasIcon && _iconAbove)
        {
            // Source: Tab.kt, TabBaselineLayout and placeTextAndIcon: the text's baseline is 14 dp above the indicator's
            // top and the icon's bottom 20 sp above the baseline.
            // Ours: a label of two lines, which Compose puts 6 dp above the indicator by its last baseline, is placed
            // by its first line as a single line is: Fuju reports no last baseline.
            float content = MathF.Max(text.Width + (2 * pad), icon.Width);
            float natural = MathF.Max(MaterialTabRow.IconAboveTabHeight, icon.Height + text.Height + IconDistanceFromBaseline);
            Size size = constraints.Constrain(new Size(content, natural));
            TextLine line = children[textIndex].FirstLine;
            float baseline = line.IsNone ? text.Height : line.Baseline;
            float textY = size.Height - baseline - (SingleLineTextBaselineWithIcon + MaterialTabRow.IndicatorHeight);
            children[textIndex].Place((size.Width - text.Width) / 2, textY);
            children[0].Place((size.Width - icon.Width) / 2, textY - (icon.Height + IconDistanceFromBaseline - baseline));
            ContentWidth = MathF.Max(text.Width, icon.Width - (2 * pad));
            return size;
        }

        // Source: Tab.kt, LeadingIconTab: a centred Row of the icon, 8 dp and the text inside 16 dp of padding; and
        // TabBaselineLayout's placeTextOrIcon for a tab of text alone.
        float inner = beside + text.Width;
        float height = MathF.Max(MaterialTabRow.TabHeight, MathF.Max(icon.Height, text.Height));
        Size box = constraints.Constrain(new Size(inner + (2 * pad), height));
        float x = (box.Width - inner) / 2;
        if (hasIcon)
            children[0].Place(x, (box.Height - icon.Height) / 2);
        children[textIndex].Place(x + beside, (box.Height - text.Height) / 2);
        ContentWidth = inner;
        return box;
    }
}

/// <summary>A scrollable tab row's divider with the scrolling row over it, as TabRow.kt's ScrollableTabRowImpl stacks them.</summary>
internal sealed class MaterialScrollableTabRowHost : Layout
{
    internal MaterialScrollableTabRowHost(Node? divider, Node scroller)
    {
        if (divider is not null)
            AddChild(divider);
        AddChild(scroller);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        LayoutChild scroller = children[children.Count - 1];
        Size row = scroller.Measure(new Constraints(constraints.MinWidth, constraints.MaxWidth, 0, constraints.MaxHeight));
        scroller.Place(0, 0);
        if (children.Count > 1)
        {
            Size divider = children[0].Measure(new Constraints(row.Width, row.Width, 0, row.Height));
            children[0].Place(0, row.Height - divider.Height);
        }

        return row;
    }
}

/// <summary>The tabs of a row, its divider and the one indicator they share.</summary>
internal sealed class MaterialTabRowLayoutNode : Layout, IAnimator
{
    private readonly Func<int> _selected;
    private readonly Node[] _tabs;
    private readonly MaterialTabContent[] _contents;
    private readonly MaterialTabKind _kind;
    private readonly bool _scrollable, _hasDivider, _hasIndicator, _ownIndicator;
    private readonly float _height;
    private readonly float[] _starts;
    private readonly float[] _widths;
    private Track _indicatorTrack;
    private Track _scrollTrack;
    private AnimationClock? _clock;
    private bool _hasIndicatorTarget;
    private int _centred = -1;
    private bool _centringPending;
    private float _rowWidth;

    internal MaterialTabRowLayoutNode(Func<int> selected, Node[] tabs, MaterialTabContent[] contents, MaterialTabKind kind,
        bool scrollable, float height, Node? divider, Node? indicator, bool ownIndicator)
    {
        _selected = selected;
        _tabs = tabs;
        _contents = contents;
        _kind = kind;
        _scrollable = scrollable;
        _height = height;
        _hasDivider = divider is not null;
        _hasIndicator = indicator is not null;
        _ownIndicator = ownIndicator;
        _starts = new float[tabs.Length];
        _widths = new float[tabs.Length];
        foreach (Node tab in tabs)
            AddChild(tab);
        if (divider is not null)
            AddChild(divider);
        if (indicator is not null)
            AddChild(indicator);
        Binding<int>.Start(this, selected, static (node, _) => ((MaterialTabRowLayoutNode)node).InvalidateLayout());
    }

    /// <summary>The scroller around a scrollable row.</summary>
    internal Scroller? Scroller { get; set; }

    /// <summary>Stops moving the row to the selected tab: the user scrolled it.</summary>
    internal void StopCentring()
    {
        _scrollTrack.Stop();
        _centringPending = false;
    }

    protected override void OnMount()
    {
        _clock = WindowHost?.Clock;
        if (_centringPending)
            _clock?.Add(this);
    }

    protected override void OnUnmount()
    {
        _clock?.Remove(this);
        _clock = null;
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        int count = _tabs.Length;
        float width;
        float x = 0;
        if (!_scrollable)
        {
            // Source: TabRow.kt, TabRowImpl: every tab is the row's width over the number of tabs.
            // Ours: a row measured without a width limit, which Compose does not allow, gives each tab the scrollable
            // row's least width.
            width = constraints.HasBoundedWidth ? constraints.MaxWidth : MaterialTabRow.ScrollableMinTabWidth * count;
            width = MathF.Max(width, constraints.MinWidth);
            float tabWidth = width / count;
            for (int i = 0; i < count; i++)
            {
                children[i].Measure(new Constraints(tabWidth, tabWidth, _height, _height));
                _starts[i] = x;
                _widths[i] = tabWidth;
                children[i].Place(x, 0);
                x += tabWidth;
            }
        }
        else
        {
            // Source: TabRow.kt, ScrollableTabRowImpl: the edge padding at both ends, and tabs at least minTabWidth wide.
            x = MaterialTabRow.ScrollableEdgePadding;
            for (int i = 0; i < count; i++)
            {
                Size tab = children[i].Measure(
                    new Constraints(MaterialTabRow.ScrollableMinTabWidth, float.PositiveInfinity, _height, _height));
                _starts[i] = x;
                _widths[i] = tab.Width;
                children[i].Place(x, 0);
                x += tab.Width;
            }

            width = MathF.Max(x + MaterialTabRow.ScrollableEdgePadding, constraints.MinWidth);
        }

        _rowWidth = width;
        int next = count;
        if (_hasDivider)
        {
            LayoutChild divider = children[next++];
            Size line = divider.Measure(new Constraints(width, width, 0, _height));
            divider.Place(0, _height - line.Height);
        }

        SetTargetFromSelection();
        if (_hasIndicator)
        {
            // Source: TabRow.kt, TabIndicatorScope.tabIndicatorOffset: the indicator is as wide as the selected tab (its
            // content for a primary row), at the row's bottom; a caller's indicator keeps its own height.
            LayoutChild indicator = children[next];
            float indicatorWidth = MathF.Max(0, _indicatorTrack.Value.Y);
            Size placed = indicator.Measure(_ownIndicator
                ? new Constraints(indicatorWidth, indicatorWidth, 0, _height)
                : new Constraints(indicatorWidth, indicatorWidth, MaterialTabRow.IndicatorHeight, MaterialTabRow.IndicatorHeight));
            indicator.Place(_indicatorTrack.Value.X, _height - placed.Height);
        }

        return new Size(width, _height);
    }

    private void SetTargetFromSelection()
    {
        int index = Math.Clamp(_selected(), 0, _tabs.Length - 1);
        if (_scrollable && index != _centred)
        {
            // Source: TabRow.kt, ScrollableTabData.onLaidOut: the row scrolls to the selected tab whenever it is another
            // one than at the last layout, the first layout included. The scroller's viewport is known once this layout
            // is over, so the scroll starts at the next frame.
            _centred = index;
            _centringPending = true;
            _clock?.Add(this);
        }

        // Source: TabRow.kt, TabRowImpl and ScrollableTabRowImpl: a primary indicator (`matchContentSize = true`) is as
        // wide as the tab's content less twice HorizontalTextPadding, at least 24 dp, centred in the tab; a secondary
        // one is as wide as the tab.
        float width = _kind == MaterialTabKind.Primary
            ? MathF.Min(MathF.Max(_contents[index].ContentWidth, 24), _widths[index])
            : _widths[index];
        var target = new Vector4(_starts[index] + ((_widths[index] - width) / 2), width, 0, 0);
        if (!_hasIndicatorTarget)
        {
            _indicatorTrack.SnapTo(target);
            _hasIndicatorTarget = true;
            return;
        }

        if (target == _indicatorTrack.Target)
            return;
        if (_clock is null || _clock.ReducesMotion)
        {
            _indicatorTrack.SnapTo(target);
            return;
        }

        // Source: TabRow.kt, TabRowImpl: `tabIndicatorAnimationSpec = MotionSchemeKeyTokens.DefaultSpatial`.
        _indicatorTrack.StartSpring(_indicatorTrack.Value, target, MaterialMotionTokens.SpatialDefault.At(this));
        _clock.Add(this);
    }

    private void StartCentring()
    {
        _centringPending = false;
        if (Scroller is not { } scroller || _centred < 0)
            return;
        // Source: TabRow.kt, ScrollableTabData.calculateTabOffset: the tab's centre at the scroller's, as far as the
        // row can scroll.
        float visible = scroller.ViewportSize.Width;
        float available = MathF.Max(0, _rowWidth - visible);
        float offset = Math.Clamp(_starts[_centred] - ((visible / 2) - (_widths[_centred] / 2)), 0, available);
        float current = scroller.ScrollOffset.X;
        if (MathF.Abs(current - offset) < 0.5f)
            return;
        if (_clock is null || _clock.ReducesMotion)
        {
            scroller.ScrollTo(offset, 0);
            return;
        }

        // Source: TabRow.kt, ScrollableTabRowImpl: `scrollAnimationSpec = MotionSchemeKeyTokens.DefaultSpatial`.
        _scrollTrack.StartSpring(new Vector4(current, 0, 0, 0), new Vector4(offset, 0, 0, 0), MaterialMotionTokens.SpatialDefault.At(this));
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        if (_centringPending)
            StartCentring();
        bool scrolling = false;
        if (_scrollTrack.IsActive)
        {
            scrolling = _scrollTrack.Advance(now, reduceMotion);
            Scroller?.ScrollTo(_scrollTrack.Value.X, 0);
        }

        bool moving = false;
        if (_indicatorTrack.IsActive)
        {
            moving = _indicatorTrack.Advance(now, reduceMotion);
            InvalidateLayout();
        }

        return scrolling || moving;
    }
}

using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;


/// <summary>Tab row layout with a single animated indicator shared by every tab.</summary>
internal sealed class MaterialTabRowLayoutNode : Layout, IAnimator
{
    private const float Height = 48;
    private const float ScrollableMinimumWidth = 90;
    private readonly Func<int> _selected;
    private readonly Node[] _tabs;
    private readonly MaterialTabKind _kind;
    private readonly MaterialTabLayout _layout;
    private readonly Node _indicator;
    private readonly float[] _starts;
    private readonly float[] _widths;
    private Track _indicatorTrack;
    private AnimationClock? _clock;
    private bool _hasIndicatorTarget;

    internal MaterialTabRowLayoutNode(Func<int> selected, Node[] tabs, MaterialTabKind kind, MaterialTabLayout layout)
    {
        _selected = selected;
        _tabs = tabs;
        _kind = kind;
        _layout = layout;
        _starts = new float[tabs.Length];
        _widths = new float[tabs.Length];
        _indicatorTrack.SnapTo(new Vector4(0, kind == MaterialTabKind.Primary ? 24 : 0, 0, 0));
        foreach (Node tab in tabs)
            AddChild(tab);
        ColorToken color = kind == MaterialTabKind.Primary ? MaterialColors.Primary : MaterialColors.OnSurfaceVariant;
        _indicator = Stack().Height(kind == MaterialTabKind.Primary ? 3 : 2)
            .Style(MaterialTabRowStyles.Indicator(color, kind == MaterialTabKind.Primary))
            .TestId("material-tab-indicator");
        AddChild(_indicator);
        Binding<int>.Start(this, selected, static (node, index) => ((MaterialTabRowLayoutNode)node).SelectionChanged(index));
    }

    /// <summary>The selected indicator's current local geometry, including intermediate animation frames.</summary>
    public Rect IndicatorBounds => _indicator.Bounds;

    /// <summary>The selected indicator's target local geometry.</summary>
    public Rect IndicatorTargetBounds => new(_indicatorTrack.Target.X, Height - (_kind == MaterialTabKind.Primary ? 3 : 2),
        _indicatorTrack.Target.Y, _kind == MaterialTabKind.Primary ? 3 : 2);

    protected override void OnMount() => _clock = WindowHost?.Clock;

    protected override void OnUnmount()
    {
        _clock?.Remove(this);
        _clock = null;
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width;
        if (_layout == MaterialTabLayout.Fixed)
        {
            width = constraints.HasBoundedWidth ? constraints.MaxWidth : ScrollableMinimumWidth * _tabs.Length;
            width = MathF.Max(width, constraints.MinWidth);
            float tabWidth = width / _tabs.Length;
            for (int i = 0; i < _tabs.Length; i++)
                _widths[i] = tabWidth;
        }
        else
        {
            width = 0;
            for (int i = 0; i < _tabs.Length; i++)
            {
                Size natural = children[i].Measure(new Constraints(ScrollableMinimumWidth, float.PositiveInfinity, Height, Height));
                _widths[i] = natural.Width;
                width += _widths[i];
            }
            width = MathF.Max(width, constraints.MinWidth);
        }

        float x = 0;
        for (int i = 0; i < _tabs.Length; i++)
        {
            _starts[i] = x;
            LayoutChild child = children[i];
            if (_layout == MaterialTabLayout.Fixed)
                child.Measure(new Constraints(_widths[i], _widths[i], Height, Height));
            child.Place(x, 0);
            x += _widths[i];
        }
        LayoutChild indicator = children[_tabs.Length];
        SetTargetFromSelection();
        float indicatorWidth = MathF.Max(0, _indicatorTrack.Value.Y);
        float indicatorX = _indicatorTrack.Value.X;
        float indicatorHeight = _kind == MaterialTabKind.Primary ? 3 : 2;
        indicator.Measure(new Constraints(indicatorWidth, indicatorWidth, indicatorHeight, indicatorHeight));
        indicator.Place(indicatorX, Height - indicatorHeight);
        return constraints.Constrain(new Size(width, Height));
    }

    private void SelectionChanged(int selected) => RefreshSelection();

    internal void RefreshSelection() => InvalidateLayout();

    private void SetTargetFromSelection()
    {
        int index = ClampIndex(_selected(), _tabs.Length);
        float width = _kind == MaterialTabKind.Primary ? MathF.Min(24, _widths[index]) : _widths[index];
        float x = _starts[index] + (_widths[index] - width) / 2;
        Vector4 target = new(x, width, 0, 0);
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
            _clock?.Remove(this);
            _indicatorTrack.SnapTo(target);
            return;
        }
        _indicatorTrack.StartSpring(_indicatorTrack.Value, target, MaterialMotion.SpatialFast);
        _clock.Add(this);
    }

    private static int ClampIndex(int index, int count) => Math.Clamp(index, 0, count - 1);

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        bool running = _indicatorTrack.Advance(now, reduceMotion);
        InvalidateLayout();
        return running;
    }
}

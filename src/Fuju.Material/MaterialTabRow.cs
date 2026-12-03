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

/// <summary>Primary (top-level) or secondary (within-page) Material tab treatment.</summary>
public enum MaterialTabKind : byte
{
    /// <summary>Top-level destination tabs.</summary>
    Primary,
    /// <summary>Tabs within a content area.</summary>
    Secondary
}

/// <summary>Evenly distributed fixed tabs or content-sized horizontally scrollable tabs.</summary>
public enum MaterialTabLayout : byte
{
    /// <summary>Equal-width tabs filling the row.</summary>
    Fixed,
    /// <summary>Content-sized tabs in a horizontal scroll view.</summary>
    Scrollable
}

/// <summary>A caller-defined tab label and optional leading icon/content slot.</summary>
public sealed record MaterialTab(string Label, Node? Icon = null, bool IsEnabled = true);

/// <summary>Creates primary and secondary Material 3 tab rows.</summary>
public static class MaterialTabRow
{
    /// <summary>Builds a labeled tab row. Selection is externally owned and updates through <paramref name="onSelected"/>.</summary>
    public static Node Create(Func<int> selectedIndex, Action<int> onSelected, MaterialTab[] tabs,
        MaterialTabKind kind = MaterialTabKind.Primary, MaterialTabLayout layout = MaterialTabLayout.Fixed,
        string accessibleName = "Tabs")
    {
        ArgumentNullException.ThrowIfNull(selectedIndex);
        ArgumentNullException.ThrowIfNull(onSelected);
        ArgumentNullException.ThrowIfNull(tabs);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        if (tabs.Length == 0)
            throw new ArgumentException("At least one tab is required.", nameof(tabs));

        Node[] items = new Node[tabs.Length];
        MaterialTabRowLayoutNode? row = null;
        for (int i = 0; i < tabs.Length; i++)
        {
            MaterialTab tab = tabs[i] ?? throw new ArgumentException("Tab entries cannot be null.", nameof(tabs));
            ArgumentException.ThrowIfNullOrWhiteSpace(tab.Label);
            int index = i;
            Node label = tab.Icon is null ? Text(tab.Label) : Row(tab.Icon, Text(tab.Label)).AlignItems(Align.Center).Gap(8);
            Node? item = null;
            item = Column(Stack(label).Grow().AlignItems(Align.Center).Padding(start: 12, end: 12))
                .MinHeight(48).AlignItems(Align.Stretch)
                .Foreground(() => selectedIndex() == index
                    ? kind == MaterialTabKind.Primary ? MaterialColors.Primary : MaterialColors.OnSurface
                    : MaterialColors.OnSurfaceVariant)
                .Style(() => MaterialTabRowStyles.Tab(selectedIndex() == index, kind))
                .Selectable(() => selectedIndex() == index, () =>
                {
                    onSelected(index);
                    row?.RefreshSelection();
                    Scroller.BringIntoView(item!);
                })
                .Role(SemanticRole.Tab).AccessibleName(tab.Label).Enabled(tab.IsEnabled)
                .OnControlKeyDown(e =>
                {
                    if (e.Kind != KeyEventKind.Down || e.Handled || !tab.IsEnabled)
                        return;
                    int step = e.Key.Named switch
                    {
                        NamedKey.ArrowRight => item!.IsRightToLeft ? -1 : 1,
                        NamedKey.ArrowLeft => item!.IsRightToLeft ? 1 : -1,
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
                        row?.RefreshSelection();
                        items[next].Focus();
                        Scroller.BringIntoView(items[next]);
                        break;
                    }
                    e.Handled = true;
                }, first: true);
            items[i] = item;
        }

        MaterialTabRowLayoutNode content = new(selectedIndex, items, kind, layout);
        row = content;
        content.Role(SemanticRole.TabList).AccessibleName(accessibleName).Background(MaterialColors.Surface);
        return layout == MaterialTabLayout.Fixed
            ? content
            : ScrollView(content, ScrollAxes.Horizontal).ScrollBars(false).Clip();
    }
}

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

internal static class MaterialTabRowStyles
{
    private static Style? s_primaryTabSelected, s_primaryTabIdle, s_secondaryTabSelected, s_secondaryTabIdle;
    private static Style? s_primaryIndicator, s_secondaryIndicator;
    // Source: ColorLightTokens/ColorDarkTokens.kt Primary and StateTokens.kt hover/pressed alpha.
    private static readonly ColorToken s_primaryHover = ColorToken.Define(Color.Hex(0x6750A4).WithAlpha(MaterialStateLayer.Hover), Color.Hex(0xD0BCFF).WithAlpha(MaterialStateLayer.Hover), HighContrastRole.Transparent);
    // Source: ColorLightTokens/ColorDarkTokens.kt Primary and StateTokens.kt pressed alpha.
    private static readonly ColorToken s_primaryPressed = ColorToken.Define(Color.Hex(0x6750A4).WithAlpha(MaterialStateLayer.Pressed), Color.Hex(0xD0BCFF).WithAlpha(MaterialStateLayer.Pressed), HighContrastRole.Transparent);
    // Source: ColorLightTokens/ColorDarkTokens.kt OnSurfaceVariant and StateTokens.kt hover alpha.
    private static readonly ColorToken s_secondaryHover = ColorToken.Define(Color.Hex(0x49454F).WithAlpha(MaterialStateLayer.Hover), Color.Hex(0xCAC4D0).WithAlpha(MaterialStateLayer.Hover), HighContrastRole.Transparent);
    // Source: ColorLightTokens/ColorDarkTokens.kt OnSurfaceVariant and StateTokens.kt pressed alpha.
    private static readonly ColorToken s_secondaryPressed = ColorToken.Define(Color.Hex(0x49454F).WithAlpha(MaterialStateLayer.Pressed), Color.Hex(0xCAC4D0).WithAlpha(MaterialStateLayer.Pressed), HighContrastRole.Transparent);

    internal static Style Tab(bool selected, MaterialTabKind kind) => kind == MaterialTabKind.Primary
        ? selected ? s_primaryTabSelected ??= BuildTab(s_primaryHover, s_primaryPressed) : s_primaryTabIdle ??= BuildTab(s_secondaryHover, s_secondaryPressed)
        : selected ? s_secondaryTabSelected ??= BuildTab(s_secondaryHover, s_secondaryPressed) : s_secondaryTabIdle ??= BuildTab(s_secondaryHover, s_secondaryPressed);

    internal static Style Indicator(ColorToken color, bool primary) => primary
        ? s_primaryIndicator ??= BuildIndicator(color)
        : s_secondaryIndicator ??= BuildIndicator(color);

    private static Style BuildTab(ColorToken hover, ColorToken pressed)
    {
        var style = new Style().CornerRadius(0).FocusVisible(static s => s.FocusVisual())
            .Transition(StyleProperties.Background, MaterialMotion.EffectsFast)
            .Hover(s => s.Background(hover)).Pressed(s => s.Background(pressed))
            .Disabled(static s => s.Opacity(MaterialStateLayer.Disabled));
        style.Freeze();
        return style;
    }

    private static Style BuildIndicator(ColorToken color)
    {
        var style = new Style().Background(color).CornerRadius(MaterialShapes.Full);
        style.Freeze();
        return style;
    }
}

// Dimensions and roles follow androidx.compose.material3 1.5.0, revision
// 919e948eaa351c590e7e6fc89d4014fad7a6e78c; see NavigationBar.kt, ShortNavigationBar.kt and tokens/NavigationBar*.
using Fuju.Accessibility;
using System.Numerics;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A destination for a Material navigation bar or drawer.</summary>
public sealed class MaterialNavigationEntry
{
    private MaterialNavigationEntry(string label, VectorPath? icon, bool enabled) { Label = label; Icon = icon; IsEnabled = enabled; }
    /// <summary>Visible and accessible destination name.</summary>
    public string Label { get; }
    /// <summary>Optional destination icon.</summary>
    public VectorPath? Icon { get; }
    /// <summary>Whether this destination can be selected.</summary>
    public bool IsEnabled { get; }
    /// <summary>Creates a destination.</summary>
    public static MaterialNavigationEntry Destination(string label, VectorPath? icon = null, bool isEnabled = true)
    { ArgumentException.ThrowIfNullOrWhiteSpace(label); return new(label, icon, isEnabled); }
}

/// <summary>Short navigation bar item icon arrangement.</summary>
public enum MaterialNavigationIconPosition : byte
{
    /// <summary>Place the icon above the label.</summary>
    Top,
    /// <summary>Place the icon at the reading start of the label.</summary>
    Start
}
/// <summary>Short navigation bar destination arrangement.</summary>
public enum MaterialShortNavigationArrangement : byte
{
    /// <summary>Give each destination equal width.</summary>
    EqualWeight,
    /// <summary>Group destinations at the center of the bar.</summary>
    Centered
}

/// <summary>Material 3 navigation bar dimensions, colors and state styles.</summary>
public static class MaterialNavigationBarStyles
{
    /// <summary>Bar container surface role.</summary>
    public static readonly ColorToken ContainerColor = MaterialColors.SurfaceContainer;

    // Source: NavigationBarTokens.ContainerElevation, ElevationTokens.Level2. Ours: Fuju's two soft layers approximate
    // the platform shadow at that elevation, as the cards and buttons do.
    private static readonly Elevation Level2 = new(
        new Shadow(0, 2, new Color(0, 0, 0, 0.30f)),
        new Shadow(2, 6, new Color(0, 0, 0, 0.15f)));

    private static Style? s_container;

    /// <summary>The bar's container: the container role, elevated by Level2.</summary>
    public static Style Container => s_container ??= Freeze(new Style().Background(ContainerColor).Shadow(Level2));
    /// <summary>Selected icon indicator color.</summary>
    public static readonly ColorToken IndicatorColor = MaterialColors.SecondaryContainer;
    /// <summary>Selected icon color.</summary>
    public static readonly ColorToken SelectedColor = MaterialColors.OnSecondaryContainer;
    /// <summary>Unselected icon and label color.</summary>
    public static readonly ColorToken InactiveColor = MaterialColors.OnSurfaceVariant;
    // Source: NavigationBarColorTokens.kt and StateTokens.kt; onSecondaryContainer at 8% hover and 10% press.
    // Source: NavigationBarColorTokens.kt and StateTokens.kt map the active state layer to onSecondaryContainer at 8%.
    /// <summary>Selected destination hover layer.</summary>
    public static readonly ColorToken HoverLayer = ColorToken.Define(Color.Hex(0x4A4458).WithAlpha(MaterialStateLayer.Hover), Color.Hex(0xE8DEF8).WithAlpha(MaterialStateLayer.Hover), HighContrastRole.Transparent);
    // Source: NavigationBarColorTokens.kt and StateTokens.kt map the pressed state layer to onSecondaryContainer at 10%.
    /// <summary>Selected destination pressed layer.</summary>
    public static readonly ColorToken PressedLayer = ColorToken.Define(Color.Hex(0x4A4458).WithAlpha(MaterialStateLayer.Pressed), Color.Hex(0xE8DEF8).WithAlpha(MaterialStateLayer.Pressed), HighContrastRole.Transparent);
    /// <summary>Unselected destination hover layer.</summary>
    // Source: ColorLightTokens.kt and ColorDarkTokens.kt OnSurfaceVariant; StateTokens.kt defines 0.08.
    public static readonly ColorToken InactiveHoverLayer = ColorToken.Define(Color.Hex(0x49454F).WithAlpha(MaterialStateLayer.Hover), Color.Hex(0xCAC4D0).WithAlpha(MaterialStateLayer.Hover), HighContrastRole.Transparent);
    /// <summary>Unselected destination pressed layer.</summary>
    // Source: ColorLightTokens.kt and ColorDarkTokens.kt OnSurfaceVariant; StateTokens.kt defines 0.10.
    public static readonly ColorToken InactivePressedLayer = ColorToken.Define(Color.Hex(0x49454F).WithAlpha(MaterialStateLayer.Pressed), Color.Hex(0xCAC4D0).WithAlpha(MaterialStateLayer.Pressed), HighContrastRole.Transparent);
    private static Style? s_indicator, s_layer, s_inactiveLayer;
    private static Style? s_disabled;
    /// <summary>Full pill active indicator style.</summary>
    public static Style Indicator => s_indicator ??= Freeze(new Style().Background(IndicatorColor).CornerRadius(MaterialShapes.Full)
        .Transition(StyleProperties.Background, MaterialMotion.EffectsDefault));
    /// <summary>Disabled destination opacity.</summary>
    public static Style Disabled => s_disabled ??= Freeze(new Style().Disabled(static s => s.Opacity(MaterialStateLayer.Disabled)));
    /// <summary>Hover and pressed state layer.</summary>
    public static Style StateLayer => s_layer ??= Freeze(new Style().CornerRadius(MaterialShapes.Full)
        .Transition(StyleProperties.Background, MaterialMotion.EffectsDefault)
        .Hover(s => s.Background(HoverLayer)).Pressed(s => s.Background(PressedLayer)));
    /// <summary>Hover and press state layer in selected or unselected content color.</summary>
    public static Style StateLayerFor(bool selected) => selected ? StateLayer : s_inactiveLayer ??= Freeze(new Style().CornerRadius(MaterialShapes.Full)
        .Transition(StyleProperties.Background, MaterialMotion.EffectsDefault)
        .Hover(s => s.Background(InactiveHoverLayer)).Pressed(s => s.Background(InactivePressedLayer)));
    private static Style Freeze(Style s) { s.Freeze(); return s; }
}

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
    public static Node Create(Func<int> selectedIndex, Action<int> onSelected, MaterialNavigationEntry[] entries,
        bool alwaysShowLabel = true, string accessibleName = "Primary navigation") =>
        Reactive.Untracked(() => Build(selectedIndex, onSelected, entries, false, alwaysShowLabel, MaterialNavigationIconPosition.Top, MaterialShortNavigationArrangement.EqualWeight, accessibleName));
    /// <summary>Creates the short bar with top or start-positioned icons and equal-weight or centered arrangement.</summary>
    public static Node CreateShort(Func<int> selectedIndex, Action<int> onSelected, MaterialNavigationEntry[] entries,
        MaterialNavigationIconPosition iconPosition = MaterialNavigationIconPosition.Top,
        MaterialShortNavigationArrangement arrangement = MaterialShortNavigationArrangement.EqualWeight,
        string accessibleName = "Primary navigation") =>
        Reactive.Untracked(() => Build(selectedIndex, onSelected, entries, true, true, iconPosition, arrangement, accessibleName));

    private static Node Build(Func<int> selected, Action<int> select, MaterialNavigationEntry[] entries, bool shortBar, bool alwaysLabel,
        MaterialNavigationIconPosition position, MaterialShortNavigationArrangement arrangement, string name)
    {
        ArgumentNullException.ThrowIfNull(selected); ArgumentNullException.ThrowIfNull(select); ArgumentNullException.ThrowIfNull(entries); ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (entries.Length == 0) throw new ArgumentException("A navigation bar needs at least one destination.", nameof(entries));
        RadioGroup group = RadioGroup.Vertical();
        var motions = new MaterialNavigationBarItemMotion[entries.Length];
        var indicators = new MaterialNavigationBarIndicatorNode[entries.Length];
        MaterialNavigationBarMotionHost? motionHost = null;
        void Select(int index)
        {
            select(index);
            motionHost?.ApplySelection();
        }
        var items = new List<Node>(entries.Length);
        for (int i = 0; i < entries.Length; i++)
        {
            MaterialNavigationEntry entry = entries[i] ?? throw new ArgumentException("Destinations cannot be null.", nameof(entries));
            int index = i;
            Node icon = entry.Icon is { } path ? Icon(path).Width(24).Height(24) : Stack().Width(24).Height(24);
            TextNode label = Text(entry.Label).TextStyle(MaterialTypography.LabelMedium).MaxLines(1)
                .Foreground(() => selected() == index ? MaterialColors.Secondary : MaterialNavigationBarStyles.InactiveColor);
            var motion = motions[index] = new MaterialNavigationBarItemMotion(selected() == index ? 1 : 0);
            float indicatorHeight = position == MaterialNavigationIconPosition.Start ? 40 : 32;
            StackLayout indicator = Stack().Width(56).Height(indicatorHeight).AlignItems(Align.Center);
            indicator.Add(indicators[index] = new MaterialNavigationBarIndicatorNode(motion, indicatorHeight, index));
            // NavigationBar.kt's IndicatorRipple: the indication is clipped to the 56 by 32 indicator, while the whole
            // item stays the click target, so the ripple and the focus ring are the pill rather than the item.
            var ripple = new MaterialRipple(MaterialNavigationBarStyles.SelectedColor, MaterialShapes.Full)
            {
                ContentColorSource = () => selected() == index ? MaterialNavigationBarStyles.SelectedColor : MaterialNavigationBarStyles.InactiveColor,
            };
            Node iconBox = Stack(icon).AlignItems(Align.Center).Width(56).Height(indicatorHeight);
            var shell = Stack();
            Node surface = ripple.Wrap(iconBox, shell);
            indicator.Add(surface);
            if (!alwaysLabel && position == MaterialNavigationIconPosition.Top)
                indicator.Translate(() => new Point(0, 12 * (1 - Math.Clamp(motion.Progress.Value.X, 0, 1))));
            if (alwaysLabel) label.Opacity(1);
            else label.Opacity(() => motion.LabelProgress.Value.X);
            Node content = position == MaterialNavigationIconPosition.Top
                ? Column(indicator, label).AlignItems(Align.Center).Gap(6).Padding(4)
                : Row(indicator, label).AlignItems(Align.Center).Gap(4).Padding(new Insets(8, 12));
            // The item grows to its share of the bar, so its one child is centred in it: an item's icon and label sit in
            // the middle of the item, not at its leading edge.
            shell.AlignItems(Align.Center).Add(content);
            Node item = shell
                .MinHeight(64)
                .Foreground(selected() == index ? MaterialNavigationBarStyles.SelectedColor : MaterialNavigationBarStyles.InactiveColor)
                .Selectable(() => selected() == index, () => Select(index), enterSelects: true).Enabled(entry.IsEnabled)
                .Style(MaterialNavigationBarStyles.Disabled)
                .Role(SemanticRole.Tab).Semantics(s => s.Name(entry.Label));
            var press = new MaterialNavigationBarRipplePress(item, surface, ripple);
            item.OnPointerPressed(press.PointerPressed);
            item.AddInteractionFollower(press);
            item.TestId($"navigation-item-{index}");
            if (!shortBar || arrangement == MaterialShortNavigationArrangement.EqualWeight) item.Grow(1);
            items.Add(group.Add(item, () => selected() == index, () => Select(index), isEnabled: () => entry.IsEnabled));
        }
        float barHeight = shortBar ? MaterialNavigationBar.ContainerHeight : MaterialNavigationBar.TallContainerHeight;
        RowLayout row = Row(items.ToArray()).AlignItems(Align.Center).MinHeight(barHeight)
            .Style(MaterialNavigationBarStyles.Container);
        bool centered = shortBar && arrangement == MaterialShortNavigationArrangement.Centered;
        if (!centered) row.Width(float.PositiveInfinity);
        row.OnControlKeyDown(e =>
        {
            bool left = e.Key == Key.FromNamed(NamedKey.ArrowLeft);
            bool right = e.Key == Key.FromNamed(NamedKey.ArrowRight);
            if ((!left && !right) || entries.Length < 2) return;
            int current = items.FindIndex(n => n.IsFocused);
            if (current < 0) return;
            int direction = left ^ row.IsRightToLeft ? -1 : 1;
            for (int offset = 1; offset <= entries.Length; offset++)
            {
                int next = (current + direction * offset % entries.Length + entries.Length) % entries.Length;
                if (!entries[next].IsEnabled) continue;
                Select(next);
                items[next].Focus();
                e.Handled = true;
                break;
            }
        }, first: true);
        Node bar = centered
            ? Stack(row).AlignItems(Align.Center).Width(float.PositiveInfinity).MinHeight(barHeight)
                .Style(MaterialNavigationBarStyles.Container)
            : row;
        motionHost = new MaterialNavigationBarMotionHost(bar, motions, indicators, selected);
        return motionHost.Role(SemanticRole.Navigation).Semantics(s => s.Name(name));
    }
}

/// <summary>Owns the destination springs so they use the mounted window's animation clock.</summary>
internal sealed class MaterialNavigationBarMotionHost : Layout, IAnimator
{
    private readonly IReadOnlyList<MaterialNavigationBarItemMotion> _motions;
    private readonly IReadOnlyList<MaterialNavigationBarIndicatorNode> _indicators;
    private readonly Func<int> _selected;
    private Scope? _selectionScope;
    private AnimationClock? _clock;
    private bool _hasTarget;

    public MaterialNavigationBarMotionHost(Node content, IReadOnlyList<MaterialNavigationBarItemMotion> motions,
        IReadOnlyList<MaterialNavigationBarIndicatorNode> indicators, Func<int> selected)
    {
        _motions = motions;
        _indicators = indicators;
        _selected = selected;
        AddChild(content);
    }

    protected override void OnMount()
    {
        _clock = WindowHost?.Clock;
        _selectionScope = new Scope(Scope.Current, this);
        _selectionScope.Run(() => Effect.Start(() => ApplySelection()));
        ApplySelection();
    }

    protected override void OnUnmount()
    {
        _selectionScope?.Dispose();
        _selectionScope = null;
        _clock?.Remove(this);
        _clock = null;
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size measured = children[0].Measure(constraints);
        Size size = constraints.Constrain(measured);
        children[0].Measure(Constraints.Tight(size));
        children[0].Place(0, 0);
        return size;
    }

    internal void ApplySelection()
    {
        int index = Math.Clamp(_selected(), 0, _motions.Count - 1);
        bool animate = _hasTarget && _clock is { } clock && !clock.ReducesMotion;
        for (int i = 0; i < _motions.Count; i++)
        {
            MaterialNavigationBarItemMotion motion = _motions[i];
            float target = i == index ? 1 : 0;
            if (MathF.Abs(motion.Progress.Target.X - target) < 0.0001f)
                continue;
            if (animate)
            {
                motion.Progress.StartSpring(motion.Progress.Value, new Vector4(target), MaterialMotion.SpatialFast);
                motion.LabelProgress.StartSpring(motion.LabelProgress.Value, new Vector4(target), MaterialMotion.EffectsDefault);
            }
            else
            {
                motion.Progress.SnapTo(new Vector4(target));
                motion.LabelProgress.SnapTo(new Vector4(target));
            }
        }
        _hasTarget = true;
        if (animate)
            _clock!.Add(this);
        InvalidateMotionLayout();
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        bool running = false;
        foreach (MaterialNavigationBarItemMotion motion in _motions)
        {
            running |= motion.Progress.Advance(now, reduceMotion);
            running |= motion.LabelProgress.Advance(now, reduceMotion);
        }
        InvalidateMotionLayout();
        return running;
    }

    private void InvalidateMotionLayout()
    {
        foreach (MaterialNavigationBarIndicatorNode indicator in _indicators)
            indicator.RefreshLayout();
        InvalidateLayout();
        InvalidatePaint();
    }
}

/// <summary>Drives the indicator's ripple from the item's own press and keyboard state, as the rail does.</summary>
internal sealed class MaterialNavigationBarRipplePress(Node item, Node surface, MaterialRipple ripple) : Node
{
    private Point? _origin;
    private bool _pressed;

    internal void PointerPressed(PointerEventArgs e)
    {
        if (e.Handled || e.Button != PointerButton.Primary)
            return;
        Point origin = e.Position;
        for (Node? current = surface; current is not null && current != item; current = current.Parent)
            origin = new Point(origin.X - current.Bounds.X, origin.Y - current.Bounds.Y);
        _origin = origin;
    }

    protected override void OnStateSourceChanged()
    {
        NodeInteraction state = item.GetInteraction();
        bool pressed = item.IsEffectivelyEnabled && state.IsPressed;
        if (pressed == _pressed)
            return;
        _pressed = pressed;
        if (pressed)
        {
            Point centre = new(surface.Bounds.Width / 2, surface.Bounds.Height / 2);
            ripple.Press(state.IsKeyPressed ? centre : _origin ?? centre);
        }
        else if (item.IsEffectivelyEnabled)
        {
            ripple.Release();
        }
        else
        {
            ripple.Cancel();
        }

        _origin = null;
    }
}

internal sealed class MaterialNavigationBarItemMotion
{
    public MaterialNavigationBarItemMotion(float selected)
    {
        Vector4 initial = new(selected);
        Progress.SnapTo(initial);
        LabelProgress.SnapTo(initial);
    }

    public Track Progress;
    public Track LabelProgress;
}

internal sealed class MaterialNavigationBarIndicatorNode : Layout
{
    private readonly MaterialNavigationBarItemMotion _motion;
    private readonly float _height;

    public MaterialNavigationBarIndicatorNode(MaterialNavigationBarItemMotion motion, float height, int index)
    {
        _motion = motion;
        _height = height;
        Node active = Stack().TestId($"navigation-indicator-{index}").Opacity(() => _motion.LabelProgress.Value.X)
            .Style(MaterialNavigationBarStyles.Indicator);
        AddChild(active);
    }

    public float ProgressValue => _motion.Progress.Value.X;
    public float TargetValue => _motion.Progress.Target.X;

    public void RefreshLayout() => InvalidateLayout();

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(56, _height));
        float width = 56 * Math.Clamp(_motion.Progress.Value.X, 0, 1);
        children[0].Measure(Constraints.Tight(new Size(width, size.Height)));
        children[0].Place((size.Width - width) / 2, 0);
        return size;
    }
}

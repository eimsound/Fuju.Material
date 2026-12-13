using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A caller-controlled expandable FAB menu with staggered enter/exit motion.</summary>
public sealed class MaterialFabMenuNode : Layout, IAnimator
{
    private static readonly TimeSpan MotionDuration = MaterialMotion.Medium1;
    // Ours: a 24 ms fixed delay approximates Compose's stagger spring with Fuju's timed enter/exit API.
    private static readonly TimeSpan Stagger = TimeSpan.FromMilliseconds(24);
    private readonly Signal<bool> _expanded;
    private readonly Func<bool> _readExpanded;
    private readonly Action<bool> _changed;
    private readonly Func<Action, Node>[] _items;
    private readonly VectorPath _openIcon, _closeIcon;
    private readonly string _name;
    private readonly ShowNode _menu;
    private readonly Scope _bindingScope;
    private readonly Signal<float> _checked;
    private Animated<float>? _checkedSpring;
    private Effect? _checkedEffect;
    private float _progress;
    private float _from, _to;
    private TimeSpan _started;
    private bool _startOnNextFrame;
    private AnimationClock? _clock;

    internal MaterialFabMenuNode(Func<bool> expanded, Action<bool> changed, string name, VectorPath openIcon, VectorPath closeIcon, Func<Action, Node>[] items)
    {
        _readExpanded = expanded;
        _expanded = new Signal<bool>(expanded());
        _changed = changed;
        _name = name;
        _openIcon = openIcon;
        _closeIcon = closeIcon;
        _items = items;
        _progress = IsExpanded ? 1 : 0;
        _checked = new Signal<float>(_progress);
        this.Padding(new Insets(16, 0, 16, 0));
        _menu = Show(() => _expanded.Value, CreateMenuContent);
        AddChild(_menu);
        Toggle = CreateToggle();
        AddChild(Toggle);
        this.OnControlKeyDown(OnKeyDown, first: true);
        WireToggle(Toggle);
        _bindingScope = new Scope(Scope.Current, this);
        _bindingScope.Run(() => Effect.Start(() =>
        {
            bool value = _readExpanded();
            if (value != _expanded.Peek())
                ApplyExpandedState(value);
        }));
    }

    /// <summary>The FAB toggle button: one node for the menu's life, which morphs between its two states.</summary>
    public Node Toggle { get; }
    /// <summary>Whether the menu is expanded.</summary>
    public bool IsExpanded => _expanded.Value;
    /// <summary>
    /// Progress of the toggle's morph, zero collapsed and one expanded. It follows a spring, so it passes one
    /// before it settles there.
    /// </summary>
    public float ExpansionProgress => _checked.Value;
    /// <summary>Requests a state change, animating height and item visibility.</summary>
    public void SetExpanded(bool expanded)
    {
        if (!IsEffectivelyEnabled || IsExpanded == expanded)
        {
            return;
        }
        _changed(expanded);
        ApplyExpandedState(expanded);
    }

    private void ApplyExpandedState(bool expanded)
    {
        if (_expanded.Peek() == expanded)
        {
            return;
        }
        Node? focused = WindowHost?.FocusedNode;
        bool returnFocus = !expanded && focused is not null && IsWithinThisMenu(focused);
        _expanded.Value = expanded;
        _from = _progress;
        _to = expanded ? 1 : 0;
        if (WindowHost is { IsShowing: true } host && !host.Clock.ReducesMotion)
        {
            // Clock.Now is the last delivered frame, which can be stale after an idle interval. Start on
            // the first frame requested by Add so a close after a long idle still gets its full duration.
            _startOnNextFrame = true;
            _clock = host.Clock;
            host.Clock.Add(this);
        }
        else
        {
            _startOnNextFrame = false;
            _progress = _to;
            InvalidateMenuLayout();
        }

        // Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButton: checkedProgress is animateFloatAsState
        // on MotionSchemeKeyTokens.FastSpatial.
        float target = expanded ? 1 : 0;
        if (_checkedSpring is { } spring && WindowHost is { IsShowing: true } showing && !showing.Clock.ReducesMotion)
            _ = spring.AnimateTo(target, MaterialMotion.SpatialFast);
        else
        {
            _checkedSpring?.SnapTo(target);
            _checked.Value = target;
        }
        Toggle.InvalidateSemantics();
        if (returnFocus)
            Toggle.Focus();
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        Animated<float> spring = Animated.Create(IsExpanded ? 1f : 0f, WindowHost?.Clock);
        _checkedSpring = spring;
        _checked.Value = spring.Value;
        _checkedEffect = Effect.Start(() => _checked.Value = spring.Value);
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _checkedEffect?.Dispose();
        _checkedEffect = null;
        _checkedSpring?.Stop();
        _checkedSpring = null;
        _checked.Value = IsExpanded ? 1 : 0;
        _bindingScope.Dispose();
        _clock?.Remove(this);
        _clock = null;
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        if (_startOnNextFrame)
        {
            _started = now;
            _startOnNextFrame = false;
        }
        float t = reduceMotion ? 1 : Math.Clamp((float)((now - _started).TotalMilliseconds / MotionDuration.TotalMilliseconds), 0, 1);
        float eased = MaterialMotion.EmphasizedDecelerate.Evaluate(t);
        _progress = _from + (_to - _from) * eased;
        InvalidateMenuLayout();
        if (t < 1)
        {
            return true;
        }
        _progress = _to;
        _clock = null;
        return false;
    }

    private void InvalidateMenuLayout()
    {
        RefreshMenuTree(_menu);
        InvalidateLayout();
    }

    private static void RefreshMenuTree(Node node)
    {
        if (node is ProgressiveMenuItems items)
            items.RefreshLayout();
        ReadOnlySpan<Node> children = node.Children;
        for (int i = 0; i < children.Length; i++)
            RefreshMenuTree(children[i]);
    }

    private Node CreateMenuContent()
    {
        Node[] nodes = new Node[_items.Length];
        TimeSpan enterMotion = MaterialMotion.Short3;
        TimeSpan stagger = TimeSpan.FromTicks(Math.Min(Stagger.Ticks * Math.Max(0, _items.Length - 1), Stagger.Ticks * 6));
        for (int i = 0; i < nodes.Length; i++)
        {
            int reverse = nodes.Length - 1 - i;
            nodes[i] = _items[i](AfterSelection)
                .Enter(s => s.Opacity(0).Translate(0, 10))
                .Exit(s => s.Opacity(0).Translate(0, 10))
                .EnterTiming(StyleProperties.Opacity, new Motion(enterMotion, MaterialMotion.EmphasizedDecelerate), TimeSpan.FromTicks(reverse * Stagger.Ticks))
                .EnterTiming(StyleProperties.Translation, new Motion(enterMotion, MaterialMotion.EmphasizedDecelerate), TimeSpan.FromTicks(reverse * Stagger.Ticks))
                .ExitTiming(StyleProperties.Opacity, new Motion(enterMotion, MaterialMotion.StandardAccelerate), TimeSpan.FromTicks(i * Stagger.Ticks))
                .ExitTiming(StyleProperties.Translation, new Motion(enterMotion, MaterialMotion.StandardAccelerate), TimeSpan.FromTicks(i * Stagger.Ticks));
        }

        return ScrollView(new ProgressiveMenuItems(this, nodes), ScrollAxes.Vertical)
            .ScrollBars(false).Clip()
            .Enter(s => s.Opacity(0)).Exit(s => s.Opacity(0))
            .EnterTiming(StyleProperties.Opacity, new Motion(MaterialMotion.Medium1, MaterialMotion.EmphasizedDecelerate))
            .ExitTiming(StyleProperties.Opacity, new Motion(MaterialMotion.Medium1 + stagger, MaterialMotion.StandardAccelerate));
    }

    private void AfterSelection()
    {
        SetExpanded(false);
        Toggle.Focus();
    }

    /// <summary>The size of the toggle, which ToggleFloatingActionButtonDefaults.containerSize() keeps at both ends.</summary>
    // Source: FloatingActionButtonMenu.kt, FabInitialSize (FabBaselineTokens.ContainerHeight) and FabFinalSize
    // (FabMenuBaselineTokens.CloseButtonContainerHeight), both 56.
    internal const float ToggleSize = 56;

    // Source: FloatingActionButtonMenu.kt, FabInitialCornerRadius (16) and FabFinalCornerRadius (FabFinalSize / 2).
    private static float ToggleCorner(float progress) => MaterialMath.Lerp(16, ToggleSize / 2, progress);

    // Source: FloatingActionButtonMenu.kt, FabInitialIconSize (FabBaselineTokens.IconSize, 24) and FabFinalIconSize
    // (FabMenuBaselineTokens.CloseButtonIconSize, 20).
    private static float ToggleIconSize(float progress) => MaterialMath.Lerp(24, 20, progress);

    private Node CreateToggle()
    {
        Node content = Canvas(PaintToggle).Width(ToggleSize).Height(ToggleSize);
        // Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButton: the indication is ripple(radius, focusRingShape)
        // with no colour, which is the content colour around the button and not the icon's animated tint; its
        // container clips it to the animated shape.
        var ripple = new MaterialRipple(MaterialColors.OnSurface)
        {
            Shape = () => new CornerRadii(ToggleCorner(_checked.Value)),
            ContentColorSource = static () => default,
        };
        Node toggle = ripple.Wrap(content)
            .Style(MaterialFabMenuStyles.Toggle)
            .CornerRadius(() => new CornerRadii(ToggleCorner(_checked.Value)))
            .AccessibleName(_name).Clickable(ToggleState);
        toggle.ClipsContent = true;
        // Ours: Compose's toggleable gives the button a checked state; a button that opens a menu is described here
        // as one, with its expanded state.
        toggle.Semantics(s => s.Role(SemanticRole.Button).Actions(SemanticActions.Click)
            .Expanded(IsExpanded).HasPopup(PopupKind.Menu));
        return toggle;
    }

    private void PaintToggle(CanvasContext canvas)
    {
        float progress = _checked.Value;
        // Ours: the colours are mixed channel by channel and held at the end colours while the spring is past them;
        // Compose's lerp mixes in Oklab.
        float mix = Math.Clamp(progress, 0, 1);
        // Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButtonDefaults.containerColor (primaryContainer to
        // primary), containerCornerRadius and iconColor (onPrimaryContainer to onPrimary).
        Color container = Mix(canvas.Resolve(MaterialColors.PrimaryContainer), canvas.Resolve(MaterialColors.Primary), mix);
        Color tint = Mix(canvas.Resolve(MaterialColors.OnPrimaryContainer), canvas.Resolve(MaterialColors.OnPrimary), mix);
        Size size = canvas.Size;
        canvas.FillRoundedRect(new Rect(0, 0, size.Width, size.Height), new CornerRadii(ToggleCorner(progress)), container);

        // Ours: the icon changes at the middle of the morph, as the sample in Compose's documentation does it;
        // ToggleFloatingActionButton itself takes any content.
        VectorPath icon = progress > 0.5f ? _closeIcon : _openIcon;
        Rect box = icon.ViewBox;
        if (box.Width <= 0 || box.Height <= 0)
            return;
        // Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButtonDefaults.animateIcon: the icon is measured
        // at the animated size, and the button centres it.
        float side = MathF.Max(0, ToggleIconSize(progress));
        float scale = side / MathF.Max(box.Width, box.Height);
        var origin = new Point((size.Width - box.Width * scale) / 2 - box.X * scale,
            (size.Height - box.Height * scale) / 2 - box.Y * scale);
        canvas.FillPath(icon, tint, origin, scale);
    }

    private static Color Mix(Color from, Color to, float amount) => new(
        MaterialMath.Lerp(from.R, to.R, amount), MaterialMath.Lerp(from.G, to.G, amount),
        MaterialMath.Lerp(from.B, to.B, amount), MaterialMath.Lerp(from.A, to.A, amount));

    private void ToggleState()
    {
        SetExpanded(!IsExpanded);
        Toggle.Focus();
    }

    private void WireToggle(Node toggle)
    {
        toggle.OnControlKeyDown(OnKeyDown, first: true);
        toggle.OnFocusChanged(OnToggleFocusChanged);
    }

    private void OnToggleFocusChanged(bool focused)
    {
        if (!focused && IsExpanded && !(WindowHost?.FocusedNode is { } next && IsWithinThisMenu(next)))
            SetExpanded(false);
    }

    private bool IsWithinThisMenu(Node node)
    {
        for (Node? current = node; current is not null; current = current.Parent)
            if (ReferenceEquals(current, this))
            {
                return true;
            }
        return false;
    }

    private void OnKeyDown(KeyEventArgs e)
    {
        if (!e.Handled && e.Key.Named == NamedKey.Escape && IsExpanded)
        {
            SetExpanded(false);
            Toggle.Focus();
            e.Handled = true;
        }
        else if (!e.Handled && IsExpanded && ReferenceEquals(e.Target, Toggle) &&
            (e.Key.Named == NamedKey.ArrowDown || (e.Key.Named == NamedKey.Tab && (e.Modifiers & KeyModifiers.Shift) == 0)) &&
            FocusFirstMenuItem(_menu))
            e.Handled = true;
    }

    private static bool FocusFirstMenuItem(Node node)
    {
        ReadOnlySpan<Node> children = node.Children;
        for (int i = 0; i < children.Length; i++)
        {
            if (FocusFirstMenuItem(children[i]))
                return true;
            if (children[i].IsFocusable && children[i].Focus())
                return true;
        }
        return false;
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        int toggleIndex = -1, menuIndex = -1;
        for (int i = 0; i < children.Count; i++)
        {
            if (ReferenceEquals(children[i].Node, Toggle))
            {
                toggleIndex = i;
            }
            else menuIndex = i;
        }
        if (toggleIndex < 0)
        {
            return default;
        }
        Size fab = children[toggleIndex].Measure(constraints);
        float availableMenuHeight = float.IsPositiveInfinity(constraints.MaxHeight)
            ? float.PositiveInfinity
            : MathF.Max(0, constraints.MaxHeight - fab.Height - 24);
        // A root Column may measure its children with an unbounded height. In that case the viewport still
        // has to fit the window: the node has 16 px outer padding at each end, plus an 8 px gap and 16 px
        // bottom space after the 56 px toggle.
        if (WindowHost is { } host)
        {
            float windowLimit = MathF.Max(0, host.Size.Height - fab.Height - 56);
            availableMenuHeight = MathF.Min(availableMenuHeight, windowLimit);
        }
        Size menu = menuIndex >= 0
            ? children[menuIndex].Measure(new Constraints(constraints.MinWidth, constraints.MaxWidth, 0, availableMenuHeight))
            : default;
        float width = MathF.Max(fab.Width, menu.Width);
        float height = fab.Height + 16 + (menu.Height > 0 ? 8 + menu.Height : 0);
        Size size = constraints.Constrain(new Size(width, height));
        if (menuIndex >= 0)
        {
            children[menuIndex].Place(MathF.Max(0, size.Width - menu.Width), 0);
        }
        children[toggleIndex].Place(MathF.Max(0, size.Width - fab.Width), size.Height - fab.Height - 16);
        return size;
    }

    private sealed class ProgressiveMenuItems : Layout
    {
        private readonly MaterialFabMenuNode _owner;
        private readonly float[] _widths, _heights;
        public ProgressiveMenuItems(MaterialFabMenuNode owner, Node[] items)
        {
            _owner = owner;
            _widths = new float[items.Length];
            _heights = new float[items.Length];
            foreach (Node item in items)
            {
                AddChild(item);
            }
        }

        public void RefreshLayout() => InvalidateLayout();

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            float width = 0, fullHeight = 0;
            for (int i = 0; i < children.Count; i++)
            {
                Size item = children[i].Measure(constraints);
                width = MathF.Max(width, item.Width);
                _widths[i] = item.Width;
                _heights[i] = item.Height;
                fullHeight += _heights[i];
            }
            if (children.Count > 1)
            {
                fullHeight += 4 * (children.Count - 1);
            }
            float visibleHeight = fullHeight * _owner._progress;
            Size size = constraints.Constrain(new Size(width, visibleHeight));
            float y = visibleHeight - fullHeight;
            for (int i = 0; i < children.Count; i++)
            {
                children[i].Place(MathF.Max(0, width - _widths[i]), y);
                y += _heights[i] + 4;
            }
            return size;
        }
    }
}

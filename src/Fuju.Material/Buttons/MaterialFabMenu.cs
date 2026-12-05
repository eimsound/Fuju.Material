using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Builds a Material 3 expressive FAB menu whose action nodes are rebuilt on each expansion.</summary>
/// <remarks>Item sizes and ordering follow Compose Material 3 1.5.0 FloatingActionButtonMenu.kt and FabMenuBaselineTokens at AndroidX revision 919e948eaa351c590e7e6fc89d4014fad7a6e78c. Fuju's Show/Enter/Exit transitions keep exiting nodes painted while removing them from focus, hit testing, and semantics. Outside dismissal observes focus changes from the toggle; Fuju exposes no public window-wide pointer observer or pass-through overlay, so a click on a nonfocusable background cannot dismiss the menu without intercepting that click.</remarks>
public static class MaterialFabMenu
{
    /// <summary>Creates a caller-controlled FAB menu bound to a tracked expanded-state getter.</summary>
    /// <param name="expanded">A getter that reads reactive Fuju state. External changes update the menu without invoking <paramref name="onExpandedChange"/>.</param>
    /// <param name="onExpandedChange">Receives toggle, selection and Escape state changes; write the reactive state read by <paramref name="expanded"/>.</param>
    /// <param name="toggleName">Accessible name of the FAB toggle.</param>
    /// <param name="openIcon">Icon shown while collapsed.</param>
    /// <param name="closeIcon">Icon shown while expanded.</param>
    /// <param name="items">Item factories in top-to-bottom order. Each receives an after-selection callback.</param>
    internal static MaterialFabMenuNode Create(Func<bool> expanded, Action<bool> onExpandedChange,
        string toggleName, VectorPath openIcon, VectorPath closeIcon, params Func<Action, Node>[] items)
    {
        ArgumentNullException.ThrowIfNull(expanded);
        ArgumentNullException.ThrowIfNull(onExpandedChange);
        ArgumentException.ThrowIfNullOrWhiteSpace(toggleName);
        ArgumentNullException.ThrowIfNull(openIcon);
        ArgumentNullException.ThrowIfNull(closeIcon);
        ArgumentNullException.ThrowIfNull(items);
        if (items.Any(static item => item is null)) throw new ArgumentException("Menu item factories cannot contain null.", nameof(items));
        return new MaterialFabMenuNode(expanded, onExpandedChange, toggleName, openIcon, closeIcon, items);
    }

    /// <summary>Creates a labeled pill action that dismisses the menu and returns focus after its callback runs.</summary>
    internal static Func<Action, Node> Item(string label, VectorPath icon, Action onClick)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(onClick);
        return afterSelection =>
        {
            Node contents = Row(Icon(icon).Width(24).Height(24), Text(label).TextStyle(MaterialTypography.TitleMedium))
                .Gap(8).AlignItems(Align.Center).Padding(new Insets(24, 0, 24, 0));
            Action activate = () =>
            {
                try { onClick(); }
                finally { afterSelection(); }
            };
            return new MaterialRipple(MaterialColors.OnPrimaryContainer, MaterialCorners.Full)
                .Wrap(contents).Background(MaterialColors.PrimaryContainer).Foreground(MaterialColors.OnPrimaryContainer)
                .Style(MaterialFabMenuStyles.Item)
                .MinWidth(56).MinHeight(56).Clickable(activate).Role(SemanticRole.Button).AccessibleName(label).ClicksOnEnter();
        };
    }
}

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

    /// <summary>The FAB toggle button.</summary>
    public Node Toggle { get; private set; }
    /// <summary>Whether the menu is expanded.</summary>
    public bool IsExpanded => _expanded.Value;
    /// <summary>Progress of the progressive menu height, from zero to one.</summary>
    public float ExpansionProgress => _progress;
    /// <summary>Requests a state change, animating height and item visibility.</summary>
    public void SetExpanded(bool expanded)
    {
        if (!IsEffectivelyEnabled || IsExpanded == expanded) return;
        _changed(expanded);
        ApplyExpandedState(expanded);
    }

    private void ApplyExpandedState(bool expanded)
    {
        if (_expanded.Peek() == expanded) return;
        Node? focused = WindowHost?.FocusedNode;
        bool keepToggleFocus = ReferenceEquals(focused, Toggle);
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

        Toggle.RemoveFocusChanged(OnToggleFocusChanged);
        RemoveChildAt(1);
        Toggle = CreateToggle();
        AddChild(Toggle);
        WireToggle(Toggle);
        InvalidateSemantics();
        if (keepToggleFocus || returnFocus)
            Toggle.Focus();
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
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
        if (t < 1) return true;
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

    private Node CreateToggle() => MaterialFab.Standard(_name, IsExpanded ? _closeIcon : _openIcon, ToggleState)
        .Semantics(s => s.Expanded(IsExpanded).HasPopup(PopupKind.Menu));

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
            if (ReferenceEquals(current, this)) return true;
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
            if (ReferenceEquals(children[i].Node, Toggle)) toggleIndex = i;
            else menuIndex = i;
        }
        if (toggleIndex < 0) return default;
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
        if (menuIndex >= 0) children[menuIndex].Place(MathF.Max(0, size.Width - menu.Width), 0);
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
            foreach (Node item in items) AddChild(item);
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
            if (children.Count > 1) fullHeight += 4 * (children.Count - 1);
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

/// <summary>The style a FAB menu's action rows share: the floating button's level-3 shadow.</summary>
public static class MaterialFabMenuStyles
{
    private static Style? s_item;
    /// <summary>The style of one action row.</summary>
    public static Style Item => s_item ??= Build();
    private static Style Build()
    {
        var style = new Style().Shadow(MaterialFabStyles.Level3);
        style.Freeze();
        return style;
    }
}

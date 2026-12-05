using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Builds Material 3 floating toolbars and floating toolbars with an independent FAB.</summary>
/// <remarks>Horizontal/vertical, standard/vibrant, and WithFab variants follow Compose Material 3 1.5.0 FloatingToolbar.kt and FloatingToolbarTokens at AndroidX revision 919e948eaa351c590e7e6fc89d4014fad7a6e78c. Compose has separate overloads for a floating toolbar and for a floating toolbar with an independent FAB; it does not define a distinct docked toolbar form. Compose scrollBehavior also supports nested-scroll offsets and fling settling. The desktop binding here reacts to wheel/trackpad direction and preserves the host's scroll handling.</remarks>
public static class MaterialFloatingToolbar
{
    /// <summary>A horizontal floating toolbar with 64 px minimum height.</summary>
    internal static Node Horizontal(params Node[] actions) => Build(actions, vertical: false, withFab: false, null);
    /// <summary>The official horizontal floating-toolbar-with-FAB form, with separate toolbar and FAB surfaces.</summary>
    internal static Node HorizontalWithFab(Node fab, params Node[] actions) => Build(actions, vertical: false, withFab: true, fab);
    /// <summary>A horizontal floating toolbar with the vibrant primary-container treatment.</summary>
    internal static Node VibrantHorizontal(params Node[] actions) => Build(actions, vertical: false, withFab: false, null, vibrant: true);
    /// <summary>The official horizontal vibrant floating-toolbar-with-FAB form.</summary>
    internal static Node VibrantHorizontalWithFab(Node fab, params Node[] actions) => Build(actions, vertical: false, withFab: true, fab, vibrant: true);
    /// <summary>A vertical floating toolbar with 64 px minimum width.</summary>
    internal static Node Vertical(params Node[] actions) => Build(actions, vertical: true, withFab: false, null);
    /// <summary>The official vertical floating-toolbar-with-FAB form, with separate toolbar and FAB surfaces.</summary>
    internal static Node VerticalWithFab(Node fab, params Node[] actions) => Build(actions, vertical: true, withFab: true, fab);
    /// <summary>A vertical floating toolbar with the vibrant primary-container treatment.</summary>
    internal static Node VibrantVertical(params Node[] actions) => Build(actions, vertical: true, withFab: false, null, vibrant: true);
    /// <summary>The official vertical vibrant floating-toolbar-with-FAB form.</summary>
    internal static Node VibrantVerticalWithFab(Node fab, params Node[] actions) => Build(actions, vertical: true, withFab: true, fab, vibrant: true);

    /// <summary>Creates a controlled floating toolbar bound to tracked caller state. Its toggle remains available as action slots enter and exit.</summary>
    /// <param name="expanded">A getter that reads reactive Fuju state. External changes update the toolbar without invoking <paramref name="onExpandedChange"/>.</param>
    /// <param name="onExpandedChange">Receives toggle, selection, Escape and scroll state changes; write the reactive state read by <paramref name="expanded"/>.</param>
    /// <param name="toggleName">Accessible name of the FAB toggle.</param>
    /// <param name="openIcon">Icon shown while collapsed.</param>
    /// <param name="closeIcon">Icon shown while expanded.</param>
    /// <param name="vertical">Whether the toolbar is vertical.</param>
    /// <param name="vibrant">Whether it uses the primary-container treatment.</param>
    /// <param name="actions">Factories in leading-to-trailing or top-to-bottom order. Each receives a close-after-selection action.</param>
    internal static MaterialFloatingToolbarNode Create(Func<bool> expanded, Action<bool> onExpandedChange,
        string toggleName, VectorPath openIcon, VectorPath closeIcon, bool vertical = false, bool vibrant = false,
        params Func<Action, Node>[] actions)
    {
        ArgumentNullException.ThrowIfNull(expanded);
        ArgumentNullException.ThrowIfNull(onExpandedChange);
        ArgumentException.ThrowIfNullOrWhiteSpace(toggleName);
        ArgumentNullException.ThrowIfNull(openIcon);
        ArgumentNullException.ThrowIfNull(closeIcon);
        ArgumentNullException.ThrowIfNull(actions);
        if (actions.Any(static action => action is null)) throw new ArgumentException("Toolbar action factories cannot contain null.", nameof(actions));
        return new MaterialFloatingToolbarNode(expanded, onExpandedChange, toggleName, openIcon, closeIcon, vertical, vibrant, actions);
    }

    private static Node Build(Node[] actions, bool vertical, bool withFab, Node? fab, bool vibrant = false)
    {
        ArgumentNullException.ThrowIfNull(actions);
        if (actions.Any(static node => node is null)) throw new ArgumentException("Toolbar actions cannot contain null.", nameof(actions));
        if (withFab) ArgumentNullException.ThrowIfNull(fab);
        Node strip = vertical ? (Node)Column(actions).Gap(4).AlignItems(Align.Center) : Row(actions).Gap(4).AlignItems(Align.Center);
        Node toolbar = Surface(strip, vertical, vibrant);
        if (!withFab) return toolbar;
        return vertical
            ? (Node)Column(toolbar, fab!).Gap(8).AlignItems(Align.Center)
            : Row(toolbar, fab!).Gap(8).AlignItems(Align.Center);
    }

    internal static Node Surface(Node content, bool vertical, bool vibrant) => content
        .Background(vibrant ? MaterialColors.PrimaryContainer : MaterialColors.SurfaceContainer)
        .Foreground(vibrant ? MaterialColors.OnPrimaryContainer : MaterialColors.OnSurface)
        .CornerRadius(MaterialCorners.Full).Padding(new Insets(8, 0, 8, 0))
        .MinWidth(vertical ? 64 : 0).MinHeight(vertical ? 0 : 64)
        .Role(SemanticRole.Toolbar).AccessibleName("Toolbar");
}

/// <summary>A floating toolbar whose action slots remain out of focus, hit testing and semantics while collapsed or exiting.</summary>
/// <remarks>Outside dismissal is focus based when the toggle owns focus; the core exposes no public window-wide pointer observer for nonfocusable background clicks.</remarks>
public sealed class MaterialFloatingToolbarNode : Layout
{
    // Ours: Fuju enter timing uses delays rather than Compose's spring-based toolbar animator.
    private static readonly TimeSpan Stagger = TimeSpan.FromMilliseconds(24);
    private readonly Signal<bool> _expanded;
    private readonly Func<bool> _readExpanded;
    private readonly Action<bool> _changed;
    private readonly Func<Action, Node>[] _actions;
    private readonly bool _vertical, _vibrant;
    private readonly string _toggleName;
    private readonly VectorPath _openIcon, _closeIcon;
    private readonly ShowNode _toolbar;
    private readonly Scope _bindingScope;
    private Node? _scrollHost;
    internal MaterialFloatingToolbarNode(Func<bool> expanded, Action<bool> changed, string name, VectorPath openIcon,
        VectorPath closeIcon, bool vertical, bool vibrant, Func<Action, Node>[] actions)
    {
        _readExpanded = expanded;
        _expanded = new Signal<bool>(expanded());
        _changed = changed;
        _toggleName = name;
        _openIcon = openIcon;
        _closeIcon = closeIcon;
        _vertical = vertical;
        _vibrant = vibrant;
        _actions = actions;
        _toolbar = Show(() => _expanded.Value, BuildToolbar);
        AddChild(_toolbar);
        Toggle = BuildToggle();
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
    /// <summary>The FAB that controls expansion.</summary>
    public Node Toggle { get; private set; }
    /// <summary>Whether action slots are expanded.</summary>
    public bool IsExpanded => _expanded.Value;
    /// <summary>Binds exit-always behavior to a desktop scroll host. Positive vertical deltas collapse; negative deltas reveal. The handler leaves the event unhandled so the host continues scrolling.</summary>
    /// <remarks>Bind once to a node containing the scrollable content, such as its <see cref="ScrollViewNode"/>. The host handler holds only a weak reference to this toolbar. Fuju's public desktop input API exposes routed scroll deltas but no nested-scroll consumption or fling callbacks, so this binding cannot implement partial offsets or fling settling.</remarks>
    public void BindScrollHost(Node scrollHost)
    {
        ArgumentNullException.ThrowIfNull(scrollHost);
        if (_scrollHost is not null && !ReferenceEquals(_scrollHost, scrollHost))
            throw new InvalidOperationException("This toolbar is already bound to a scroll host.");
        if (_scrollHost is not null) return;
        _scrollHost = scrollHost;
        var weak = new WeakReference<MaterialFloatingToolbarNode>(this);
        scrollHost.OnScroll(e =>
        {
            if (weak.TryGetTarget(out MaterialFloatingToolbarNode? toolbar))
                toolbar.OnScroll(e);
        }, first: true);
    }

    private void OnScroll(ScrollEventArgs e)
    {
        if (e.DeltaY > 0 && IsExpanded) SetExpanded(false);
        else if (e.DeltaY < 0 && !IsExpanded) SetExpanded(true);
    }

    /// <inheritdoc/>
    protected override void OnUnmount() => _bindingScope.Dispose();
    /// <summary>Sets the expanded state.</summary>
    public void SetExpanded(bool expanded)
    {
        if (!IsEffectivelyEnabled || expanded == IsExpanded) return;
        _changed(expanded);
        ApplyExpandedState(expanded);
    }

    private void ApplyExpandedState(bool expanded)
    {
        if (expanded == _expanded.Peek()) return;
        Node? focused = WindowHost?.FocusedNode;
        bool keepToggleFocus = ReferenceEquals(focused, Toggle);
        bool returnFocus = !expanded && focused is not null && IsWithinThis(focused);
        _expanded.Value = expanded;
        Toggle.RemoveFocusChanged(OnToggleFocusChanged);
        RemoveChildAt(1);
        Toggle = BuildToggle();
        AddChild(Toggle);
        WireToggle(Toggle);
        InvalidateSemantics();
        if (keepToggleFocus || returnFocus)
            Toggle.Focus();
    }
    private Node BuildToolbar()
    {
        Node[] nodes = new Node[_actions.Length];
        for (int i = 0; i < nodes.Length; i++)
            nodes[i] = _actions[i](AfterSelection)
                .Enter(s => s.Opacity(0).Translate(0, _vertical ? -8 : 0))
                .Exit(s => s.Opacity(0).Translate(0, _vertical ? -8 : 0))
                .EnterTiming(StyleProperties.Opacity, new Motion(MaterialMotion.Short4, MaterialMotion.EmphasizedDecelerate), TimeSpan.FromTicks((nodes.Length - 1L - i) * Stagger.Ticks))
                .ExitTiming(StyleProperties.Opacity, new Motion(MaterialMotion.Short4, MaterialMotion.StandardAccelerate), TimeSpan.FromTicks(i * Stagger.Ticks));
        Node strip = _vertical ? (Node)Column(nodes).Gap(4).AlignItems(Align.Center) : Row(nodes).Gap(4).AlignItems(Align.Center);
        return MaterialFloatingToolbar.Surface(strip, _vertical, _vibrant)
            .Enter(s => s.Opacity(0).Translate(0, _vertical ? 8 : 0))
            .Exit(s => s.Opacity(0).Translate(0, _vertical ? 8 : 0));
    }
    private void AfterSelection()
    {
        SetExpanded(false);
        Toggle.Focus();
    }
    private Node BuildToggle() => MaterialFab.Standard(_toggleName, IsExpanded ? _closeIcon : _openIcon,
        ToggleState).Semantics(s => s.Expanded(IsExpanded));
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
        if (!focused && IsExpanded && !(WindowHost?.FocusedNode is { } next && IsWithinThis(next)))
            SetExpanded(false);
    }
    private bool IsWithinThis(Node node)
    {
        for (Node? current = node; current is not null; current = current.Parent)
            if (ReferenceEquals(current, this)) return true;
        return false;
    }
    private void OnKeyDown(KeyEventArgs e)
    {
        if (e.Handled) return;
        if (e.Key.Named == NamedKey.Escape && IsExpanded)
        {
            SetExpanded(false);
            Toggle.Focus();
            e.Handled = true;
            return;
        }
        NamedKey first = _vertical ? NamedKey.ArrowDown : NamedKey.ArrowRight;
        if (IsExpanded && ReferenceEquals(e.Target, Toggle) && (e.Key.Named == first || e.Key.Named == NamedKey.Tab) &&
            (e.Modifiers & KeyModifiers.Shift) == 0 && _toolbar.Children.Length > 0 &&
            _toolbar.Children[0].Children.Length > 0 && _toolbar.Children[0].Children[0].Focus()) e.Handled = true;
    }
    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        int toggleIndex = -1, barIndex = -1;
        for (int i = 0; i < children.Count; i++)
        {
            if (ReferenceEquals(children[i].Node, Toggle)) toggleIndex = i;
            else barIndex = i;
        }
        if (toggleIndex < 0) return default;
        Size bar = barIndex >= 0 ? children[barIndex].Measure(constraints) : default;
        Size fab = children[toggleIndex].Measure(constraints);
        Size size = constraints.Constrain(_vertical
            ? new Size(MathF.Max(bar.Width, fab.Width), bar.Height + (bar.Height > 0 ? 8 : 0) + fab.Height)
            : new Size(bar.Width + (bar.Width > 0 ? 8 : 0) + fab.Width, MathF.Max(bar.Height, fab.Height)));
        float barX = _vertical ? (size.Width - bar.Width) / 2 : 0;
        float barY = _vertical ? 0 : (size.Height - bar.Height) / 2;
        float fabX = _vertical ? (size.Width - fab.Width) / 2 : size.Width - fab.Width;
        float fabY = _vertical ? size.Height - fab.Height : (size.Height - fab.Height) / 2;
        if (barIndex >= 0) children[barIndex].Place(barX, barY);
        children[toggleIndex].Place(fabX, fabY);
        return size;
    }
}

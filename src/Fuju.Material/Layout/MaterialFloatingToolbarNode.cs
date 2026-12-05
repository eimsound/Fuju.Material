using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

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
        if (_scrollHost is not null)
        {
            return;
        }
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
        if (e.DeltaY > 0 && IsExpanded)
        {
            SetExpanded(false);
        }
        else if (e.DeltaY < 0 && !IsExpanded) SetExpanded(true);
    }

    /// <inheritdoc/>
    protected override void OnUnmount() => _bindingScope.Dispose();
    /// <summary>Sets the expanded state.</summary>
    public void SetExpanded(bool expanded)
    {
        if (!IsEffectivelyEnabled || expanded == IsExpanded)
        {
            return;
        }
        _changed(expanded);
        ApplyExpandedState(expanded);
    }

    private void ApplyExpandedState(bool expanded)
    {
        if (expanded == _expanded.Peek())
        {
            return;
        }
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
        var enter = new Motion(MaterialMotion.Short4, MaterialMotion.EmphasizedDecelerate);
        var exit = new Motion(MaterialMotion.Short4, MaterialMotion.StandardAccelerate);
        for (int i = 0; i < nodes.Length; i++)
        {
            TimeSpan enterDelay = TimeSpan.FromTicks((nodes.Length - 1L - i) * Stagger.Ticks);
            TimeSpan exitDelay = TimeSpan.FromTicks(i * Stagger.Ticks);
            nodes[i] = _actions[i](AfterSelection)
                .Enter(s => s.Opacity(0).Translate(0, _vertical ? -8 : 0))
                .Exit(s => s.Opacity(0).Translate(0, _vertical ? -8 : 0))
                .EnterTiming(StyleProperties.Opacity, enter, enterDelay)
                .ExitTiming(StyleProperties.Opacity, exit, exitDelay);
        }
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
            if (ReferenceEquals(current, this))
            {
                return true;
            }
        return false;
    }
    private void OnKeyDown(KeyEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }
        if (e.Key.Named == NamedKey.Escape && IsExpanded)
        {
            SetExpanded(false);
            Toggle.Focus();
            e.Handled = true;
            return;
        }
        NamedKey first = _vertical ? NamedKey.ArrowDown : NamedKey.ArrowRight;
        bool focusFirstAction = IsExpanded
            && ReferenceEquals(e.Target, Toggle)
            && (e.Key.Named == first || e.Key.Named == NamedKey.Tab)
            && (e.Modifiers & KeyModifiers.Shift) == 0
            && _toolbar.Children.Length > 0
            && _toolbar.Children[0].Children.Length > 0
            && _toolbar.Children[0].Children[0].Focus();
        if (focusFirstAction)
        {
            e.Handled = true;
        }
    }
    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        int toggleIndex = -1, barIndex = -1;
        for (int i = 0; i < children.Count; i++)
        {
            if (ReferenceEquals(children[i].Node, Toggle))
            {
                toggleIndex = i;
            }
            else barIndex = i;
        }
        if (toggleIndex < 0)
        {
            return default;
        }
        Size bar = barIndex >= 0 ? children[barIndex].Measure(constraints) : default;
        Size fab = children[toggleIndex].Measure(constraints);
        Size size = constraints.Constrain(_vertical
            ? new Size(MathF.Max(bar.Width, fab.Width), bar.Height + (bar.Height > 0 ? 8 : 0) + fab.Height)
            : new Size(bar.Width + (bar.Width > 0 ? 8 : 0) + fab.Width, MathF.Max(bar.Height, fab.Height)));
        float barX = _vertical ? (size.Width - bar.Width) / 2 : 0;
        float barY = _vertical ? 0 : (size.Height - bar.Height) / 2;
        float fabX = _vertical ? (size.Width - fab.Width) / 2 : size.Width - fab.Width;
        float fabY = _vertical ? size.Height - fab.Height : (size.Height - fab.Height) / 2;
        if (barIndex >= 0)
        {
            children[barIndex].Place(barX, barY);
        }
        children[toggleIndex].Place(fabX, fabY);
        return size;
    }
}

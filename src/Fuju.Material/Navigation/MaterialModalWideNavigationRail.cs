using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The reference's ModalWideNavigationRail with <c>hideOnCollapse = false</c>: a collapsed rail that keeps its place,
/// and a modal rail over a scrim that grows from it while the state is expanded.
/// </summary>
/// <remarks>
/// Source: WideNavigationRail.kt, ModalWideNavigationRail. <c>positionProgress</c> follows the state's target on
/// MotionSchemeKeyTokens.DefaultEffects; the dialog with the scrim and the modal rail is up while it is not 0, the modal
/// rail is expanded and the scrim shown while it is at least 0.3, and the collapsed rail shows its destinations only
/// while it is 0. The modal rail does not slide and takes no drag (<c>gesturesEnabled = hideOnCollapse</c>). Ours: the
/// reference moves one set of destinations between the two rails; here each rail builds its own from the same entries.
/// </remarks>
internal sealed class MaterialModalWideNavigationRail
{
    // Source: ModalWideNavigationRail, modalExpanded: derivedStateOf { positionProgress.value >= 0.3f }.
    private const float ModalExpandedAt = 0.3f;

    private readonly MaterialWideNavigationRailState _state;
    private readonly Func<int> _selectedIndex;
    private readonly Action<int> _onSelected;
    private readonly MaterialNavigationRailEntry[] _entries;
    private readonly float _expandedWidth;
    private readonly Func<Node>? _header;
    private readonly string? _name;
    private Node? _content;
    private readonly Signal<bool> _modalExpanded = new(false);
    private Node? _rail;
    private WindowHost? _host;
    private Animated<float>? _position;
    private Effect? _follow;
    private ModalRailOverlay? _overlay;
    private Node? _returnFocus;
    private int _generation;

    private MaterialModalWideNavigationRail(MaterialWideNavigationRailState state, Func<int> selectedIndex,
        Action<int> onSelected, MaterialNavigationRailEntry[] entries, float expandedWidth, Func<Node>? header, string? name)
    {
        _state = state;
        _selectedIndex = selectedIndex;
        _onSelected = onSelected;
        _entries = entries;
        _expandedWidth = expandedWidth;
        _header = header;
        _name = name;
    }

    public static Node Create(MaterialWideNavigationRailState state, Func<int> selectedIndex, Action<int> onSelected,
        MaterialNavigationRailEntry[] entries, float expandedWidth, Func<Node>? header, string? accessibleName)
    {
        ArgumentNullException.ThrowIfNull(state);
        var rail = new MaterialModalWideNavigationRail(state, selectedIndex, onSelected, entries, expandedWidth, header,
            accessibleName);
        // "Keep this rail even when expanded so that screen layout doesn't change": a rail that is not modal and never
        // expands, in collapsedShape (the rail's own, square) and the rail's container colour, with its destinations
        // only while positionProgress is 0.
        return Reactive.Untracked(() => MaterialNavigationRail.Build(selectedIndex, onSelected, entries,
            MaterialNavigationRailMode.Collapsed, expandedWidth, header?.Invoke(), null, accessibleName,
            new MaterialNavigationRail.RailDrive(null, null, Animated: true, Modal: false, null)
            {
                ContentBuilt = content => rail._content = content,
                Mounted = rail.OnMounted,
                Unmounted = rail.OnUnmounted,
            }));
    }

    private void OnMounted(Node rail, WindowHost? host)
    {
        _rail = rail;
        _host = host;
        if (host is null)
            return;
        _position = Animated.Create(0, host.Clock);
        _follow = Effect.Start(() =>
        {
            _ = _position.Value;
            Reactive.Untracked(() => { Follow(); return 0; });
        });
        _state.TargetChanged += OnTargetChanged;
        // Source: animateFloatAsState starts at its target: a state that is already expanded when the rail enters the
        // window shows the modal rail expanded, with nothing to animate.
        if (_state.TargetValue == MaterialWideNavigationRailValue.Expanded)
        {
            _position.SnapTo(1);
            Follow();
            ShowOverlay(host);
            _state.Reach(MaterialWideNavigationRailValue.Expanded);
        }
    }

    /// <summary>Takes the two things the position decides from it; an effect does this for each frame of a move.</summary>
    private void Follow()
    {
        if (_position is not { } position)
            return;
        float at = position.Value;
        // Source: isCollapsed is positionProgress == 0, and "Only display content if it's collapsed"; modalExpanded is
        // positionProgress >= 0.3.
        _content?.Visible(at <= 0);
        _modalExpanded.Value = at >= ModalExpandedAt;
    }

    private void OnUnmounted()
    {
        _state.TargetChanged -= OnTargetChanged;
        _generation++;
        RemoveOverlay(restoreFocus: false);
        _follow?.Dispose();
        _follow = null;
        _position?.Stop();
        _position = null;
        _rail = null;
        _host = null;
    }

    private void OnTargetChanged(bool expanded, bool animate)
    {
        if (_host is not { } host || _position is not { } position)
            return;
        int generation = ++_generation;
        if (expanded && _overlay is null)
            ShowOverlay(host);
        float target = expanded ? 1 : 0;
        // Source: positionProgress follows state.targetValue through animateFloatAsState whichever of the state's
        // functions set it, so a snapTo moves the modal rail as an expand or a collapse does.
        _ = animate;
        if (host.Clock.ReducesMotion)
        {
            position.SnapTo(target);
            Follow();
            Arrived(generation, expanded);
            return;
        }

        _ = Run(position, target, generation, expanded);
    }

    private async Task Run(Animated<float> position, float target, int generation, bool expanded)
    {
        // Source: positionProgress: animateFloatAsState on MotionSchemeKeyTokens.DefaultEffects.
        if (await position.AnimateTo(target, MaterialMotionTokens.EffectsDefault.At((Node?)_overlay ?? _rail)))
            Arrived(generation, expanded);
    }

    private void Arrived(int generation, bool expanded)
    {
        if (generation != _generation)
            return;
        if (expanded)
        {
            _state.Reach(MaterialWideNavigationRailValue.Expanded);
            return;
        }

        // "Display a modal container when expanded": if (!isCollapsed). The collapsed rail has its destinations back
        // before focus returns to one of them.
        Follow();
        RemoveOverlay(restoreFocus: true);
        _state.Reach(MaterialWideNavigationRailValue.Collapsed);
    }

    private void ShowOverlay(WindowHost host)
    {
        var destinations = new List<Node>();
        // Source: ModalWideNavigationRailContent(expanded = modalExpanded): the one Surface, colors.modalContainerColor
        // in expandedShape, whose width moves on the modal spring between the collapsed rail's and the expanded one's.
        Node rail = Reactive.Untracked(() => MaterialNavigationRail.Build(_selectedIndex, _onSelected, _entries,
            MaterialNavigationRailMode.Collapsed, _expandedWidth, _header?.Invoke(), null, _name,
            new MaterialNavigationRail.RailDrive(() => _modalExpanded.Value, null, Animated: true, Modal: true, null),
            destinations)).TestId("material-modal-wide-navigation-rail-panel");
        // Source: Scrim(contentDescription = getString(Strings.CloseRail), onClick = animateToDismiss), where
        // animateToDismiss is state.collapse() for this form.
        Node scrim = Stack().Background(MaterialColors.Scrim).Clickable(_state.Collapse)
            .Focusable(false).TabStop(false).Role(SemanticRole.Button).DefaultName(static () => MaterialText.CloseRail)
            .TestId("material-modal-wide-navigation-rail-scrim");
        var overlay = new ModalRailOverlay(scrim, rail, host, rightToLeft: null);
        // The rail of this form stands at the start edge throughout: its anchors are both 0.
        overlay.Progress.SnapTo(1);
        overlay.FocusScope(contain: true).Role(SemanticRole.Dialog).Semantics(s => s.Name(_name ?? MaterialText.PrimaryNavigation).Modal(true));
        // Ours: the reference collapses on Escape's release (KeyEventType.KeyUp); a desktop window acts on the press.
        void KeyDown(KeyEventArgs e)
        {
            if (e.Kind == KeyEventKind.Down && e.Key.Named == NamedKey.Escape)
            {
                _state.Collapse();
                e.Handled = true;
            }
        }

        overlay.OnControlKeyDown(KeyDown, first: true);
        // Source: the scrim's alpha: animateFloatAsState towards isScrimVisible (modalExpanded) on DefaultEffects.
        Binding<bool>.Start(overlay, () => _modalExpanded.Value, static (node, shown) =>
        {
            var layer = (ModalRailOverlay)node;
            if (layer.ReducesMotion)
                layer.ScrimAlpha.SnapTo(shown ? 1 : 0);
            else
                _ = layer.ScrimAlpha.AnimateTo(shown ? 1 : 0, MaterialMotionTokens.EffectsDefault.At(layer));
        });
        _returnFocus = host.FocusedNode ?? host.LastFocused;
        _overlay = overlay;
        MaterialOverlay.Show(host, overlay, _rail);
        // Ours: focus goes to the selected destination, as the other modal rail's does.
        int selected = Reactive.Untracked(_selectedIndex);
        int index = 0;
        Node? target = null, first = null;
        foreach (MaterialNavigationRailEntry entry in _entries)
        {
            if (entry.IsHeading)
                continue;
            if (entry.IsEnabled)
            {
                first ??= destinations[index];
                if (index == selected)
                    target = destinations[index];
            }

            index++;
        }

        if ((target ?? first) is { } focus)
            focus.Focus();
        else
            overlay.Focusable().Focus();
    }

    private void RemoveOverlay(bool restoreFocus)
    {
        if (_overlay is not { } overlay)
            return;
        _overlay = null;
        MaterialOverlay.Remove(_host, overlay);
        if (restoreFocus && _returnFocus is { IsMounted: true, IsFocusable: true } node)
            node.Focus();
        _returnFocus = null;
    }
}

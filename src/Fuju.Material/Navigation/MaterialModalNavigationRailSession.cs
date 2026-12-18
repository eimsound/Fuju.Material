using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Controls a modal expanded navigation rail: the reference's ModalWideNavigationRail with hideOnCollapse.</summary>
/// <remarks>
/// Source: WideNavigationRail.kt, ModalWideNavigationRail and ModalWideNavigationRailContent: one Surface in the modal
/// container colour and shape slides in from the start edge over a scrim described as "Close rail"; a drag on the rail
/// moves it. A horizontal flick at 125 logical pixels per second or faster settles in its direction.
/// Slower drags return to the nearer anchor. The rail moves on DefaultSpatial and the scrim fades on DefaultEffects.
/// </remarks>
public sealed class MaterialModalNavigationRailSession : IDisposable
{
    private readonly WindowHost _host;
    private readonly ModalRailOverlay _overlay;
    private readonly Node? _returnFocus;
    private bool _closed, _closing;
    private int _generation;
    private bool _releasing;
    private float _releaseSpeed;
    private float _dragBase, _dragOrigin;
    private bool _dragging;
    private MaterialModalNavigationRailSession(WindowHost host, ModalRailOverlay overlay)
    { _host = host; _overlay = overlay; _returnFocus = host.FocusedNode ?? host.LastFocused; }
    /// <summary>Whether the modal rail accepts interaction. Returns false as soon as dismissal starts and remains false after dismissal completes.</summary>
    public bool IsOpen => !_closed && !_closing;
    /// <summary>Starts dismissal once. The modal overlay retains input ownership until its exit transition completes, then is removed and focus returns to the opener.</summary>
    public void Close()
    {
        if (_closed || _closing)
        {
            return;
        }
        _closing = true;
        _overlay.StopsAtAnchor = _releasing;
        int generation = ++_generation;
        if (_host.Clock.ReducesMotion) { CompleteClose(generation); return; }
        _ = FinishClose(generation, _releaseSpeed);
    }
    private async Task FinishClose(int generation, float speed)
    {
        // Source: ModalWideNavigationRail: modalState.collapse() on modalStateAnimationSpec (DefaultSpatial), and the
        // scrim's alpha to 0 on DefaultEffects.
        _ = _overlay.ScrimAlpha.AnimateTo(0, MaterialMotionTokens.EffectsDefault.At(_overlay));
        bool finished = await _overlay.Progress.AnimateTo(0, MaterialMotionTokens.SpatialDefault.At(_overlay), new Vector4(speed, 0, 0, 0));
        if (finished)
        {
            CompleteClose(generation);
        }
    }
    private void CompleteClose(int generation)
    {
        if (_closed || generation != _generation || !_closing)
        {
            return;
        }
        _closed = true; _closing = false;
        MaterialOverlay.Remove(_host, _overlay);
        if (_returnFocus is { IsMounted: true, IsFocusable: true })
        {
            _returnFocus.Focus();
        }
    }
    /// <summary>Reverses an in-progress dismissal while retaining the same mounted rail. Throws after dismissal has completed.</summary>
    public void Reopen()
    {
        if (_closed)
        {
            throw new InvalidOperationException("A completed modal rail cannot be reopened.");
        }
        if (!_closing)
        {
            return;
        }
        _generation++; _closing = false;
        Open();
    }
    private void Open()
    {
        _overlay.StopsAtAnchor = _releasing;
        if (_host.Clock.ReducesMotion)
        {
            _overlay.Progress.SnapTo(1);
            _overlay.ScrimAlpha.SnapTo(1);
            return;
        }
        // Source: ModalWideNavigationRail: modalState.expand() on modalStateAnimationSpec (DefaultSpatial), and the
        // scrim's alpha to 1 on DefaultEffects.
        _ = _overlay.Progress.AnimateTo(1, MaterialMotionTokens.SpatialDefault.At(_overlay), new Vector4(_releaseSpeed, 0, 0, 0));
        _ = _overlay.ScrimAlpha.AnimateTo(1, MaterialMotionTokens.EffectsDefault.At(_overlay));
    }
    /// <inheritdoc/>
    public void Dispose()
    {
        if (_closed)
        {
            return;
        }
        _closed = true; _closing = false; _generation++;
        _overlay.Progress.Stop(); MaterialOverlay.Remove(_host, _overlay);
        if (_returnFocus is { IsMounted: true, IsFocusable: true })
        {
            _returnFocus.Focus();
        }
    }

    /// <summary>One step of a drag on the rail: it follows the pointer between its anchors.</summary>
    private void OnDrag(DragEventArgs e)
    {
        if (_closed)
            return;
        if (e.Phase == DragPhase.Started)
        {
            if (_closing)
                return;
            _dragging = true;
            _overlay.Progress.Stop();
            _dragBase = Math.Clamp(_overlay.Progress.Value, 0, 1);
            _dragOrigin = e.Total.X;
            return;
        }

        if (!_dragging)
            return;
        if (e.Phase == DragPhase.Moved)
        {
            // x is physical: it grows towards the end only in left-to-right layout.
            float moved = e.Total.X - _dragOrigin;
            float towardsEnd = _overlay.IsRightToLeft ? -moved : moved;
            _overlay.Progress.SnapTo(Math.Clamp(_dragBase + (towardsEnd / Math.Max(1, _overlay.PanelWidth)), 0, 1));
            return;
        }

        _dragging = false;
        // Source: WideNavigationRail.kt, ModalWideNavigationRailContent uses half the distance.
        // AnchoredDraggable.kt, computeTarget uses the fling direction above the velocity threshold.
        float velocity = _overlay.IsRightToLeft ? -e.Velocity.X : e.Velocity.X;
        bool close = MathF.Abs(velocity) >= MaterialFling.AnchorVelocity ? velocity < 0 : _overlay.Progress.Value < .5f;
        // Source: AnchoredDraggableDefaults.flingBehavior: the snap starts at the release velocity, here in panel widths,
        // and stops at its anchor (SnapFlingBehavior.kt, animateWithTarget).
        _releaseSpeed = e.Phase == DragPhase.Ended ? velocity / Math.Max(1, _overlay.PanelWidth) : 0;
        _releasing = true;
        if (e.Phase == DragPhase.Ended && close)
            Close();
        else
            Open();
        _releasing = false;
        _releaseSpeed = 0;
    }

    internal static MaterialModalNavigationRailSession Show(WindowHost host, Func<int> selected, Action<int> select,
        MaterialNavigationRailEntry[] entries, float width, string? name, bool? rightToLeft, Node? header = null)
    {
        ArgumentNullException.ThrowIfNull(host);
        var destinations = new List<Node>();
        // Source: ModalWideNavigationRailContent: the rail is the one Surface, colors.modalContainerColor in
        // modalExpandedShape; there is no row above its destinations.
        Node rail = MaterialNavigationRail.CreateModalPanel(selected, select, entries, width, header, name, destinations)
            .TestId("material-modal-navigation-rail-panel");
        MaterialModalNavigationRailSession? session = null;
        // Source: Scrim(contentDescription = getString(Strings.CloseRail), onClick = animateToDismiss): a pointer and
        // assistive-technology action, not a focus stop.
        Node scrim = Stack().Background(MaterialColors.Scrim).Clickable(() => session?.Close())
            .Focusable(false).TabStop(false).Role(SemanticRole.Button).DefaultName(static () => MaterialText.CloseRail)
            .TestId("material-modal-navigation-rail-scrim");
        var overlay = new ModalRailOverlay(scrim, rail, host, rightToLeft);
        overlay.FocusScope(contain: true).Role(SemanticRole.Dialog).Semantics(s => s.Name(name ?? MaterialText.PrimaryNavigation).Modal(true));
        // Ours: the reference collapses on Escape's release (KeyEventType.KeyUp); a desktop window acts on the press.
        void KeyDown(KeyEventArgs e) { if (e.Kind == KeyEventKind.Down && e.Key.Named == NamedKey.Escape) { session?.Close(); e.Handled = true; } }
        overlay.OnControlKeyDown(KeyDown, first: true);
        // Ours: with no destination to hold focus, the overlay itself does, so Escape still reaches it.
        if (!entries.Any(static entry => entry is { IsHeading: false, IsEnabled: true }))
            overlay.Focusable();
        session = new MaterialModalNavigationRailSession(host, overlay);
        // Source: anchoredDraggable(enabled = gesturesEnabled) on the rail's Surface; gestures are enabled for the form
        // that hides when collapsed.
        rail.Draggable(session.OnDrag, MaterialNavigationDrawerStyles.DragSlop, axis: Orientation.Horizontal);
        MaterialOverlay.Show(host, overlay);
        session.Open();
        // Ours: focus goes to the selected destination, as an opened drawer's does.
        int at = Reactive.Untracked(selected);
        int enabledIndex = 0;
        Node? target = null, first = null;
        foreach (MaterialNavigationRailEntry entry in entries)
        {
            if (entry.IsHeading)
                continue;
            Node node = destinations[enabledIndex];
            if (entry.IsEnabled)
            {
                first ??= node;
                if (enabledIndex == at)
                    target = node;
            }
            enabledIndex++;
        }
        ((target ?? first) ?? overlay).Focus();
        return session;
    }
}

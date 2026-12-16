using Fuju.Animation;
using Fuju.Theming;
using Fuju.Graphics;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A caller-controlled modal drawer over a page, with a dismissible scrim, Escape handling and a drag to open or close.</summary>
/// <remarks>
/// Source: NavigationDrawer.kt, ModalNavigationDrawer: the whole box is an <c>anchoredDraggable</c> between the closed
/// and the open anchor, so a horizontal drag anywhere on the page opens the drawer and one on the scrim or the sheet
/// closes it; a released drawer goes to the anchor it is nearer (DrawerPositionalThreshold, 0.5) over
/// AnchoredDraggableDefaultAnimationSpec. Ours: the reference also opens or closes on a release faster than 400 dp/s;
/// Fuju's drag reports no velocity, so the position alone decides.
/// </remarks>
public sealed class MaterialModalNavigationDrawerNode : Layout
{
    private readonly Func<bool> _isOpen;
    private readonly Action<bool> _onOpenChanged;
    private readonly Func<int> _selected;
    private readonly Action<int> _onSelected;
    private readonly MaterialNavigationEntry[] _entries;
    private readonly Node? _header;
    private readonly string? _accessibleName;
    private Node? _content;
    private WindowHost? _host;
    private Node? _returnFocus;
    private Node? _lastPageFocus;
    private MaterialNavigationDrawerOverlay? _overlay;
    private bool _closing;
    private bool _dragging;
    private bool? _applied;
    private float _dragBase;
    private float _dragOrigin;

    internal MaterialModalNavigationDrawerNode(Func<bool> isOpen, Action<bool> onOpenChanged, Func<int> selected, Action<int> select,
        MaterialNavigationEntry[] entries, Node content, Node? header, string? name, bool gesturesEnabled = true)
    {
        ArgumentNullException.ThrowIfNull(isOpen);
        ArgumentNullException.ThrowIfNull(onOpenChanged);
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(select);
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(content);
        if (name is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _isOpen = isOpen;
        _onOpenChanged = onOpenChanged;
        _selected = selected;
        _onSelected = select;
        _entries = entries;
        _content = content;
        _header = header;
        _accessibleName = name;
        TrackPageFocus(content);
        Binding<bool>.Start(this, isOpen, static (node, _) => ((MaterialModalNavigationDrawerNode)node).OnOpenStateChanged());
        AddChild(content);
        GesturesEnabled = gesturesEnabled;
        if (gesturesEnabled)
            this.Draggable(OnDrag, MaterialNavigationDrawerStyles.DragSlop);
    }

    /// <summary>Whether a drag opens and closes the drawer, and whether the scrim dismisses it: the reference's <c>gesturesEnabled</c>.</summary>
    public bool GesturesEnabled { get; }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        _host = WindowHost;
        OnOpenStateChanged();
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        if (_overlay is { } overlay)
        {
            overlay.Progress.Stop();
            MaterialOverlay.Remove(_host, overlay);
        }
        _overlay = null;
        _host = null;
        _applied = null;
        _dragging = false;
    }

    /// <summary>Whether the caller currently reports this drawer as open.</summary>
    public bool IsOpen => _isOpen();
    /// <summary>The current full-window scrim node, or null when no modal overlay is mounted.</summary>
    public Node? DismissLayer => _overlay is { IsMounted: true } overlay ? overlay.Scrim : null;
    /// <summary>The current modal drawer surface, or null when no modal overlay is mounted.</summary>
    public Node? DrawerSurface => _overlay is { IsMounted: true } overlay ? overlay.Sheet : null;
    /// <summary>Requests the parent state owner to open or close the drawer.</summary>
    public void SetOpen(bool open) { if (IsMounted && _isOpen() != open) _onOpenChanged(open); }

    internal void RestoreFocus()
    {
        Node? target = _returnFocus ?? _lastPageFocus;
        if (target is { IsMounted: true, IsFocusable: true } && target.Focus())
            _returnFocus = null;
    }

    private void TrackPageFocus(Node node)
    {
        node.OnFocusChanged(focused => { if (focused) _lastPageFocus = node; });
        foreach (Node child in node.Children)
            TrackPageFocus(child);
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size child = children[0].Measure(constraints);
        Size size = constraints.Constrain(new Size(float.IsFinite(constraints.MaxWidth) ? constraints.MaxWidth : child.Width,
            float.IsFinite(constraints.MaxHeight) ? constraints.MaxHeight : child.Height));
        children[0].Place(0, 0);
        return size;
    }

    private void OnOpenStateChanged()
    {
        // A drag applies the state it ends in itself, on its own settle; the caller's state then says nothing new.
        if (_dragging || _applied == _isOpen())
            return;
        MoveTo(_isOpen(), null);
    }

    /// <summary>Shows or dismisses the drawer, on the open and close springs or on a drag's settle.</summary>
    private void MoveTo(bool open, Motion? settle)
    {
        InvalidateLayout();
        if (_host is not { } host || !IsMounted)
            return;

        _applied = open;
        if (open)
        {
            MaterialNavigationDrawerOverlay overlay = ShowOverlay(host);
            _closing = false;
            overlay.InvalidateSemantics();
            Animate(overlay, 1, settle, opening: true);
            overlay.FocusSelectedDestination();
        }
        else if (_overlay is { } current && (!_closing || settle is not null))
        {
            _closing = true;
            current.OnClosing();
            _ = FinishClose(current, settle);
        }
    }

    /// <summary>The overlay, mounted: the one that is closing if there is one, so its sheet and header are reused.</summary>
    private MaterialNavigationDrawerOverlay ShowOverlay(WindowHost host)
    {
        if (_overlay is not { } overlay)
        {
            var destinations = new List<Node>(_entries.Length);
            overlay = new MaterialNavigationDrawerOverlay(this, host.Clock, _entries, _selected, _onSelected,
                _header, _accessibleName, destinations);
            _overlay = overlay;
        }
        overlay.Progress.Stop();
        // An overlay playing its exit is passive, and stays so: it is shown again to take input and focus back.
        if (overlay.IsMounted && _closing)
            MaterialOverlay.Remove(host, overlay);
        if (!overlay.IsMounted)
        {
            _returnFocus = host.FocusedNode ?? _lastPageFocus;
            MaterialOverlay.Show(host, overlay, this);
        }
        return overlay;
    }

    private void Animate(MaterialNavigationDrawerOverlay overlay, float target, Motion? settle, bool opening)
    {
        if (_host?.Clock.ReducesMotion == true)
            overlay.Progress.SnapTo(target);
        else if (settle is { } motion)
            _ = overlay.Progress.AnimateTo(target, motion);
        else
            // Source: NavigationDrawer.kt, ModalNavigationDrawer: openMotion is MotionSchemeKeyTokens.DefaultSpatial and
            // closeMotion FastEffects.
            _ = overlay.Progress.AnimateTo(target, opening ? MaterialMotion.SpatialDefault : MaterialMotion.EffectsFast);
    }

    private async Task FinishClose(MaterialNavigationDrawerOverlay overlay, Motion? settle)
    {
        bool reached = _host?.Clock.ReducesMotion == true
            ? Snap(overlay)
            : settle is { } motion
                ? await overlay.Progress.AnimateTo(0, motion)
                // Source: NavigationDrawer.kt, ModalNavigationDrawer, closeMotion: MotionSchemeKeyTokens.FastEffects.
                : await overlay.Progress.AnimateTo(0, MaterialMotion.EffectsFast);
        if (reached && _closing && ReferenceEquals(_overlay, overlay))
        {
            MaterialOverlay.Remove(_host, overlay);
            RestoreFocus();
            _closing = false;
        }

        static bool Snap(MaterialNavigationDrawerOverlay overlay)
        {
            overlay.Progress.SnapTo(0);
            return true;
        }
    }

    /// <summary>One step of a drag on the page (closed) or on the overlay (open): the sheet follows the pointer.</summary>
    internal void OnDrag(DragEventArgs e)
    {
        if (_host is not { } host || !IsMounted)
            return;
        if (e.Phase == DragPhase.Started)
        {
            MaterialNavigationDrawerOverlay shown = ShowOverlay(host);
            _dragging = true;
            _closing = false;
            _dragBase = Math.Clamp(shown.Progress.Value, 0, 1);
            // The drag is measured from where it began, past the slop, as a Compose drag's first delta is.
            _dragOrigin = e.Total.X;
            return;
        }

        if (!_dragging || _overlay is not { } overlay)
            return;
        if (e.Phase == DragPhase.Moved)
        {
            // The drawer's anchors are its own width apart, and x is physical: it grows towards the end only in
            // left-to-right layout.
            float width = overlay.DrawerWidth > 0
                ? overlay.DrawerWidth
                : Math.Max(1, Math.Min(MaterialNavigationDrawer.ContainerWidth, host.Size.Width));
            float moved = e.Total.X - _dragOrigin;
            float towardsEnd = ResolvedDirection == LayoutDirection.RightToLeft ? -moved : moved;
            overlay.Progress.SnapTo(Math.Clamp(_dragBase + (towardsEnd / width), 0, 1));
            return;
        }

        _dragging = false;
        // Source: NavigationDrawer.kt, DrawerPositionalThreshold: half the distance between the anchors decides. A
        // cancelled drag goes back to the state the caller holds.
        bool target = e.Phase == DragPhase.Cancelled
            ? _isOpen()
            : overlay.Progress.Value >= MaterialNavigationDrawerStyles.PositionalThreshold;
        if (target != _isOpen())
            _onOpenChanged(target);
        // A caller that kept its state, or a drawer released nearer the state it was in, settles back there.
        MoveTo(_isOpen(), MaterialNavigationDrawerStyles.DragSettle);
    }
}

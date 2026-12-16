using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A non-modal, caller-controlled standard drawer. Compose 1.5.0 uses a 360dp maximum drawer width.</summary>
/// <remarks>
/// Source: NavigationDrawer.kt, DismissibleNavigationDrawer: the whole box is an <c>anchoredDraggable</c>, so a horizontal
/// drag on the page or the sheet moves the drawer and a release sends it to the nearer anchor (DrawerPositionalThreshold,
/// 0.5) over AnchoredDraggableDefaultAnimationSpec. Ours: the reference's 400 dp/s velocity threshold is not applied,
/// since Fuju's drag reports no velocity.
/// </remarks>
public sealed class MaterialDismissibleNavigationDrawerNode : Layout
{
    private readonly Func<bool> _open;
    private readonly Action<bool> _change;
    private readonly Func<int> _selected;
    private readonly Node _sheet;
    private readonly List<Node> _destinations = new();
    private Animated<float>? _progress;
    private Effect? _effect;
    private float _frame;
    private Node? _opener;
    private bool _isOpen;
    private bool _dragging;
    private bool _settleAfterDrag;
    private float _dragBase;
    private float _dragOrigin;
    private float _sheetWidth = MaterialNavigationDrawer.ContainerWidth;

    internal MaterialDismissibleNavigationDrawerNode(Func<bool> open, Action<bool> change, Func<int> selected,
        Action<int> select, MaterialNavigationEntry[] entries, Node content, Node? header, string? name,
        bool gesturesEnabled = true)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(content);
        _open = open;
        _change = change;
        _selected = selected;
        AddChild(Stack(content).AlignItems(Align.Stretch));
        _sheet = MaterialNavigationDrawer.Sheet(selected, select, entries, header, false, name, _destinations);
        AddChild(_sheet);
        _isOpen = open();
        ApplyInteractivity();
        Binding<bool>.Start(this, open, static (n, _) => ((MaterialDismissibleNavigationDrawerNode)n).Update());
        if (gesturesEnabled)
            this.Draggable(OnDrag, MaterialNavigationDrawerStyles.DragSlop);
        // Ours: the reference closes on Escape's release (KeyEventType.KeyUp); a desktop window acts on the press.
        this.OnControlKeyDown(e =>
        {
            if (e.Kind != KeyEventKind.Down || e.Handled || !_isOpen || e.Key.Named != NamedKey.Escape)
            {
                return;
            }
            _change(false);
            e.Handled = true;
        }, first: true);
        this.Clip();
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        WindowHost host = WindowHost!;
        _isOpen = _open();
        Animated<float> progress = Animated.Create(_isOpen ? 1f : 0f, host.Clock);
        _progress = progress;
        _frame = progress.Value;
        ApplyInteractivity();
        _effect = Effect.Start(() =>
        {
            // Source: NavigationDrawer.kt, DrawerState.animateTo allows the open spring's overshoot; the page and the sheet
            // move together, so no gap opens between them.
            _frame = Math.Max(0, progress.Value);
            _sheet.Visible(_isOpen || _frame > 0.001f);
            InvalidateLayout();
        });
        if (!_isOpen)
        {
            return;
        }
        _opener = host.FocusedNode;
        FocusDestination();
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _effect?.Dispose();
        _effect = null;
        _progress?.Stop();
        _progress = null;
        _opener = null;
    }

    private void Update()
    {
        if (_progress is null)
        {
            return;
        }
        bool opening = _open();
        if (_dragging || opening == _isOpen)
        {
            return;
        }
        Motion? settle = _settleAfterDrag ? MaterialNavigationDrawerStyles.DragSettle : null;
        bool focusWasInDrawer = FocusIsInDrawer();
        _isOpen = opening;
        if (opening)
        {
            _opener = WindowHost?.FocusedNode;
        }
        ApplyInteractivity();
        if (opening)
            FocusDestination();
        else if (focusWasInDrawer && _opener is { IsMounted: true, IsFocusable: true } opener)
            opener.Focus();

        Animate(opening, settle);
    }

    private void Animate(bool opening, Motion? settle)
    {
        if (_progress is not { } progress)
            return;
        float target = opening ? 1 : 0;
        if (WindowHost!.Clock.ReducesMotion)
            progress.SnapTo(target);
        else if (settle is { } motion)
            _ = progress.AnimateTo(target, motion);
        else
            // Source: NavigationDrawer.kt, DismissibleNavigationDrawer: openMotion is MotionSchemeKeyTokens.DefaultSpatial
            // and closeMotion FastEffects.
            _ = progress.AnimateTo(target, opening ? MaterialMotion.SpatialDefault : MaterialMotion.EffectsFast);
    }

    private void OnDrag(DragEventArgs e)
    {
        if (_progress is not { } progress)
            return;
        if (e.Phase == DragPhase.Started)
        {
            _dragging = true;
            progress.Stop();
            _dragBase = Math.Clamp(progress.Value, 0, 1);
            // The drag is measured from where it began, past the slop, as a Compose drag's first delta is.
            _dragOrigin = e.Total.X;
            return;
        }

        if (!_dragging)
            return;
        if (e.Phase == DragPhase.Moved)
        {
            // x is physical: it grows towards the end only in left-to-right layout.
            float moved = e.Total.X - _dragOrigin;
            float towardsEnd = IsRightToLeft ? -moved : moved;
            progress.SnapTo(Math.Clamp(_dragBase + (towardsEnd / Math.Max(1, _sheetWidth)), 0, 1));
            return;
        }

        _dragging = false;
        // Source: NavigationDrawer.kt, DrawerPositionalThreshold: half the distance between the anchors decides. A
        // cancelled drag goes back to the state the caller holds.
        bool target = e.Phase == DragPhase.Cancelled
            ? _open()
            : progress.Value >= MaterialNavigationDrawerStyles.PositionalThreshold;
        if (target != _open())
            _change(target);
        if (_open() == _isOpen)
        {
            // The caller kept its state, or the drawer was released nearer the state it was in: it settles back.
            Animate(_isOpen, MaterialNavigationDrawerStyles.DragSettle);
        }
        else
        {
            _settleAfterDrag = true;
            Update();
            _settleAfterDrag = false;
        }
    }

    private void ApplyInteractivity()
    {
        _sheet.Visible(_isOpen || _frame > 0.001f).Enabled(_isOpen).AccessibilityHidden(!_isOpen);
    }

    private bool FocusIsInDrawer()
    {
        for (Node? node = WindowHost?.FocusedNode; node is not null; node = node.Parent)
            if (node == _sheet)
            {
                return true;
            }
        return false;
    }

    private void FocusDestination()
    {
        int index = _selected();
        if ((uint)index < (uint)_destinations.Count && _destinations[index].Focus())
        {
            return;
        }
        foreach (Node destination in _destinations)
            if (destination.Focus())
            {
                return;
            }
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float minWidth = constraints.HasBoundedWidth ? constraints.MaxWidth : constraints.MinWidth;
        float minHeight = constraints.HasBoundedHeight ? constraints.MaxHeight : constraints.MinHeight;
        LayoutChild page = children[0];
        Size size = page.Measure(new Constraints(minWidth, constraints.MaxWidth, minHeight, constraints.MaxHeight));
        float width = Math.Min(MaterialNavigationDrawer.ContainerWidth, size.Width);
        _sheetWidth = width;
        page.Place(_frame * width, 0);
        if (children.Count > 1)
        {
            LayoutChild sheet = children[1];
            sheet.Measure(Constraints.Tight(new Size(width, size.Height)));
            sheet.Place((_frame - 1) * width, 0);
        }
        return size;
    }
}

using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A caller-controlled modal sheet. Dispose or close it to dismiss.</summary>
public sealed class MaterialSheetSession : IDisposable
{
    private static readonly RelativeCornerRadii s_bottomCorners = new(
        MaterialSheetLayoutMetrics.CornerRadius, MaterialSheetLayoutMetrics.CornerRadius, 0, 0);
    private static readonly RelativeCornerRadii s_sideCorners = new(
        MaterialSheetLayoutMetrics.SideCornerRadius, 0, 0, MaterialSheetLayoutMetrics.SideCornerRadius);

    private readonly WindowHost _host;
    private readonly MaterialModalSheetLayout _overlay;
    private readonly MaterialBottomSheetState _state;
    private readonly Action? _onDismiss;
    private readonly Node? _returnFocus;
    private readonly Node _content;
    private readonly ScrollViewNode _scroll;
    private bool _closed;
    private bool _notify = true;

    private MaterialSheetSession(WindowHost host, MaterialModalSheetLayout overlay, MaterialBottomSheetState state,
        Action? onDismiss, Node content, ScrollViewNode scroll)
    {
        _host = host;
        _overlay = overlay;
        _state = state;
        _onDismiss = onDismiss;
        _returnFocus = host.FocusedNode ?? host.LastFocused;
        _content = content;
        _scroll = scroll;
    }

    /// <summary>Whether the sheet has not yet completed dismissal, including while its exit transition runs.</summary>
    public bool IsOpen => !_closed;

    /// <summary>The value the sheet has settled on.</summary>
    public MaterialSheetValue CurrentValue => _state.CurrentValue;

    /// <summary>The value the sheet is heading for.</summary>
    public MaterialSheetValue TargetValue => _state.TargetValue;

    /// <summary>Whether the sheet has a partially expanded anchor, which a bottom sheet has unless it was shown without one.</summary>
    public bool HasPartiallyExpandedState => _state.HasPartiallyExpandedState;

    /// <summary>Opens the sheet fully.</summary>
    /// <exception cref="InvalidOperationException">The sheet has been dismissed.</exception>
    public void Expand()
    {
        ThrowIfClosed();
        _state.Expand();
    }

    /// <summary>Moves the sheet to its partially expanded anchor.</summary>
    /// <exception cref="InvalidOperationException">The sheet has been dismissed, or has no partially expanded value.</exception>
    public void PartialExpand()
    {
        ThrowIfClosed();
        _state.PartialExpand();
    }

    /// <summary>Reverses an in-progress dismissal while retaining the same modal content and focus scope.</summary>
    /// <remarks>Throws after dismissal has completed and the content has been detached.</remarks>
    public void Reopen()
    {
        if (_closed)
            throw new InvalidOperationException("A completed sheet session cannot be reopened.");
        _state.Show();
    }

    /// <summary>Starts an animated dismissal and invokes the dismiss callback once after the exit completes.</summary>
    /// <remarks>Completion is asynchronous when motion is enabled; the modal overlay remains mounted and owns input and focus until then. When the host clock reduces motion, dismissal completes synchronously.</remarks>
    // Source: ModalBottomSheet.kt, animateToDismiss: sheetState.hide(), then onDismissRequest once it is not visible.
    public void Close()
    {
        if (!_closed)
            _state.Hide();
    }

    /// <summary>Dismisses the sheet without invoking the dismiss callback.</summary>
    public void Dispose()
    {
        _notify = false;
        Finish();
    }

    private void ThrowIfClosed()
    {
        if (_closed)
            throw new InvalidOperationException("The sheet has been dismissed.");
    }

    /// <summary>
    /// What Escape asks for, which is the reference's Back: a fully open sheet steps down to its partially expanded
    /// anchor first, and any other is dismissed.
    /// </summary>
    // Source: ModalBottomSheet.kt, settleToDismiss.
    private void SettleToDismiss()
    {
        if (_state.CurrentValue == MaterialSheetValue.Expanded && _state.HasPartiallyExpandedState)
            _state.PartialExpand();
        else
            Close();
    }

    /// <summary>What a press on the scrim does: dismiss, unless the caller keeps the sheet.</summary>
    // Ours: the reference's scrim takes no focus, and nor does this one, but a press on it clears the window's focus
    // before its click. A sheet the caller keeps gives focus back to what had it in the sheet.
    private void DismissFromScrim()
    {
        Node? had = _host.LastFocused;
        Close();
        MaterialOverlay.KeepFocus(_host, _overlay, had, stays: !_closed && _state.TargetValue != MaterialSheetValue.Hidden);
    }

    /// <summary>What a press on the drag handle does.</summary>
    // Source: BottomSheet.kt, BottomSheetImpl, the handle's clickable: Expanded -> animateToDismiss(),
    // PartiallyExpanded -> expand(), else show().
    private void OnHandleClick()
    {
        switch (_state.CurrentValue)
        {
            case MaterialSheetValue.Expanded:
                Close();
                break;
            case MaterialSheetValue.PartiallyExpanded:
                _state.Expand();
                break;
            default:
                _state.Show();
                break;
        }
    }

    private void OnValueChanged()
    {
        if (_state.CurrentValue == MaterialSheetValue.Hidden && _state.TargetValue == MaterialSheetValue.Hidden)
            Finish();
    }

    private void Finish()
    {
        if (_closed)
            return;
        _closed = true;
        _state.ValueChanged -= OnValueChanged;
        _overlay.Release();
        MaterialOverlay.Remove(_host, _overlay);
        _scroll.Detach(_content);
        if (_returnFocus is { IsMounted: true, IsFocusable: true })
            _returnFocus.Focus();
        if (_notify)
            _onDismiss?.Invoke();
    }

    internal static MaterialSheetSession Show(WindowHost host, Node content, SheetEdge edge, string? name, Action? onDismiss,
        bool? rightToLeft = null, MaterialPolygon? shape = null, bool skipPartiallyExpanded = false,
        MaterialModalSheetOptions options = default)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(content);
        if (name is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
        string Name() => name ?? (edge == SheetEdge.Bottom ? MaterialText.BottomSheetPaneTitle : MaterialText.SideSheet);
        float maximumWidth = options.MaxWidth is { } width ? width
            : edge == SheetEdge.Bottom ? MaterialBottomSheet.MaximumWidth
            : MaterialSideSheet.MaximumWidth;
        // Source: ModalBottomSheet.kt, ModalBottomSheet: rememberBottomSheetState(initialValue = Hidden), whose enabled
        // values are Hidden, PartiallyExpanded and Expanded. Ours: a side sheet, which the reference does not have, is
        // either open or hidden.
        var state = new MaterialBottomSheetState(MaterialSheetValue.Hidden,
            skipPartiallyExpanded: skipPartiallyExpanded || edge == SheetEdge.Side, skipHiddenState: false,
            options.ConfirmHide);
        var transition = new MaterialModalSheetLayout(edge, maximumWidth, rightToLeft, host, state);

        MaterialSheetSession? session = null;
        // Source: ModalBottomSheet.kt, Scrim(onClick = if (properties.shouldDismissOnClickOutside) animateToDismiss
        // else null), and animateToDismiss: confirmValueChange(Hidden) first, which Hide asks.
        Node scrim = BuildScrim(Name, transition, options.KeepsOnClickOutside ? null : () => session?.DismissFromScrim());
        ScrollViewNode scroll = ScrollView(content, ScrollAxes.Vertical);
        Node? handle = edge != SheetEdge.Bottom || options.HidesDragHandle ? null
            : ModalDragHandle(state, () => session?.OnHandleClick(), () => session?.Close(), !options.GesturesDisabled);
        Node panel = Surface(content, maximumWidth, edge, scroll, handle, shape, modal: true)
            .TestId(edge == SheetEdge.Bottom ? "material-bottom-sheet" : "material-side-sheet");
        // Source: BottomSheet.kt, BottomSheetImpl: gesturesEnabled gates the nested scroll connection, the
        // anchoredDraggable and the handle's semantic actions; the handle's click stays.
        if (!options.GesturesDisabled)
            AttachDrag(panel, state, edge, rightToLeft);
        transition.SetChildren(scrim, panel);

        transition.FocusScope(contain: true).TestId("material-sheet-overlay")
            .Role(SemanticRole.Dialog).Semantics(s => s.Name(Name()).Modal(true));
        transition.OnControlKeyDown(e =>
        {
            // Source: ModalBottomSheetProperties.shouldDismissOnBackPress; Escape is the desktop's Back.
            if (e.Kind == KeyEventKind.Down && e.Key.Named == NamedKey.Escape && !options.KeepsOnEscape)
            {
                session?.SettleToDismiss();
                e.Handled = true;
            }
        }, first: true);

        session = new MaterialSheetSession(host, transition, state, onDismiss, content, scroll);
        state.ValueChanged += session.OnValueChanged;
        MaterialOverlay.Show(host, transition);
        // Source: ModalBottomSheet.kt, ModalBottomSheet: LaunchedEffect(sheetState) { sheetState.show() }.
        state.Show();
        FocusInitial(content, panel);
        return session;
    }

    /// <summary>The scrim is the sheet's close action, described as one: "Close sheet".</summary>
    // Source: Scrim.kt, Scrim: a tap closes, the alpha is coerced to 0..1, and the scrim takes no focus: it is a click
    // action with a description for assistive technology. ModalBottomSheet.kt passes Strings.CloseSheet as that
    // description. Ours: the wording, which names the sheet; the reference's string is a platform resource.
    private static Node BuildScrim(Func<string> name, MaterialModalSheetLayout transition, Action? close)
    {
        Node scrim = Stack().Background(MaterialColors.Scrim)
            .Opacity(() => Math.Clamp(transition.ScrimAlpha.Value, 0, 1) * MaterialColors.ScrimOpacity)
            .TestId("material-sheet-scrim");
        // Source: Scrim.kt: without onClick the scrim has neither the click nor its description. The modal layer still
        // keeps presses from the page.
        if (close is null)
            return scrim.AccessibilityHidden();
        return scrim.Clickable(close)
            .Focusable(false).TabStop(false)
            .Role(SemanticRole.Button)
            .DefaultName(() => MaterialText.ClosePanel(name()));
    }

    /// <summary>Puts focus on the first focusable control of the content, or on the sheet when it has none.</summary>
    private static void FocusInitial(Node content, Node panel)
    {
        if (!FocusFirstFocusable(content))
            panel.Focus();
    }

    private static bool FocusFirstFocusable(Node node)
    {
        if (!node.IsVisible || !node.IsEffectivelyEnabled)
            return false;
        if (node.IsFocusable && node.Focus())
            return true;
        foreach (Node child in node.Children)
        {
            if (FocusFirstFocusable(child))
                return true;
        }

        return false;
    }

    /// <summary>
    /// The drag handle a bottom sheet shows at its top edge: a 32 by 4 dp bar in OnSurfaceVariant with 22 dp above and
    /// below it.
    /// </summary>
    // Source: SheetDefaults.kt, BottomSheetDefaults.DragHandle: SheetBottomTokens.DockedDragHandleWidth (32.dp) by
    // DockedDragHandleHeight (4.dp), DockedDragHandleColor (OnSurfaceVariant), MaterialTheme.shapes.extraLarge, which on
    // a 4 dp bar is a pill, and DragHandleVerticalPadding (22.dp).
    internal static Node DragHandle()
    {
        Node bar = Stack().Width(32).Height(4).CornerRadius(MaterialCorners.Full)
            .Background(MaterialColors.OnSurfaceVariant)
            .AccessibilityHidden();
        return Stack(bar).Width(32).Height(MaterialSheetLayoutMetrics.HandleSize).AlignItems(Align.Center)
            .TestId("material-sheet-drag-handle");
    }

    /// <summary>
    /// The handle as the button the reference makes it: a press steps the sheet, and assistive technology is offered the
    /// moves by name.
    /// </summary>
    // Source: BottomSheet.kt, BottomSheetImpl: DragHandleWithTooltip(Modifier.clickable { ... }.semantics { dismiss;
    // expand when partially expanded, collapse when the sheet has a partially expanded state }), and SheetDefaults.kt,
    // DragHandleWithTooltip: a plain tooltip with the handle's description. Ours: the wording of the description and of
    // the three actions; the reference's strings are platform resources.
    private static Node ModalDragHandle(MaterialBottomSheetState state, Action click, Action dismiss, bool gestures)
    {
        Node handle = new MaterialRipple(MaterialColors.OnSurfaceVariant).Wrap(DragHandle())
            .Clickable(click).ClicksOnEnter().Focusable()
            .Role(SemanticRole.Button).DefaultName(static () => MaterialText.BottomSheetDragHandleDescription)
            .ToolTip(static () => Text(static () => MaterialText.BottomSheetDragHandleDescription).Wrap())
            .TestId("material-sheet-drag-handle-button");
        if (!gestures)
            return handle;
        handle.AccessibleAction(static () => MaterialText.BottomSheetDismissDescription, dismiss)
            .AccessibleAction(static () => MaterialText.BottomSheetExpandDescription, () =>
            {
                if (state.CurrentValue == MaterialSheetValue.PartiallyExpanded)
                    state.Expand();
            });
        if (!state.SkipPartiallyExpanded)
        {
            handle.AccessibleAction(static () => MaterialText.BottomSheetPartialExpandDescription, () =>
            {
                if (state.CurrentValue != MaterialSheetValue.PartiallyExpanded && state.HasPartiallyExpandedState)
                    state.PartialExpand();
            });
        }

        return handle;
    }

    internal static Node Surface(Node content, float maxWidth, SheetEdge edge = SheetEdge.Side,
        ScrollViewNode? scroll = null, Node? handle = null, MaterialPolygon? shape = null, bool modal = false)
    {
        // Ours: the reference's sheet content is a plain Column; here it scrolls, so a sheet taller than its window can
        // still be read to its end.
        scroll ??= ScrollView(content, ScrollAxes.Vertical);
        scroll.Focusable(false).TestId("material-sheet-scroll");
        var layout = new MaterialSheetSurfaceLayout(scroll, handle, maxWidth, modal ? edge : null) { Shape = shape };
        Node surface = ShapeSurface(layout, edge, shape);
        surface.Focusable().TabStop(false).TestId("material-sheet-surface");
        return surface;
    }

    /// <summary>Rounds the edge that faces the page when the sheet has no polygon of its own.</summary>
    private static Node ShapeSurface(Node surface, SheetEdge edge, MaterialPolygon? shape)
    {
        if (shape is not null)
            return surface;
        // Source: SheetDefaults.kt, BottomSheetDefaults.ExpandedShape and ContainerColor. Ours: the reference has no side
        // sheet, so its shape is the official spec's: the edge that faces the page is rounded and the edge on the window
        // is square, where a bottom sheet rounds its top pair instead.
        return surface.Background(MaterialColors.SurfaceContainerLow)
            .CornerRadius(edge == SheetEdge.Bottom ? s_bottomCorners : s_sideCorners);
    }

    /// <summary>Lets the whole sheet be dragged along the axis it moves on, as the reference's anchoredDraggable does.</summary>
    internal static void AttachDrag(Node surface, MaterialBottomSheetState state, SheetEdge edge, bool? rightToLeft)
    {
        // Ours: a press that moves less than this stays a click on whatever is under it, the handle included. The
        // reference takes its touch slop from the platform's view configuration.
        const float Slop = 4;
        if (edge == SheetEdge.Bottom)
            surface.NestedScroll(new SheetConnection(state));
        // Ours: the handle, non-scrolling content and a mouse still drag the surface directly.
        surface.Draggable(e =>
        {
            if (e.Phase == DragPhase.Started)
                state.BeginDrag(e.Timestamp);
            if (e.Phase != DragPhase.Cancelled)
                state.DragBy(Opening(e.Delta));
            if (e.Phase == DragPhase.Ended)
                state.EndDrag(Opening(e.Velocity), e.Timestamp);
            else if (e.Phase == DragPhase.Cancelled)
                state.CancelDrag();
        }, threshold: Slop, axis: edge == SheetEdge.Bottom ? Orientation.Vertical : Orientation.Horizontal);

        // Up opens a bottom sheet. A side sheet opens towards the page, even in a mirrored layout.
        float Opening(Point movement) => edge == SheetEdge.Bottom ? -movement.Y
            : (rightToLeft ?? surface.IsRightToLeft) ? movement.X : -movement.X;
    }

    // Source: SheetDefaults.kt, ConsumeSwipeWithinBottomSheetBoundsNestedScrollConnection.
    // Lift the sheet before its list, then follow a downward pull only after the list reaches its start.
    private sealed class SheetConnection(MaterialBottomSheetState state) : NestedScrollConnection
    {
        private bool _dragging;

        public override Point OnPreScroll(Point available, NestedScrollSource source) =>
            source == NestedScrollSource.Drag && available.Y < 0 ? Move(available.Y) : default;

        public override Point OnPostScroll(Point consumed, Point available, NestedScrollSource source) =>
            source == NestedScrollSource.Drag ? Move(available.Y) : default;

        private Point Move(float delta)
        {
            if (!state.CanDragBy(-delta))
                return default;
            if (!_dragging)
            {
                state.BeginDrag();
                _dragging = true;
            }
            return new Point(0, -state.DragBy(-delta));
        }

        public override Point OnPreFling(Point available)
        {
            if (!_dragging)
                return default;
            if (available.Y < 0 && state.CanDragBy(-available.Y))
                return Finish(available.Y);
            if (state.FullyOpen)
                Finish(0); // Fully open. Let the list coast with the whole velocity.
            return default;
        }

        public override Point OnPostFling(Point consumed, Point available) =>
            _dragging ? Finish(available.Y) : default;

        private Point Finish(float velocity)
        {
            _dragging = false;
            state.EndDrag(-velocity);
            return new Point(0, velocity);
        }

        public override void OnCancel()
        {
            if (!_dragging)
                return;
            _dragging = false;
            state.CancelDrag();
        }
    }
}

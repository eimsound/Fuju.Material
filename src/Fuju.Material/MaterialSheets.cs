using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A sheet surface that can be dragged: the layout it pulls while it moves and, through the sheet's own dismiss
/// action, where it goes when it is thrown away. A surface built without one shows no drag handle and does not move.
/// </summary>
internal readonly struct MaterialSheetDrag
{
    public MaterialSheetDrag(MaterialModalSheetLayout host) => Host = host;

    /// <summary>The layout the surface sits in, which follows the drag.</summary>
    public MaterialModalSheetLayout Host { get; }
}

/// <summary>Measurements the bottom and side sheets share, in logical pixels.</summary>
internal static class SheetMetrics
{
    /// <summary>The tallest a sheet grows; a taller window leaves the rest to the page or the scrim.</summary>
    public const float MaximumHeight = 720;

    /// <summary>The square target of a drag handle, and the height of the header row that holds the sheet's controls.</summary>
    public const float HandleSize = 48;

    /// <summary>How far a sheet's controls sit from its edges.</summary>
    public const float EdgeInset = 16;

    /// <summary>The corner radius of a bottom sheet, square where it meets the bottom edge.</summary>
    public const float CornerRadius = 28;

    /// <summary>The corner radius of a side sheet.</summary>
    public const float SideCornerRadius = 16;
}

/// <summary>Material 3 modal bottom sheet surface and dismissal behavior.</summary>
public static class MaterialBottomSheet
{
    /// <summary>Maximum width of a modal bottom sheet.</summary>
    public const float MaximumWidth = 640;
    /// <summary>Creates a standard bottom sheet alongside the caller's content.</summary>
    /// <remarks>
    /// The sheet's stops are measured against the height it is given: its peek stop is <see
    /// cref="MaterialSheetMetrics.PeekHeight"/> (56 dp, SheetDefaults' SheetPeekHeight) and its expanded stop is <see
    /// cref="MaterialSheetMetrics.ExpandedShare"/> of it, so give it a bounded height (<c>.Height(360)</c>, a stretched
    /// row, a window-sized region). In an unbounded column it can only be as tall as its own content and the stops
    /// coincide, so the handle has nothing to move. Dragging the handle resizes the sheet freely and leaves it where it
    /// is released, so it can rest part way open; a tap switches between the two stops.
    /// </remarks>
    /// <param name="content">The page the sheet rises over.</param>
    /// <param name="sheet">The sheet's own content, which scrolls inside it.</param>
    /// <param name="onClose">Closes the sheet.</param>
    /// <param name="state">The sheet's stop and height, if the caller keeps it; a new one otherwise.</param>
    /// <param name="metrics">How tall each stop is; the Material measurements when omitted.</param>
    public static Node Standard(Node content, Node sheet, Action onClose, MaterialBottomSheetState? state = null, MaterialSheetMetrics? metrics = null)
    {
        ArgumentNullException.ThrowIfNull(content); ArgumentNullException.ThrowIfNull(sheet); ArgumentNullException.ThrowIfNull(onClose);
        state ??= new MaterialBottomSheetState();
        metrics ??= MaterialSheetMetrics.Default;
        // Ours: the shared handle is the button that cycles the sheet's stops, so the resize affordance has a keyboard
        // alternative, which the accessibility guidance asks for. One gesture carries it — the layout below turns a
        // press that stays put into a stop change and a press that moves into a resize — so it carries no click of its
        // own, which would fire on the release of a drag and undo it.
        Node handle = MaterialSheetSession.DragHandle().Focusable().Role(SemanticRole.Button)
            .AccessibleName("Expand bottom sheet").TestId("material-bottom-sheet-handle");
        Node close = Stack(Text("Close").TextStyle(MaterialTypography.LabelLarge)).MinHeight(SheetMetrics.HandleSize)
            .Padding(new Insets(12, 8)).Clickable(onClose)
            .Focusable().Role(SemanticRole.Button).AccessibleName("Close Bottom sheet").TestId("material-sheet-close");
        // The body scrolls inside the sheet, so what a peek stop hides can be reached and nothing spills past the
        // panel's own edge — Material's standard sheet scrolls its content the same way.
        Node body = ScrollView(sheet, ScrollAxes.Vertical).ScrollBars(false).TestId("material-standard-sheet-scroll");
        // Clipped: the panel is as tall as its stop, and a hidden sheet takes no height at all, so without the clip the
        // top of its header kept painting where the panel used to begin.
        var panel = new MaterialStandardBottomPanel(body, handle, close, state)
            .Background(MaterialColors.SurfaceContainerLow)
            .CornerRadius(new RelativeCornerRadii(SheetMetrics.CornerRadius, SheetMetrics.CornerRadius, 0, 0))
            .Clip().TestId("material-sheet-surface");
        panel.Role(SemanticRole.Dialog).Semantics(s => s.Name("Bottom sheet").Modal(false));
        return new MaterialStandardBottomLayout(content, panel, MaximumWidth, state, handle, metrics.Value);
    }
    /// <summary>Shows a modal bottom sheet over the current window and returns a handle to close it.</summary>
    /// <param name="host">The window to show it over.</param>
    /// <param name="content">The sheet's content, which scrolls inside it.</param>
    /// <param name="accessibleName">The dialog's name.</param>
    /// <param name="onDismiss">Runs once the sheet has closed.</param>
    /// <param name="metrics">How far a drag must retract the sheet to dismiss it; the Material measurements when omitted.</param>
    public static MaterialSheetSession Show(WindowHost host, Node content, string accessibleName = "Bottom sheet", Action? onDismiss = null, MaterialSheetMetrics? metrics = null)
    {
        ArgumentNullException.ThrowIfNull(host); ArgumentNullException.ThrowIfNull(content);
        return MaterialSheetSession.Show(host, content, SheetEdge.Bottom, accessibleName, onDismiss, metrics: metrics);
    }
}

internal sealed class MaterialStandardBottomPanel : Layout
{
    private const int HandleIndex = 0, CloseIndex = 1, BodyIndex = 2;
    private readonly MaterialBottomSheetState _state;

    public MaterialStandardBottomPanel(Node body, Node handle, Node close, MaterialBottomSheetState state)
    {
        _state = state;
        AddChild(handle);
        AddChild(close);
        AddChild(body);
        handle.OnControlKeyDown(OnHandleKey, first: true);
        handle.TestId("material-bottom-sheet-handle");
    }

    /// <summary>
    /// The keyboard's half of the handle's gesture, which is ours rather than the reference's — Compose draws the
    /// handle as a decoration: the arrow in the sheet's direction expands it and the opposite one collapses it, while
    /// Enter and Space switch stops.
    /// </summary>
    private void OnHandleKey(KeyEventArgs e)
    {
        if (e.Kind != KeyEventKind.Down)
            return;

        switch (e.Key.Named)
        {
            case NamedKey.ArrowUp:
                _state.SetExpanded(true);
                break;
            case NamedKey.ArrowDown:
                _state.SetExpanded(false);
                break;
            case NamedKey.Enter:
                _state.Toggle();
                break;
            default:
                if (e.Key != Key.Space)
                    return;
                _state.Toggle();
                break;
        }

        e.Handled = true;
    }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // The panel is content-sized when nothing bounds its height — a gallery column does not — and takes what it is
        // given when something does, up to its own maximum. Reading MaxHeight without that check made the panel
        // infinite in an unbounded column and pushed it out of the window.
        Size body = children[BodyIndex].Measure(constraints);
        float rowHeight = Math.Min(SheetMetrics.HandleSize, constraints.HasBoundedHeight ? constraints.MaxHeight : SheetMetrics.HandleSize);
        float naturalHeight = Math.Min(SheetMetrics.MaximumHeight, rowHeight + body.Height);
        float width = constraints.HasBoundedWidth ? constraints.MaxWidth : body.Width;
        float height = constraints.HasBoundedHeight ? Math.Min(constraints.MaxHeight, naturalHeight) : naturalHeight;
        Size size = constraints.Constrain(new Size(width, height));
        // The handle is a centred square target and the close button hugs its label at the trailing edge, so a press
        // between them is a press on the sheet rather than on either control.
        rowHeight = Math.Min(SheetMetrics.HandleSize, height);
        children[HandleIndex].Measure(Constraints.Tight(new Size(Math.Min(SheetMetrics.HandleSize, width), rowHeight)));
        children[HandleIndex].Place((width - children[HandleIndex].Size.Width) / 2, 0);
        children[CloseIndex].Measure(new Constraints(0, Math.Max(0, width - 2 * SheetMetrics.EdgeInset - SheetMetrics.HandleSize), 0, rowHeight));
        children[CloseIndex].Place(width - SheetMetrics.EdgeInset - children[CloseIndex].Size.Width, 0);
        float bodyHeight = Math.Max(0, height - rowHeight);
        children[BodyIndex].Measure(new Constraints(width, width, 0, bodyHeight));
        children[BodyIndex].Place(0, rowHeight);
        return size;
    }
}

/// <summary>Observable two-stop state for a standard bottom sheet.</summary>
public sealed class MaterialBottomSheetState
{
    private float _fraction;
    private bool _hidden;

    /// <summary>Creates the state of a standard sheet.</summary>
    /// <param name="allowHidden">
    /// Whether the sheet may be <see cref="MaterialSheetValue.Hidden"/>, which the reference calls
    /// <c>skipHiddenState</c> the other way round: <see langword="true"/> unless a sheet is never out of the way.
    /// </param>
    public MaterialBottomSheetState(bool allowHidden = true) => AllowHidden = allowHidden;

    /// <summary>Whether <see cref="MaterialSheetValue.Hidden"/> is one of this sheet's stops.</summary>
    public bool AllowHidden { get; }

    /// <summary>Where the sheet rests: hidden, somewhere between its peek height and its expanded stop, or fully open.</summary>
    public MaterialSheetValue Value =>
        _hidden ? MaterialSheetValue.Hidden
        : _fraction >= 1 - 0.0005f ? MaterialSheetValue.Expanded
        : MaterialSheetValue.PartiallyExpanded;

    /// <summary>
    /// How far the sheet is between its peek stop (0) and its expanded stop (1). A drag leaves it wherever it is
    /// released, so this is not always 0 or 1.
    /// </summary>
    public float Fraction => _fraction;

    /// <summary>Whether the sheet is nearer its expanded stop than its peek stop, which decides what a tap does.</summary>
    public bool IsExpanded => !_hidden && _fraction >= 0.5f;

    /// <summary>Runs whenever <see cref="Fraction"/> changes, for the height the sheet draws while it is dragged.</summary>
    internal event Action<float>? FractionChanged;

    /// <summary>Runs when the sheet leaves for, or returns from, being out of the way.</summary>
    internal event Action<bool>? HiddenChanged;

    /// <summary>Moves the sheet to a fraction of the way between its stops, which is how a drag resizes it.</summary>
    /// <param name="fraction">0 at the peek stop, 1 at the expanded one.</param>
    public void SetFraction(float fraction)
    {
        fraction = Math.Clamp(fraction, 0, 1);
        if (MathF.Abs(fraction - _fraction) < 0.0005f)
            return;
        _fraction = fraction;
        FractionChanged?.Invoke(fraction);
    }

    /// <summary>
    /// Moves the sheet to a named stop: hidden takes it out of the way, partially expanded returns it to its peek height,
    /// and expanded opens it fully. Each is animated, and the stops are the anchors the reference names.
    /// </summary>
    /// <param name="value">The stop to rest at.</param>
    /// <returns><see langword="false"/> when the stop is hidden and <see cref="AllowHidden"/> is false.</returns>
    public bool SetValue(MaterialSheetValue value)
    {
        switch (value)
        {
            case MaterialSheetValue.Hidden:
                if (!AllowHidden)
                    return false;
                SetHidden(true);
                return true;
            case MaterialSheetValue.Expanded:
                SetHidden(false);
                SetFraction(1);
                return true;
            default:
                SetHidden(false);
                SetFraction(0);
                return true;
        }
    }

    /// <summary>Changes the selected stop.</summary>
    /// <param name="expanded">Whether the sheet settles at its expanded stop.</param>
    public void SetExpanded(bool expanded) => SetValue(expanded ? MaterialSheetValue.Expanded : MaterialSheetValue.PartiallyExpanded);

    /// <summary>Switches between the peek and expanded stops, returning a hidden sheet to its expanded stop.</summary>
    public void Toggle() => SetExpanded(_hidden || !IsExpanded);

    private void SetHidden(bool hidden)
    {
        if (_hidden == hidden)
            return;
        _hidden = hidden;
        HiddenChanged?.Invoke(hidden);
    }
}

/// <summary>
/// One drag of a sheet, measured along the axis it moves on: how far the pointer has pulled it away from the edge, and
/// whether it moved at all.
/// </summary>
/// <remarks>
/// Both the standard sheet's handle and the modal sheet's surface drag through this, and both keep the height they were
/// released at instead of settling on a stop, which is ours rather than the reference's anchor settling. Neither reads
/// the pointer's speed: the reference dismisses on its velocity threshold, but on a desktop mouse an ordinary drag
/// passes 125 dp/s, which threw sheets away that were only being nudged.
/// </remarks>
internal sealed class SheetDrag
{
    private float _startPosition;

    /// <summary>How far the pointer has pulled the sheet away from its edge, in logical pixels.</summary>
    public float Travel { get; private set; }

    /// <summary>Whether the pointer moved at all, so a press that stayed put reads as a tap.</summary>
    public bool Moved { get; private set; }

    /// <summary>The fraction of the way from the peek stop to the expanded one that the drag started at.</summary>
    public float StartFraction { get; private set; }

    /// <summary>Begins a drag.</summary>
    /// <param name="fraction">The fraction the sheet is at now, which a resize measures its movement against.</param>
    /// <param name="position">The pointer, measured away from the sheet's edge.</param>
    public void Start(float fraction, float position)
    {
        StartFraction = fraction;
        _startPosition = position;
        Travel = 0;
        Moved = false;
    }

    /// <summary>Takes the pointer's next position.</summary>
    /// <param name="position">The pointer, measured away from the sheet's edge.</param>
    public void Move(float position)
    {
        Moved = true;
        Travel = position - _startPosition;
    }
}

/// <summary>Reserves vertical room for a standard bottom sheet while keeping the primary content usable.</summary>
internal sealed class MaterialStandardBottomLayout : Layout
{
    /// <summary>The shortest the expanded stop gets, so a short region still leaves the handle somewhere to go.</summary>
    private const float MinimumExpanded = 144;

    private readonly float _maxWidth;
    private readonly MaterialBottomSheetState _state;
    private readonly MaterialSheetMetrics _metrics;
    private float _heightProgress;
    private Animated<float>? _height;
    private Effect? _heightEffect;
    private float _hiddenProgress;
    private Animated<float>? _hidden;
    private Effect? _hiddenEffect;
    private bool _dragging;
    private float _peek;
    private float _expanded;

    /// <summary>How tall the sheet is between its two stops, which is what a drag's travel is a share of.</summary>
    private float Range => MathF.Max(1, _expanded - _peek);

    public MaterialStandardBottomLayout(Node content, Node panel, float maxWidth, MaterialBottomSheetState state, Node handle, MaterialSheetMetrics metrics)
    {
        _maxWidth = maxWidth;
        _state = state;
        _metrics = metrics;
        AddChild(content);
        AddChild(panel);
        AttachHandleDrag(handle);
    }

    /// <summary>
    /// Dragging the handle resizes the sheet as the pointer moves and leaves it at the height it was released at, so a
    /// sheet can rest part way open; a press that stays on the handle switches between the two stops instead.
    /// </summary>
    private void AttachHandleDrag(Node handle)
    {
        var drag = new SheetDrag();
        handle.Draggable(e =>
        {
            switch (e.Phase)
            {
                case DragPhase.Started:
                    drag.Start(_state.Fraction, e.WindowPosition.Y);
                    _dragging = true;
                    break;
                case DragPhase.Moved:
                    drag.Move(e.WindowPosition.Y);
                    // The sheet is as tall as its stops allow, so a fraction of the way between them is the height the
                    // drag asks for: pulling the handle up grows the sheet as the pointer moves.
                    _state.SetFraction(drag.StartFraction - (drag.Travel / Range));
                    break;
                case DragPhase.Ended:
                    _dragging = false;
                    // Ours, against the reference: Compose settles a released drag on its nearest anchor; here the sheet
                    // keeps the height it was dragged to, so a sheet can be left part way open. A press that never moved
                    // is still a tap that switches stops.
                    if (!drag.Moved)
                        _state.Toggle();
                    break;
                case DragPhase.Cancelled:
                    _dragging = false;
                    break;
            }
        });
    }

    protected override void OnMount()
    {
        _heightProgress = _state.Fraction;
        _height = Animated.Create(_heightProgress, WindowHost?.Clock);
        _hiddenProgress = _state.Value == MaterialSheetValue.Hidden ? 1 : 0;
        _hidden = Animated.Create(_hiddenProgress, WindowHost?.Clock);
        _state.FractionChanged += SetFraction;
        _state.HiddenChanged += SetHidden;
        _heightEffect = Effect.Start(() => { _heightProgress = _height!.Value; InvalidateLayout(); });
        _hiddenEffect = Effect.Start(() => { _hiddenProgress = _hidden!.Value; InvalidateLayout(); });
    }

    protected override void OnUnmount()
    {
        _state.FractionChanged -= SetFraction;
        _state.HiddenChanged -= SetHidden;
        _heightEffect?.Dispose();
        _heightEffect = null;
        _hiddenEffect?.Dispose();
        _hiddenEffect = null;
        _height?.Stop();
        _height = null;
        _hidden?.Stop();
        _hidden = null;
    }

    /// <summary>
    /// Takes the sheet out of the way, or brings it back, by animating the height it takes: the reference slides a hidden
    /// sheet below the edge, which leaves the same nothing behind.
    /// </summary>
    private void SetHidden(bool hidden)
    {
        float target = hidden ? 1 : 0;
        if (_hidden is null)
        {
            _hiddenProgress = target;
            InvalidateLayout();
            return;
        }

        if (WindowHost?.Clock.ReducesMotion == true)
        {
            _hidden.SnapTo(target);
            _hiddenProgress = target;
            InvalidateLayout();
            return;
        }

        _ = _hidden.AnimateTo(target, MaterialMotion.SpatialDefault);
    }

    /// <summary>
    /// Draws the fraction the state now has: a drag follows it exactly, and a stop chosen by a tap, the keyboard or the
    /// application springs to it.
    /// </summary>
    private void SetFraction(float fraction)
    {
        if (_height is null)
        {
            _heightProgress = fraction;
            InvalidateLayout();
            return;
        }

        if (_dragging || WindowHost?.Clock.ReducesMotion == true)
        {
            _height.SnapTo(fraction);
            _heightProgress = fraction;
            InvalidateLayout();
            return;
        }

        _ = _height.AnimateTo(fraction, MaterialMotion.SpatialFast);
    }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size content = children[0].Measure(constraints);
        Size panelNatural = children[1].Measure(constraints);
        float width = constraints.HasBoundedWidth ? constraints.MaxWidth : Math.Max(content.Width, _maxWidth);
        float height = constraints.HasBoundedHeight ? constraints.MaxHeight : content.Height + panelNatural.Height;
        Size size = constraints.Constrain(new Size(width, height));
        float panelWidth = Math.Min(size.Width, _maxWidth);
        children[0].Measure(new Constraints(size.Width, size.Width, size.Height, size.Height));
        children[0].Place(0, 0);
        float expandedHeight = Math.Min(size.Height, Math.Max(MinimumExpanded, size.Height * _metrics.ExpandedShare));
        float peekHeight = Math.Min(expandedHeight, Math.Max(0, _metrics.PeekHeight));
        _expanded = expandedHeight;
        _peek = peekHeight;
        float panelHeight = (peekHeight + (expandedHeight - peekHeight) * Math.Clamp(_heightProgress, 0, 1))
            * (1 - Math.Clamp(_hiddenProgress, 0, 1));
        children[1].Measure(Constraints.Tight(new Size(panelWidth, panelHeight)));
        children[1].Place((size.Width - panelWidth) / 2, Math.Max(0, size.Height - panelHeight));
        return size;
    }
}

/// <summary>Material 3 side sheet variants.</summary>
public static class MaterialSideSheet
{
    /// <summary>Maximum width of a side sheet.</summary>
    public const float MaximumWidth = 400;
    /// <summary>Creates a standard side sheet alongside the caller's content.</summary>
    public static Node Standard(Node content, Node sheet, Action onClose, bool? rightToLeft = null)
    {
        ArgumentNullException.ThrowIfNull(content); ArgumentNullException.ThrowIfNull(sheet); ArgumentNullException.ThrowIfNull(onClose);
        Node panel = MaterialSheetSession.Surface(sheet, MaximumWidth, "Side sheet", onClose, SheetEdge.Side, rightToLeft);
        panel.Role(SemanticRole.Dialog).Semantics(s => s.Name("Side sheet").Modal(false));
        var layout = new MaterialStandardSideLayout(content, panel, MaximumWidth, rightToLeft);
        if (rightToLeft is { } rtl) layout.Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
        return layout;
    }
    /// <summary>Shows a modal side sheet over the current window.</summary>
    public static MaterialSheetSession ShowModal(WindowHost host, Node content, string accessibleName = "Side sheet", Action? onDismiss = null, bool? rightToLeft = null, MaterialSheetMetrics? metrics = null)
    {
        ArgumentNullException.ThrowIfNull(host); ArgumentNullException.ThrowIfNull(content);
        return MaterialSheetSession.Show(host, content, SheetEdge.Side, accessibleName, onDismiss, rightToLeft, metrics);
    }
}

internal enum SheetEdge { Bottom, Side }

/// <summary>A caller-controlled modal sheet. Dispose or close it to dismiss.</summary>
public sealed class MaterialSheetSession : IDisposable
{
    private readonly WindowHost _host; private readonly Node _overlay; private readonly Action? _onDismiss;
    private readonly Node? _returnFocus; private bool _closed, _closing;
    private readonly Node _content; private readonly ScrollViewNode _scroll;
    private MaterialSheetSession(WindowHost host, Node overlay, Action? onDismiss, Node content, ScrollViewNode scroll)
    { _host = host; _overlay = overlay; _onDismiss = onDismiss; _returnFocus = host.FocusedNode ?? host.LastFocused; _content = content; _scroll = scroll; }
    /// <summary>Whether the sheet has not yet completed dismissal, including while its exit transition runs.</summary>
    public bool IsOpen => !_closed;
    /// <summary>Reverses an in-progress dismissal while retaining the same modal content and focus scope.</summary>
    /// <remarks>Throws after dismissal has completed and the content has been detached.</remarks>
    public void Reopen()
    {
        if (_closed) throw new InvalidOperationException("A completed sheet session cannot be reopened.");
        _closing = false;
        _ = ((MaterialModalSheetLayout)_overlay).Progress.AnimateTo(1, MaterialMotion.SpatialDefault);
    }
    /// <summary>Starts an animated dismissal and invokes the dismiss callback once after the exit completes.</summary>
    /// <remarks>Completion is asynchronous when motion is enabled; the modal overlay remains mounted and owns input and focus until then. When the host clock reduces motion, dismissal completes synchronously.</remarks>
    public void Close() => _ = Dismiss(true);
    /// <summary>Dismisses the sheet without invoking the dismiss callback.</summary>
    public void Dispose() => _ = Dismiss(false, immediate: true);
    private async Task Dismiss(bool notify, bool immediate = false)
    {
        if (_closed || (_closing && !immediate)) return;
        _closing = true;
        bool finished = immediate || _host.Clock.ReducesMotion || await ((MaterialModalSheetLayout)_overlay).Progress.AnimateTo(0, MaterialMotion.SpatialDefault);
        if (!finished || _closed) return;
        _closed = true; _host.RemoveOverlay(_overlay); _scroll.Detach(_content);
        if (_returnFocus is { IsMounted: true, IsFocusable: true }) _returnFocus.Focus();
        if (notify) _onDismiss?.Invoke();
    }
    internal static MaterialSheetSession Show(WindowHost host, Node content, SheetEdge edge, string name, Action? onDismiss, bool? rightToLeft = null, MaterialSheetMetrics? metrics = null)
    {
        MaterialSheetMetrics sheetMetrics = metrics ?? MaterialSheetMetrics.Default;
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        MaterialSheetSession? session = null;
        var transition = new MaterialModalSheetLayout(edge,
            edge == SheetEdge.Bottom ? MaterialBottomSheet.MaximumWidth : MaterialSideSheet.MaximumWidth, rightToLeft, host);
        Node scrim = Stack().Background(MaterialColors.Scrim).Opacity(() => transition.Progress.Value * .32f)
            .Clickable(() => session?.Close()).Focusable(false).TabStop(false).AccessibilityHidden().TestId("material-sheet-scrim");
        ScrollViewNode scroll = ScrollView(content, ScrollAxes.Vertical);
        Node panel = Surface(content, edge == SheetEdge.Bottom ? MaterialBottomSheet.MaximumWidth : MaterialSideSheet.MaximumWidth, name, () => session?.Close(), edge, rightToLeft, scroll, new MaterialSheetDrag(transition), sheetMetrics)
            .TestId(edge == SheetEdge.Bottom ? "material-bottom-sheet" : "material-side-sheet");
        transition.SetChildren(scrim, panel);
        Node overlay = transition;
        overlay.FocusScope(contain: true).TestId("material-sheet-overlay")
            .Role(SemanticRole.Dialog).Semantics(s => s.Name(name).Modal(true));
        void Escape(KeyEventArgs e)
        {
            if (e.Kind == KeyEventKind.Down && e.Key.Named == NamedKey.Escape) { session?.Close(); e.Handled = true; }
        }
        overlay.OnControlKeyDown(Escape, first: true);
        session = new MaterialSheetSession(host, overlay, onDismiss, content, scroll);
        host.ShowOverlay(overlay, modal: true);
        _ = transition.Progress.AnimateTo(1, MaterialMotion.SpatialDefault);
        if (!FocusFirstFocusable(content))
        {
            panel.Focus();
        }
        return session;
    }
    /// <summary>
    /// The drag handle a bottom sheet shows at its top edge: a 32 by 4 dp pill in OnSurfaceVariant, with SheetDefaults'
    /// 22 dp above and below it, so the target is the 48 dp the accessibility guidance asks for. Composed draws it as a
    /// decoration with a "Drag handle" description; the standard sheet makes it the button that cycles the sheet's
    /// stops, which is the keyboard alternative that guidance asks for.
    /// </summary>
    internal static Node DragHandle()
    {
        Node bar = Stack().Width(32).Height(4).CornerRadius(MaterialShapes.Full).Background(MaterialColors.OnSurfaceVariant)
            .AccessibilityHidden();
        return Stack(bar).MinHeight(48).MinWidth(48).AlignItems(Align.Center)
            .Cursor(CursorShape.ResizeUpDown)
            .AccessibleName("Drag handle").TestId("material-sheet-drag-handle");
    }

    internal static Node Surface(Node content, float maxWidth, string name, Action? dismiss = null, SheetEdge edge = SheetEdge.Side, bool? rightToLeft = null, ScrollViewNode? scroll = null, MaterialSheetDrag? drag = null, MaterialSheetMetrics? metrics = null)
    {
        metrics ??= MaterialSheetMetrics.Default;
        scroll ??= ScrollView(content, ScrollAxes.Vertical);
        scroll.Focusable(false).TestId("material-sheet-scroll");
        Node close = Stack(Text("Close").TextStyle(MaterialTypography.LabelLarge)).MinHeight(48).Padding(new Insets(12, 8)).Clickable(dismiss ?? (() => { }))
            .Focusable().Role(SemanticRole.Button).AccessibleName("Close " + name).TestId("material-sheet-close");
        Node? handle = drag is not null && edge == SheetEdge.Bottom ? DragHandle() : null;
        Node surface = new MaterialSheetSurfaceLayout(close, scroll, handle, maxWidth)
            .Background(MaterialColors.SurfaceContainerLow)
            .CornerRadius(edge == SheetEdge.Bottom
                ? new RelativeCornerRadii(SheetMetrics.CornerRadius, SheetMetrics.CornerRadius, 0, 0)
                : new RelativeCornerRadii(SheetMetrics.SideCornerRadius))
            .Focusable().TabStop(false).TestId("material-sheet-surface");
        if (drag is not { } dragged || dismiss is null)
            return surface;

        var gesture = new SheetDrag();
        // How far the sheet already rests from its edge, which a drag adds to rather than replaces: a sheet left part
        // way down continues from there instead of jumping back up when it is grabbed again.
        float resting = 0;
        surface.Draggable(e =>
        {
            bool rightToLeftSurface = rightToLeft ?? surface.IsRightToLeft;
            bool bottomsEdge = edge == SheetEdge.Bottom;
            // Ours: the reference settles a released drag back on its anchors, which only ever leaves a modal sheet fully
            // open or gone. Here it rests where it is left, and only a drag that has retracted the share the caller
            // chose throws it away, so a small pull down does not dismiss a sheet the reader meant to nudge.
            float retractDistance = (bottomsEdge ? surface.Bounds.Height : surface.Bounds.Width) * metrics.Value.RetractShare;
            // Measured away from the edge the sheet is anchored to, which is down for a bottom sheet and towards the
            // trailing edge for a side sheet.
            float position = bottomsEdge ? e.WindowPosition.Y : rightToLeftSurface ? -e.WindowPosition.X : e.WindowPosition.X;
            switch (e.Phase)
            {
                case DragPhase.Started:
                    resting = dragged.Host.Pull.Value;
                    gesture.Start(0, position);
                    break;
                case DragPhase.Moved:
                    gesture.Move(position);
                    // The sheet follows the pointer, so a drag shows its progress instead of looking dead until the
                    // release.
                    if (resting + gesture.Travel > 0)
                        dragged.Host.PullTo(resting + gesture.Travel, animate: false);
                    break;
                case DragPhase.Ended:
                    if (resting + gesture.Travel > retractDistance)
                        dismiss();
                    break;
                case DragPhase.Cancelled:
                    dragged.Host.PullTo(0, animate: true);
                    break;
            }
        });
        return surface;
    }
    private static bool FocusFirstFocusable(Node node)
    {
        if (!node.IsVisible || !node.IsEffectivelyEnabled) return false;
        if (node.IsFocusable && node.Focus()) return true;
        foreach (Node child in node.Children) if (FocusFirstFocusable(child)) return true;
        return false;
    }
}

internal sealed class MaterialSheetSurfaceLayout : Layout
{
    private const int CloseIndex = 0, ScrollIndex = 1, HandleIndex = 2;
    private readonly float _maxWidth;
    private readonly bool _hasHandle;
    public MaterialSheetSurfaceLayout(Node close, ScrollViewNode scroll, Node? handle, float maxWidth)
    {
        _maxWidth = maxWidth;
        _hasHandle = handle is not null;
        AddChild(close);
        AddChild(scroll);
        if (handle is not null)
            AddChild(handle);
    }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = Math.Min(_maxWidth, constraints.HasBoundedWidth ? constraints.MaxWidth : _maxWidth);
        float maxHeight = Math.Min(SheetMetrics.MaximumHeight, constraints.HasBoundedHeight ? constraints.MaxHeight : SheetMetrics.MaximumHeight);
        float insideWidth = Math.Max(0, width - 2 * SheetMetrics.EdgeInset);
        float rowHeight = Math.Min(SheetMetrics.HandleSize, maxHeight);
        float handleHeight = _hasHandle ? rowHeight : 0;
        // The close button is as wide as its own label and sits at the trailing edge: a full-width row made a press
        // anywhere across the sheet's top band close it, whether the reader meant to drag or not.
        children[CloseIndex].Measure(new Constraints(0, insideWidth, 0, rowHeight));
        float scrollHeight = Math.Max(0, maxHeight - rowHeight - handleHeight - 2 * SheetMetrics.EdgeInset);
        children[ScrollIndex].Measure(new Constraints(insideWidth, insideWidth, 0, scrollHeight));
        float height = Math.Min(maxHeight, rowHeight + handleHeight + children[ScrollIndex].Size.Height + 2 * SheetMetrics.EdgeInset);
        Size size = constraints.Constrain(new Size(width, height));
        if (_hasHandle)
        {
            children[HandleIndex].Measure(Constraints.Tight(new Size(Math.Min(insideWidth, SheetMetrics.HandleSize), handleHeight)));
            children[HandleIndex].Place((width - children[HandleIndex].Size.Width) / 2, 0);
        }

        children[CloseIndex].Place(width - SheetMetrics.EdgeInset - children[CloseIndex].Size.Width,
            Math.Min(handleHeight + SheetMetrics.EdgeInset, Math.Max(0, size.Height - rowHeight)));
        children[ScrollIndex].Place(SheetMetrics.EdgeInset, Math.Min(size.Height, SheetMetrics.EdgeInset + handleHeight + rowHeight));
        return size;
    }
}

internal sealed class MaterialModalSheetLayout : Layout
{
    private readonly SheetEdge _edge; private readonly float _maxWidth; private readonly WindowHost _host;
    public readonly Animated<float> Progress;

    /// <summary>How far the sheet is pulled from its edge while a drag holds it, in logical pixels.</summary>
    public readonly Animated<float> Pull;

    /// <summary>
    /// Pulls the sheet to a distance from its edge: a drag follows the pointer exactly, and a release springs it back,
    /// as a dragged sheet does in Material.
    /// </summary>
    /// <param name="offset">The distance in logical pixels; zero is the sheet's own place.</param>
    /// <param name="animate">Whether to spring there instead of snapping.</param>
    public void PullTo(float offset, bool animate)
    {
        if (animate)
        {
            _ = Pull.AnimateTo(offset, MaterialMotion.SpatialFast);
            return;
        }

        Pull.SnapTo(offset);
        InvalidateOwnLayout();
    }
    public MaterialModalSheetLayout(SheetEdge edge, float maxWidth, bool? rightToLeft, WindowHost host)
    { _edge = edge; _maxWidth = maxWidth; _host = host; Progress = Animated.Create(0, host.Clock); Pull = Animated.Create(0, host.Clock); if (rightToLeft is { } rtl) this.Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight); Binding<float>.Start(this, () => Progress.Value, static (node, _) => ((MaterialModalSheetLayout)node).InvalidateLayout()); Binding<float>.Start(this, () => Pull.Value, static (node, _) => ((MaterialModalSheetLayout)node).InvalidateLayout()); }
    public void SetChildren(Node scrim, Node panel) { AddChild(scrim); AddChild(panel); }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.HasBoundedWidth ? Math.Min(constraints.MaxWidth, _host.Size.Width) : _host.Size.Width;
        float height = constraints.HasBoundedHeight ? Math.Min(constraints.MaxHeight, _host.Size.Height) : _host.Size.Height;
        Size size = constraints.Constrain(new Size(width, height));
        children[0].Measure(Constraints.Tight(size)); children[0].Place(0, 0);
        float panelWidth = Math.Min(size.Width, _maxWidth);
        float panelHeight = Math.Min(size.Height, SheetMetrics.MaximumHeight);
        children[1].Measure(new Constraints(panelWidth, panelWidth, 0, panelHeight));
        panelHeight = children[1].Size.Height;
        float progress = Math.Clamp(Progress.Value, 0, 1);
        float pull = MathF.Max(0, Pull.Value);
        if (_edge == SheetEdge.Bottom)
            children[1].Place((size.Width - panelWidth) / 2,
                size.Height - panelHeight + size.Height * (1 - progress) + pull);
        else
        {
            float x = size.Width - panelWidth + panelWidth * (1 - progress) + (IsRightToLeft ? -pull : pull);
            children[1].Place(x, (size.Height - panelHeight) / 2);
        }
        return size;
    }
}

internal sealed class MaterialStandardSideLayout : Layout
{
    private readonly float _maxPanelWidth;
    public MaterialStandardSideLayout(Node content, Node panel, float maxPanelWidth, bool? rightToLeft) { _maxPanelWidth = maxPanelWidth; AddChild(content); AddChild(panel); if (rightToLeft is { } rtl) this.Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight); }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.HasBoundedWidth ? constraints.MaxWidth : children[0].Measure(constraints).Width + _maxPanelWidth;
        float height = constraints.HasBoundedHeight ? constraints.MaxHeight : Math.Max(children[0].Measure(constraints).Height, children[1].Measure(constraints).Height);
        Size size = constraints.Constrain(new Size(width, height));
        // The reference has no side sheet, so this shape is ours: a standard side sheet may take at most half the
        // window, so the page it belongs to stays usable beside it.
        float panelWidth = Math.Min(_maxPanelWidth, size.Width / 2);
        float contentWidth = Math.Max(0, size.Width - panelWidth);
        children[0].Measure(new Constraints(contentWidth, contentWidth, size.Height, size.Height)); children[0].Place(0, 0);
        children[1].Measure(new Constraints(panelWidth, panelWidth, 0, size.Height)); children[1].Place(contentWidth, 0);
        return size;
    }
}

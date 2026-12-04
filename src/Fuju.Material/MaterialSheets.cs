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
    /// cref="MaterialBottomSheetState.PeekHeight"/> (56 dp, SheetDefaults' SheetPeekHeight) and its expanded stop is all
    /// but a strip of it, so give it a bounded height (<c>.Height(360)</c>, a stretched row, a window-sized region). In
    /// an unbounded column it can only be as tall as its own content and the stops coincide, so the handle has nothing
    /// to move.
    /// </remarks>
    public static Node Standard(Node content, Node sheet, Action onClose, MaterialBottomSheetState? state = null)
    {
        ArgumentNullException.ThrowIfNull(content); ArgumentNullException.ThrowIfNull(sheet); ArgumentNullException.ThrowIfNull(onClose);
        state ??= new MaterialBottomSheetState();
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
        var panel = new MaterialStandardBottomPanel(body, handle, close, state)
            .Background(MaterialColors.SurfaceContainerLow)
            .CornerRadius(new RelativeCornerRadii(SheetMetrics.CornerRadius, SheetMetrics.CornerRadius, 0, 0))
            .TestId("material-sheet-surface");
        panel.Role(SemanticRole.Dialog).Semantics(s => s.Name("Bottom sheet").Modal(false));
        return new MaterialStandardBottomLayout(content, panel, MaximumWidth, state, handle);
    }
    /// <summary>Shows a modal bottom sheet over the current window and returns a handle to close it.</summary>
    public static MaterialSheetSession Show(WindowHost host, Node content, string accessibleName = "Bottom sheet", Action? onDismiss = null)
    {
        ArgumentNullException.ThrowIfNull(host); ArgumentNullException.ThrowIfNull(content);
        return MaterialSheetSession.Show(host, content, SheetEdge.Bottom, accessibleName, onDismiss);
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
    /// <summary>
    /// How far a drag must travel before it settles on the next stop, in logical pixels: SheetDefaults'
    /// PositionalThreshold, 56 dp.
    /// </summary>
    public const float PositionalThreshold = 56;

    /// <summary>
    /// The speed that settles a drag on the next stop even under the positional threshold, in logical pixels per
    /// second: SheetDefaults' VelocityThreshold, 125 dp.
    /// </summary>
    public const float VelocityThreshold = 125;

    /// <summary>
    /// How much of the sheet stays visible at its peek stop, in logical pixels: SheetDefaults' SheetPeekHeight, 56 dp.
    /// </summary>
    public float PeekHeight { get; set; } = 56;

    private float _fraction;

    /// <summary>How far the sheet is between its peek stop (0) and its expanded stop (1).</summary>
    public float Fraction => _fraction;

    /// <summary>Whether the sheet is nearer its expanded stop than its peek stop.</summary>
    public bool IsExpanded => _fraction >= 0.5f;

    /// <summary>Runs whenever <see cref="Fraction"/> changes, for the height the sheet draws while it is dragged.</summary>
    internal event Action<float>? FractionChanged;

    /// <summary>Moves the sheet to a fraction of the way between its stops, as a drag does.</summary>
    /// <param name="fraction">0 at the peek stop, 1 at the expanded one.</param>
    public void SetFraction(float fraction)
    {
        fraction = Math.Clamp(fraction, 0, 1);
        if (MathF.Abs(fraction - _fraction) < 0.0005f)
            return;
        _fraction = fraction;
        FractionChanged?.Invoke(fraction);
    }

    /// <summary>Changes the selected stop.</summary>
    /// <param name="expanded">Whether the sheet settles at its expanded stop.</param>
    public void SetExpanded(bool expanded) => SetFraction(expanded ? 1 : 0);

    /// <summary>Switches between peek and expanded stops.</summary>
    public void Toggle() => SetExpanded(!IsExpanded);
}

/// <summary>
/// One drag of a sheet, measured along the axis it moves on: how far the pointer has pulled it away from the edge, how
/// fast it was moving at the last step, and which stop that settles on.
/// </summary>
/// <remarks>
/// Both the standard sheet's handle and the modal sheet's surface drag through this, so the two settle alike: the
/// pinned source settles on SheetDefaults' positional threshold, then its velocity threshold, and otherwise returns to
/// the stop the drag started from.
/// </remarks>
internal sealed class SheetDrag
{
    private float _startPosition;
    private float _lastPosition;
    private TimeSpan _lastAt;

    /// <summary>The fraction of the way from the peek stop to the expanded one that the drag started at.</summary>
    public float StartFraction { get; private set; }

    /// <summary>How far the pointer has pulled the sheet away from its edge, in logical pixels.</summary>
    public float Travel { get; private set; }

    /// <summary>How fast the pointer was moving away from the edge, in logical pixels per second.</summary>
    public float Speed { get; private set; }

    /// <summary>Whether the pointer moved at all, so a press that stayed put reads as a tap.</summary>
    public bool Moved { get; private set; }

    /// <summary>Whether a released drag dismisses the sheet: far enough, or fast enough, away from the edge.</summary>
    public bool Dismisses => Travel > MaterialBottomSheetState.PositionalThreshold
        || Speed >= MaterialBottomSheetState.VelocityThreshold;

    /// <summary>Whether a released drag settles on the expanded stop, or returns to the one it started from.</summary>
    public bool SettlesExpanded
    {
        get
        {
            if (MathF.Abs(Travel) >= MaterialBottomSheetState.PositionalThreshold)
                return Travel < 0;
            if (MathF.Abs(Speed) >= MaterialBottomSheetState.VelocityThreshold)
                return Speed < 0;
            return StartFraction >= 0.5f;
        }
    }

    /// <summary>Begins a drag.</summary>
    /// <param name="fraction">The fraction the sheet is at now.</param>
    /// <param name="position">The pointer, measured away from the sheet's edge.</param>
    /// <param name="now">The clock's time, for the speed.</param>
    public void Start(float fraction, float position, TimeSpan now)
    {
        StartFraction = fraction;
        _startPosition = position;
        _lastPosition = position;
        _lastAt = now;
        Travel = 0;
        Speed = 0;
        Moved = false;
    }

    /// <summary>Takes the pointer's next position.</summary>
    /// <param name="position">The pointer, measured away from the sheet's edge.</param>
    /// <param name="now">The clock's time, for the speed.</param>
    public void Move(float position, TimeSpan now)
    {
        Moved = true;
        Travel = position - _startPosition;
        double seconds = (now - _lastAt).TotalSeconds;
        if (seconds <= 0.001)
            return;
        Speed = (float)((position - _lastPosition) / seconds);
        _lastPosition = position;
        _lastAt = now;
    }
}

/// <summary>Reserves vertical room for a standard bottom sheet while keeping the primary content usable.</summary>
internal sealed class MaterialStandardBottomLayout : Layout
{
    /// <summary>How tall the sheet is at its expanded stop: all but a strip of the height it is given.</summary>
    private const float ExpandedShare = .9f;

    /// <summary>The shortest the expanded stop gets, so a short region still leaves the handle somewhere to go.</summary>
    private const float MinimumExpanded = 144;

    private readonly float _maxWidth;
    private readonly MaterialBottomSheetState _state;
    private float _heightProgress;
    private Animated<float>? _height;
    private Effect? _heightEffect;
    private bool _dragging;
    private float _peek;
    private float _expanded;

    /// <summary>How tall the sheet is between its two stops, which is what a drag's travel is a share of.</summary>
    private float Range => MathF.Max(1, _expanded - _peek);

    public MaterialStandardBottomLayout(Node content, Node panel, float maxWidth, MaterialBottomSheetState state, Node handle)
    {
        _maxWidth = maxWidth;
        _state = state;
        AddChild(content);
        AddChild(panel);
        AttachHandleDrag(handle);
    }

    /// <summary>
    /// Dragging the handle changes the sheet's height as the pointer moves, between the two stops, and the release
    /// settles it through <see cref="SheetDrag"/>; a press that stays on the handle switches stops instead.
    /// </summary>
    private void AttachHandleDrag(Node handle)
    {
        var drag = new SheetDrag();
        handle.Draggable(e =>
        {
            switch (e.Phase)
            {
                case DragPhase.Started:
                    drag.Start(_state.Fraction, e.WindowPosition.Y, WindowHost?.Clock.Now ?? default);
                    _dragging = true;
                    break;
                case DragPhase.Moved:
                    drag.Move(e.WindowPosition.Y, WindowHost?.Clock.Now ?? default);
                    // The sheet is as tall as its stops allow, so a fraction of the way between them is the height the
                    // drag asks for: pulling the handle up grows the sheet as the pointer moves.
                    _state.SetFraction(drag.StartFraction - (drag.Travel / Range));
                    break;
                case DragPhase.Ended:
                    _dragging = false;
                    if (drag.Moved)
                        _state.SetExpanded(drag.SettlesExpanded);
                    else
                        _state.Toggle();
                    break;
                case DragPhase.Cancelled:
                    _dragging = false;
                    _state.SetExpanded(drag.SettlesExpanded);
                    break;
            }
        });
    }

    protected override void OnMount()
    {
        _heightProgress = _state.Fraction;
        _height = Animated.Create(_heightProgress, WindowHost?.Clock);
        _state.FractionChanged += SetFraction;
        _heightEffect = Effect.Start(() => { _heightProgress = _height!.Value; InvalidateLayout(); });
    }
    protected override void OnUnmount()
    {
        _state.FractionChanged -= SetFraction; _heightEffect?.Dispose(); _heightEffect = null;
        _height?.Stop(); _height = null;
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
        float expandedHeight = Math.Min(size.Height, Math.Max(MinimumExpanded, size.Height * ExpandedShare));
        float peekHeight = Math.Min(expandedHeight, Math.Max(0, _state.PeekHeight));
        _expanded = expandedHeight;
        _peek = peekHeight;
        float panelHeight = peekHeight + (expandedHeight - peekHeight) * Math.Clamp(_heightProgress, 0, 1);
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
    public static MaterialSheetSession ShowModal(WindowHost host, Node content, string accessibleName = "Side sheet", Action? onDismiss = null, bool? rightToLeft = null)
    {
        ArgumentNullException.ThrowIfNull(host); ArgumentNullException.ThrowIfNull(content);
        return MaterialSheetSession.Show(host, content, SheetEdge.Side, accessibleName, onDismiss, rightToLeft);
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
    internal static MaterialSheetSession Show(WindowHost host, Node content, SheetEdge edge, string name, Action? onDismiss, bool? rightToLeft = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        MaterialSheetSession? session = null;
        var transition = new MaterialModalSheetLayout(edge,
            edge == SheetEdge.Bottom ? MaterialBottomSheet.MaximumWidth : MaterialSideSheet.MaximumWidth, rightToLeft, host);
        Node scrim = Stack().Background(MaterialColors.Scrim).Opacity(() => transition.Progress.Value * .32f)
            .Clickable(() => session?.Close()).Focusable(false).TabStop(false).AccessibilityHidden().TestId("material-sheet-scrim");
        ScrollViewNode scroll = ScrollView(content, ScrollAxes.Vertical);
        Node panel = Surface(content, edge == SheetEdge.Bottom ? MaterialBottomSheet.MaximumWidth : MaterialSideSheet.MaximumWidth, name, () => session?.Close(), edge, rightToLeft, scroll, new MaterialSheetDrag(transition))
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

    internal static Node Surface(Node content, float maxWidth, string name, Action? dismiss = null, SheetEdge edge = SheetEdge.Side, bool? rightToLeft = null, ScrollViewNode? scroll = null, MaterialSheetDrag? drag = null)
    {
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
        surface.Draggable(e =>
        {
            bool rightToLeftSurface = rightToLeft ?? surface.IsRightToLeft;
            bool bottomsEdge = edge == SheetEdge.Bottom;
            // Measured away from the edge the sheet is anchored to, which is down for a bottom sheet and towards the
            // trailing edge for a side sheet.
            float position = bottomsEdge ? e.WindowPosition.Y : rightToLeftSurface ? -e.WindowPosition.X : e.WindowPosition.X;
            TimeSpan now = dragged.Host.Now;
            switch (e.Phase)
            {
                case DragPhase.Started:
                    gesture.Start(0, position, now);
                    break;
                case DragPhase.Moved:
                    gesture.Move(position, now);
                    // The sheet follows the pointer, so a drag shows its progress instead of looking dead until the
                    // release.
                    if (gesture.Travel > 0)
                        dragged.Host.PullTo(gesture.Travel, animate: false);
                    break;
                case DragPhase.Ended:
                    dragged.Host.PullTo(0, animate: true);
                    if (gesture.Dismisses)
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

    /// <summary>The clock's time, which a drag measures its own speed against.</summary>
    public TimeSpan Now => _host.Clock.Now;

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

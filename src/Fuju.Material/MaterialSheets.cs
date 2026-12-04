using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 modal bottom sheet surface and dismissal behavior.</summary>
public static class MaterialBottomSheet
{
    /// <summary>Maximum width of a modal bottom sheet.</summary>
    public const float MaximumWidth = 640;
    /// <summary>Creates a standard bottom sheet alongside the caller's content.</summary>
    /// <remarks>
    /// The sheet's two stops are shares of the height it is given — 90 % expanded, 32 % peeking — so give it a bounded
    /// one (<c>.Height(360)</c>, a stretched row, a window-sized region). In an unbounded column it can only be as tall as
    /// its own content, and the stops coincide: dragging or pressing the handle then has nothing to move.
    /// </remarks>
    public static Node Standard(Node content, Node sheet, Action onClose, MaterialBottomSheetState? state = null)
    {
        ArgumentNullException.ThrowIfNull(content); ArgumentNullException.ThrowIfNull(sheet); ArgumentNullException.ThrowIfNull(onClose);
        state ??= new MaterialBottomSheetState();
        // Ours: the shared handle is the button that cycles the sheet's stops, so the resize affordance has a keyboard
        // alternative, which the accessibility guidance asks for.
        // Ours: the shared handle is the button that cycles the sheet's stops, so the resize affordance has a keyboard
        // alternative, which the accessibility guidance asks for.
        Node handle0 = MaterialSheetSession.DragHandle();
        handle0.Clickable(state.Toggle);
        Node handle = handle0.Focusable().Role(SemanticRole.Button)
            .AccessibleName("Expand bottom sheet").TestId("material-bottom-sheet-handle");
        Node close = Stack(Text("Close").TextStyle(MaterialTypography.LabelLarge)).MinHeight(48).Padding(new Insets(12, 8)).Clickable(onClose)
            .Focusable().Role(SemanticRole.Button).AccessibleName("Close Bottom sheet").TestId("material-sheet-close");
        // The body scrolls inside the sheet, so what a peek stop hides can be reached and nothing spills past the
        // panel's own edge — Material's standard sheet scrolls its content the same way.
        Node body = ScrollView(sheet, ScrollAxes.Vertical).ScrollBars(false).TestId("material-standard-sheet-scroll");
        var panel = new MaterialStandardBottomPanel(body, handle, close, state, MaximumWidth)
            .Background(MaterialColors.SurfaceContainerLow)
            .CornerRadius(new RelativeCornerRadii(28, 28, 0, 0)).TestId("material-sheet-surface");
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
    private readonly MaterialBottomSheetState _state;

    /// <summary>The tallest a standard sheet grows, in logical pixels.</summary>
    private const float MaxPanelHeight = 720;

    /// <summary>How far the handle moves before it is a drag rather than a tap, in logical pixels.</summary>
    private const float DragThreshold = 8;

    public MaterialStandardBottomPanel(Node body, Node handle, Node close, MaterialBottomSheetState state, float maxWidth)
    {
        _state = state; AddChild(handle); AddChild(close); AddChild(body);
        handle.OnControlKeyDown(e =>
        {
            if (e.Kind != KeyEventKind.Down) return;
            if (e.Key.Named is NamedKey.ArrowUp or NamedKey.ArrowDown or NamedKey.Enter || e.Key == Key.Space)
            { _state.SetExpanded(e.Key.Named == NamedKey.ArrowUp || !_state.IsExpanded && e.Key.Named != NamedKey.ArrowDown); e.Handled = true; }
        }, first: true);
        handle.TestId("material-bottom-sheet-handle");
    }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // The panel is content-sized when nothing bounds its height — a gallery column does not — and takes what it is
        // given when something does, up to its own maximum. Reading MaxHeight without that check made the panel
        // infinite in an unbounded column and pushed it out of the window.
        Size body = children[2].Measure(constraints);
        float naturalHeight = Math.Min(MaxPanelHeight, 48 + body.Height);
        float width = constraints.HasBoundedWidth ? constraints.MaxWidth : body.Width;
        float height = constraints.HasBoundedHeight ? Math.Min(constraints.MaxHeight, naturalHeight) : naturalHeight;
        Size size = constraints.Constrain(new Size(width, height));
        // The handle is a centred 48 dp target and the close button hugs its label at the trailing edge, so a press
        // between them is a press on the sheet rather than on either control.
        float rowHeight = Math.Min(48, height);
        children[0].Measure(Constraints.Tight(new Size(Math.Min(48, width), rowHeight)));
        children[0].Place((width - children[0].Size.Width) / 2, 0);
        children[1].Measure(new Constraints(0, Math.Max(0, width - 64), 0, rowHeight));
        children[1].Place(width - 16 - children[1].Size.Width, 0);
        float bodyHeight = Math.Max(0, height - 48);
        children[2].Measure(new Constraints(width, width, 0, bodyHeight)); children[2].Place(0, 48);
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

    /// <summary>Runs when the sheet settles on a different stop.</summary>
    internal event Action<bool>? Changed;

    /// <summary>Moves the sheet to a fraction of the way between its stops, as a drag does.</summary>
    /// <param name="fraction">0 at the peek stop, 1 at the expanded one.</param>
    public void SetFraction(float fraction)
    {
        fraction = Math.Clamp(fraction, 0, 1);
        if (MathF.Abs(fraction - _fraction) < 0.0005f)
            return;
        bool wasExpanded = IsExpanded;
        _fraction = fraction;
        FractionChanged?.Invoke(fraction);
        if (wasExpanded != IsExpanded)
            Changed?.Invoke(IsExpanded);
    }

    /// <summary>Changes the selected stop.</summary>
    /// <param name="expanded">Whether the sheet settles at its expanded stop.</param>
    public void SetExpanded(bool expanded) => SetFraction(expanded ? 1 : 0);

    /// <summary>Switches between peek and expanded stops.</summary>
    public void Toggle() => SetExpanded(!IsExpanded);
}

/// <summary>Reserves vertical room for a standard bottom sheet while keeping the primary content usable.</summary>
internal sealed class MaterialStandardBottomLayout : Layout
{
    private readonly float _maxWidth;
    private readonly MaterialBottomSheetState _state;
    private float _heightProgress;
    private Animated<float>? _height;
    private Effect? _heightEffect;
    private readonly Node? _handle;
    private bool _dragging;
    private float _peek;
    private float _expanded;
    public MaterialStandardBottomLayout(Node content, Node panel, float maxWidth, MaterialBottomSheetState state, Node? handle = null)
    {
        _maxWidth = maxWidth;
        _state = state;
        _handle = handle;
        AddChild(content);
        AddChild(panel);
        if (handle is not null)
            AttachHandleDrag(handle);
    }

    /// <summary>
    /// Dragging the handle changes the sheet's height as the pointer moves, between the two stops, and settles on the
    /// nearer one on release; a press that stays on the handle switches stops instead.
    /// </summary>
    private void AttachHandleDrag(Node handle)
    {
        float start = 0;
        bool moved = false;
        Point last = default;
        TimeSpan lastAt = default;
        float speed = 0;
        handle.Draggable(e =>
        {
            switch (e.Phase)
            {
                case DragPhase.Started:
                    start = _state.Fraction;
                    moved = false;
                    speed = 0;
                    last = e.WindowPosition;
                    lastAt = WindowHost?.Clock.Now ?? default;
                    _dragging = true;
                    break;
                case DragPhase.Moved:
                    moved = true;
                    // The sheet is as tall as the stops allow, so a fraction of the way between them is the height the
                    // drag asks for: a drag follows the pointer, as a sheet does between its stops.
                    float range = MathF.Max(1, _expanded - _peek);
                    _state.SetFraction(start - (e.Total.Y / range));
                    TimeSpan now = WindowHost?.Clock.Now ?? default;
                    double seconds = (now - lastAt).TotalSeconds;
                    if (seconds > 0.001)
                    {
                        float travelled = e.WindowPosition.Y - last.Y;
                        speed = (float)(travelled / seconds);
                        last = e.WindowPosition;
                        lastAt = now;
                    }

                    break;
                case DragPhase.Ended:
                    _dragging = false;
                    if (moved)
                        _state.SetExpanded(Settles(e.Total.Y, speed, start));
                    else
                        _state.Toggle();
                    break;
                case DragPhase.Cancelled:
                    _dragging = false;
                    _state.SetExpanded(Settles(e.Total.Y, speed, start));
                    break;
            }
        }, threshold: 1);
    }

    /// <summary>
    /// Where a released drag settles, as SheetDefaults' anchors do: past the positional threshold it continues the way
    /// it went, else a speed past the velocity threshold decides, else it returns to the stop it started from.
    /// </summary>
    /// <param name="travel">How far the pointer moved down since the press, in logical pixels.</param>
    /// <param name="speed">How fast it was moving down at the release, in logical pixels per second.</param>
    /// <param name="start">The fraction the drag started at.</param>
    private static bool Settles(float travel, float speed, float start)
    {
        if (MathF.Abs(travel) >= MaterialBottomSheetState.PositionalThreshold)
            return travel < 0;
        if (MathF.Abs(speed) >= MaterialBottomSheetState.VelocityThreshold)
            return speed < 0;
        return start >= 0.5f;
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
        float width = constraints.HasBoundedWidth ? constraints.MaxWidth : Math.Max(children[0].Measure(constraints).Width, _maxWidth);
        float height = constraints.HasBoundedHeight ? constraints.MaxHeight : children[0].Measure(constraints).Height + children[1].Measure(constraints).Height;
        Size size = constraints.Constrain(new Size(width, height));
        float panelWidth = Math.Min(size.Width, _maxWidth);
        children[0].Measure(new Constraints(size.Width, size.Width, size.Height, size.Height)); children[0].Place(0, 0);
        float maxPanelHeight = Math.Min(size.Height, 720);
        float expandedHeight = Math.Min(maxPanelHeight, Math.Max(144, size.Height * .9f));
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
        if (_closed || _closing && !immediate) return;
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
        Node panel = Surface(content, edge == SheetEdge.Bottom ? MaterialBottomSheet.MaximumWidth : MaterialSideSheet.MaximumWidth, name, () => session?.Close(), edge, rightToLeft, scroll, allowDrag: true, dragHandle: true, hostLayout: transition)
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

    /// <summary>
    /// How far a sheet is dragged before it is dismissed on release, in logical pixels: SheetDefaults' positional
    /// threshold, which is what a modal sheet's own anchors settle on.
    /// </summary>
    internal const float DismissDistance = MaterialBottomSheetState.PositionalThreshold;

    internal static Node Surface(Node content, float maxWidth, string name, Action? dismiss = null, SheetEdge edge = SheetEdge.Side, bool? rightToLeft = null, ScrollViewNode? scroll = null, bool allowDrag = false, bool dragHandle = false, MaterialModalSheetLayout? hostLayout = null)
    {
        scroll ??= ScrollView(content, ScrollAxes.Vertical);
        scroll.Focusable(false).TestId("material-sheet-scroll");
        Node close = Stack(Text("Close").TextStyle(MaterialTypography.LabelLarge)).MinHeight(48).Padding(new Insets(12, 8)).Clickable(dismiss ?? (() => { }))
            .Focusable().Role(SemanticRole.Button).AccessibleName("Close " + name).TestId("material-sheet-close");
        Node? handle = dragHandle && edge == SheetEdge.Bottom ? DragHandle() : null;
        Node surface = new MaterialSheetSurfaceLayout(close, scroll, handle, maxWidth)
            .Background(MaterialColors.SurfaceContainerLow)
            .CornerRadius(edge == SheetEdge.Bottom ? new RelativeCornerRadii(28, 28, 0, 0) : new RelativeCornerRadii(16))
            .Focusable().TabStop(false).TestId("material-sheet-surface");
        Point last = default;
        TimeSpan lastAt = default;
        float speed = 0;
        if (allowDrag && dismiss is not null) surface.Draggable(e =>
        {
            bool rtl = rightToLeft ?? surface.IsRightToLeft;
            float outward = edge == SheetEdge.Bottom ? e.Total.Y : rtl ? -e.Total.X : e.Total.X;
            switch (e.Phase)
            {
                case DragPhase.Started:
                    speed = 0;
                    last = e.WindowPosition;
                    lastAt = hostLayout?.Clock?.Now ?? default;
                    break;
                case DragPhase.Moved:
                    // The sheet follows the pointer, damped as Material's is, so a drag shows its progress instead of
                    // looking dead until the release.
                    if (outward > 0)
                        hostLayout?.PullTo(outward, animate: false);
                    TimeSpan now = hostLayout?.Clock?.Now ?? default;
                    double seconds = (now - lastAt).TotalSeconds;
                    if (seconds > 0.001)
                    {
                        float travelled = edge == SheetEdge.Bottom ? e.WindowPosition.Y - last.Y
                            : rtl ? -(e.WindowPosition.X - last.X) : e.WindowPosition.X - last.X;
                        speed = (float)(travelled / seconds);
                        last = e.WindowPosition;
                        lastAt = now;
                    }

                    break;
                case DragPhase.Ended:
                    hostLayout?.PullTo(0, animate: true);
                    // Past the positional threshold, or flicked past the velocity one, the sheet is dismissed; anything
                    // else springs back, which is what the anchors do.
                    if (outward > DismissDistance
                        || (MathF.Abs(speed) >= MaterialBottomSheetState.VelocityThreshold && speed > 0))
                    {
                        dismiss();
                    }

                    break;
                case DragPhase.Cancelled:
                    hostLayout?.PullTo(0, animate: true);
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
    private const float Inset = 16, CloseHeight = 48, MaxHeight = 720;
    private readonly float _maxWidth;
    private readonly Node? _handle;
    public MaterialSheetSurfaceLayout(Node close, ScrollViewNode scroll, Node? handle, float maxWidth)
    {
        _maxWidth = maxWidth;
        _handle = handle;
        AddChild(close);
        AddChild(scroll);
        if (handle is not null)
            AddChild(handle);
    }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = Math.Min(_maxWidth, constraints.HasBoundedWidth ? constraints.MaxWidth : _maxWidth);
        float maxHeight = Math.Min(MaxHeight, constraints.HasBoundedHeight ? constraints.MaxHeight : MaxHeight);
        float insideWidth = Math.Max(0, width - 2 * Inset);
        float closeHeight = Math.Min(CloseHeight, maxHeight);
        // The close button is as wide as its own label and sits at the trailing edge: a full-width row made a press
        // anywhere across the sheet's top band close it, whether the reader meant to drag or not.
        children[0].Measure(new Constraints(0, insideWidth, 0, closeHeight));
        float handleHeight = 0;
        if (_handle is { } handle)
        {
            handleHeight = Math.Min(48, maxHeight);
            for (int i = 0; i < children.Count; i++)
                if (ReferenceEquals(children[i].Node, handle))
                    children[i].Measure(Constraints.Tight(new Size(Math.Min(insideWidth, 48), handleHeight)));
        }

        float scrollHeight = Math.Max(0, maxHeight - closeHeight - handleHeight - 2 * Inset);
        children[1].Measure(new Constraints(insideWidth, insideWidth, 0, scrollHeight));
        float height = Math.Min(maxHeight, closeHeight + handleHeight + children[1].Size.Height + 2 * Inset);
        Size size = constraints.Constrain(new Size(width, height));
        if (_handle is { } placed)
        {
            for (int i = 0; i < children.Count; i++)
                if (ReferenceEquals(children[i].Node, placed))
                    children[i].Place((width - children[i].Size.Width) / 2, 0);
        }

        children[0].Place(width - Inset - children[0].Size.Width,
            Math.Min(handleHeight + Inset, Math.Max(0, size.Height - closeHeight)));
        children[1].Place(Inset, Math.Min(size.Height, Inset + handleHeight + closeHeight));
        return size;
    }
}

internal sealed class MaterialModalSheetLayout : Layout
{
    private readonly SheetEdge _edge; private readonly float _maxWidth; private readonly WindowHost _host;
    public readonly Animated<float> Progress;

    /// <summary>How far the sheet is pulled from its edge while a drag holds it, in logical pixels.</summary>
    public readonly Animated<float> Pull;

    /// <summary>The host's clock, for a drag that measures its own speed.</summary>
    public AnimationClock? Clock => _host.Clock;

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
        float panelHeight = Math.Min(size.Height, 720);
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
        float panelWidth = Math.Min(_maxPanelWidth, size.Width / 2);
        float contentWidth = Math.Max(0, size.Width - panelWidth);
        children[0].Measure(new Constraints(contentWidth, contentWidth, size.Height, size.Height)); children[0].Place(0, 0);
        children[1].Measure(new Constraints(panelWidth, panelWidth, 0, size.Height)); children[1].Place(contentWidth, 0);
        return size;
    }
}

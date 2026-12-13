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
    private readonly Node _overlay;
    private readonly Action? _onDismiss;
    private readonly Node? _returnFocus;
    private readonly Node _content;
    private readonly ScrollViewNode _scroll;
    private bool _closed;
    private bool _closing;

    private MaterialSheetSession(WindowHost host, Node overlay, Action? onDismiss, Node content, ScrollViewNode scroll)
    {
        _host = host;
        _overlay = overlay;
        _onDismiss = onDismiss;
        _returnFocus = host.FocusedNode ?? host.LastFocused;
        _content = content;
        _scroll = scroll;
    }

    /// <summary>Whether the sheet has not yet completed dismissal, including while its exit transition runs.</summary>
    public bool IsOpen => !_closed;

    /// <summary>Reverses an in-progress dismissal while retaining the same modal content and focus scope.</summary>
    /// <remarks>Throws after dismissal has completed and the content has been detached.</remarks>
    public void Reopen()
    {
        if (_closed)
            throw new InvalidOperationException("A completed sheet session cannot be reopened.");
        _closing = false;
        _ = Modal.Progress.AnimateTo(1, MaterialMotion.SpatialDefault);
    }

    /// <summary>Starts an animated dismissal and invokes the dismiss callback once after the exit completes.</summary>
    /// <remarks>Completion is asynchronous when motion is enabled; the modal overlay remains mounted and owns input and focus until then. When the host clock reduces motion, dismissal completes synchronously.</remarks>
    public void Close() => _ = Dismiss(true);

    /// <summary>Dismisses the sheet without invoking the dismiss callback.</summary>
    public void Dispose() => _ = Dismiss(false, immediate: true);

    private MaterialModalSheetLayout Modal => (MaterialModalSheetLayout)_overlay;

    private async Task Dismiss(bool notify, bool immediate = false)
    {
        if (_closed || (_closing && !immediate))
            return;

        _closing = true;
        bool finished = immediate
            || _host.Clock.ReducesMotion
            || await Modal.Progress.AnimateTo(0, MaterialMotion.SpatialDefault);
        if (!finished || _closed)
            return;

        _closed = true;
        _host.RemoveOverlay(_overlay);
        _scroll.Detach(_content);
        if (_returnFocus is { IsMounted: true, IsFocusable: true })
            _returnFocus.Focus();
        if (notify)
            _onDismiss?.Invoke();
    }

    internal static MaterialSheetSession Show(WindowHost host, Node content, SheetEdge edge, string name, Action? onDismiss,
        bool? rightToLeft = null, MaterialSheetMetrics? metrics = null, MaterialPolygon? shape = null)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        MaterialSheetMetrics sheetMetrics = metrics ?? MaterialSheetMetrics.Default;
        float maximumWidth = edge == SheetEdge.Bottom
            ? MaterialBottomSheet.MaximumWidth
            : MaterialSideSheet.MaximumWidth;
        var transition = new MaterialModalSheetLayout(edge, maximumWidth, rightToLeft, host);

        MaterialSheetSession? session = null;
        Node scrim = BuildScrim(name, transition, () => session?.Close());
        ScrollViewNode scroll = ScrollView(content, ScrollAxes.Vertical);
        Node panel = Surface(content, maximumWidth, name, () => session?.Close(), edge, rightToLeft, scroll,
                new MaterialSheetDrag(transition), sheetMetrics, shape)
            .TestId(edge == SheetEdge.Bottom ? "material-bottom-sheet" : "material-side-sheet");
        transition.SetChildren(scrim, panel);

        Node overlay = transition;
        overlay.FocusScope(contain: true).TestId("material-sheet-overlay")
            .Role(SemanticRole.Dialog).Semantics(s => s.Name(name).Modal(true));
        overlay.OnControlKeyDown(e =>
        {
            if (e.Kind == KeyEventKind.Down && e.Key.Named == NamedKey.Escape)
            {
                session?.Close();
                e.Handled = true;
            }
        }, first: true);

        session = new MaterialSheetSession(host, overlay, onDismiss, content, scroll);
        host.ShowOverlay(overlay, modal: true);
        _ = transition.Progress.AnimateTo(1, MaterialMotion.SpatialDefault);
        FocusInitial(content, panel);
        return session;
    }

    /// <summary>The scrim is the sheet's close action, described as one: "Close sheet".</summary>
    private static Node BuildScrim(string name, MaterialModalSheetLayout transition, Action close) =>
        Stack().Background(MaterialColors.Scrim)
            .Opacity(() => transition.Progress.Value * MaterialColors.ScrimOpacity)
            .Clickable(close)
            .Focusable()
            .Role(SemanticRole.Button)
            .AccessibleName("Close " + name)
            .TestId("material-sheet-scrim");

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
    /// The drag handle a bottom sheet shows at its top edge: a 32 by 4 dp pill in OnSurfaceVariant, with SheetDefaults'
    /// 22 dp above and below it, so the target is the 48 dp the accessibility guidance asks for. Composed draws it as a
    /// decoration with a "Drag handle" description; the standard sheet makes it the button that cycles the sheet's
    /// stops, which is the keyboard alternative that guidance asks for.
    /// </summary>
    internal static Node DragHandle()
    {
        Node bar = Stack().Width(32).Height(4).CornerRadius(MaterialCorners.Full)
            .Background(MaterialColors.OnSurfaceVariant)
            .AccessibilityHidden();
        return Stack(bar).MinHeight(48).MinWidth(48).AlignItems(Align.Center)
            .Cursor(CursorShape.ResizeUpDown)
            .AccessibleName("Drag handle").TestId("material-sheet-drag-handle");
    }

    internal static Node Surface(Node content, float maxWidth, string name, Action? dismiss = null,
        SheetEdge edge = SheetEdge.Side, bool? rightToLeft = null, ScrollViewNode? scroll = null,
        MaterialSheetDrag? drag = null, MaterialSheetMetrics? metrics = null, MaterialPolygon? shape = null)
    {
        metrics ??= MaterialSheetMetrics.Default;
        scroll ??= ScrollView(content, ScrollAxes.Vertical);
        scroll.Focusable(false).TestId("material-sheet-scroll");
        Node? handle = drag is not null && edge == SheetEdge.Bottom ? DragHandle() : null;
        var layout = new MaterialSheetSurfaceLayout(scroll, handle, maxWidth) { Shape = shape };
        Node surface = ShapeSurface(layout, edge, shape);
        surface.Focusable().TabStop(false).TestId("material-sheet-surface");
        if (drag is { } dragged && dismiss is not null)
            AttachDrag(surface, dragged, dismiss, metrics.Value, edge, rightToLeft);
        return surface;
    }

    /// <summary>Rounds the edge that faces the page when the sheet has no polygon of its own.</summary>
    private static Node ShapeSurface(Node surface, SheetEdge edge, MaterialPolygon? shape)
    {
        if (shape is not null)
            return surface;
        // The reference has no side sheet, so its shape is the official spec's: the edge that faces the page is
        // rounded and the edge on the window is square, where a bottom sheet rounds its top pair instead.
        return surface.Background(MaterialColors.SurfaceContainerLow)
            .CornerRadius(edge == SheetEdge.Bottom ? s_bottomCorners : s_sideCorners);
    }

    private static void AttachDrag(Node surface, MaterialSheetDrag dragged, Action dismiss,
        MaterialSheetMetrics metrics, SheetEdge edge, bool? rightToLeft)
    {
        var gesture = new SheetDrag();
        // How far the sheet already rests from its edge, which a drag adds to rather than replaces: a sheet left part
        // way down continues from there instead of jumping back up when it is grabbed again.
        float resting = 0;
        surface.Draggable(e =>
        {
            bool bottom = edge == SheetEdge.Bottom;
            bool mirrored = rightToLeft ?? surface.IsRightToLeft;
            // Ours: the reference settles a released drag back on its anchors, which only ever leaves a modal sheet fully
            // open or gone. Here it rests where it is left, and only a drag that has retracted the share the caller
            // chose throws it away, so a small pull down does not dismiss a sheet the reader meant to nudge.
            float retractDistance = (bottom ? surface.Bounds.Height : surface.Bounds.Width) * metrics.RetractShare;
            // Measured away from the edge the sheet is anchored to, which is down for a bottom sheet and towards the
            // trailing edge for a side sheet.
            float position = bottom
                ? e.WindowPosition.Y
                : mirrored ? -e.WindowPosition.X : e.WindowPosition.X;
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
    }
}

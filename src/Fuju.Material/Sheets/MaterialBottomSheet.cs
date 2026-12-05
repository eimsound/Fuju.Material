using Fuju.Accessibility;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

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

    /// <param name="state">The sheet's stop and height, if the caller keeps it; a new one otherwise.</param>
    /// <param name="metrics">How tall each stop is; the Material measurements when omitted.</param>
    /// <param name="shape">The polygon the sheet is drawn as, or <see langword="null"/> for its rounded top edge.</param>
    internal static Node Standard(Node content, Node sheet, MaterialBottomSheetState? state = null,
        MaterialSheetMetrics? metrics = null, MaterialPolygon? shape = null)
    {
        ArgumentNullException.ThrowIfNull(content); ArgumentNullException.ThrowIfNull(sheet);
        state ??= new MaterialBottomSheetState();
        metrics ??= MaterialSheetMetrics.Default;
        // Ours: the shared handle is the button that cycles the sheet's stops, so the resize affordance has a keyboard
        // alternative, which the accessibility guidance asks for. One gesture carries it — the layout below turns a
        // press that stays put into a stop change and a press that moves into a resize — so it carries no click of its
        // own, which would fire on the release of a drag and undo it.
        Node handle = MaterialSheetSession.DragHandle().Focusable().Role(SemanticRole.Button)
            .AccessibleName("Expand bottom sheet").TestId("material-bottom-sheet-handle");
        // The body scrolls inside the sheet, so what a peek stop hides can be reached and nothing spills past the
        // panel's own edge — Material's standard sheet scrolls its content the same way.
        Node body = ScrollView(sheet, ScrollAxes.Vertical).ScrollBars(false).TestId("material-standard-sheet-scroll");
        // Clipped: the panel is as tall as its stop, and a hidden sheet takes no height at all, so without the clip the
        // top of its header kept painting where the panel used to begin.
        var panel = new MaterialStandardBottomPanel(body, handle, state) { Shape = shape };
        if (shape is null)
        {
            panel.Background(MaterialColors.SurfaceContainerLow)
                .CornerRadius(new RelativeCornerRadii(MaterialSheetLayoutMetrics.CornerRadius, MaterialSheetLayoutMetrics.CornerRadius, 0, 0));
        }

        panel.Clip().TestId("material-sheet-surface");
        panel.Role(SemanticRole.Dialog).Semantics(s => s.Name("Bottom sheet").Modal(false));
        return new MaterialStandardBottomLayout(content, panel, MaximumWidth, state, handle, metrics.Value);
    }
    /// <summary>Shows a modal bottom sheet over the current window and returns a handle to close it.</summary>
    /// <param name="host">The window to show it over.</param>
    /// <param name="content">The sheet's content, which scrolls inside it.</param>
    /// <param name="accessibleName">The dialog's name.</param>
    /// <param name="onDismiss">Runs once the sheet has closed.</param>
    /// <param name="metrics">How far a drag must retract the sheet to dismiss it; the Material measurements when omitted.</param>
    /// <param name="shape">The polygon the sheet is drawn as, or <see langword="null"/> for its rounded top edge.</param>
    internal static MaterialSheetSession Show(WindowHost host, Node content, string accessibleName = "Bottom sheet",
        Action? onDismiss = null, MaterialSheetMetrics? metrics = null, MaterialPolygon? shape = null)
    {
        ArgumentNullException.ThrowIfNull(host); ArgumentNullException.ThrowIfNull(content);
        return MaterialSheetSession.Show(host, content, SheetEdge.Bottom, accessibleName, onDismiss, metrics: metrics,
            shape: shape);
    }
}

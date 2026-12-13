using Fuju.Accessibility;
using Fuju.Platform;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 bottom sheets: the standard one beside its page, and the modal one over the window.</summary>
public static class MaterialBottomSheet
{
    /// <summary>Maximum width of a bottom sheet.</summary>
    // Source: SheetDefaults.kt, BottomSheetDefaults.SheetMaxWidth: 640.dp.
    public const float MaximumWidth = 640;

    // Source: BottomSheetScaffold.kt, BottomSheetScaffold: sheetShadowElevation = BottomSheetDefaults.Elevation, which is
    // SheetBottomTokens.DockedModalContainerElevation, ElevationTokens.Level1 (1 dp). A modal bottom sheet has none:
    // ModalBottomSheet passes no shadow elevation and BottomSheet's default is 0.dp.
    // Ours: the two layers that stand for Level1 are the package's own, the pair MaterialCardStyles gives an elevated
    // card at the same level; Elevation.ForDepth, the core's recipe, casts nothing this shallow.
    private static readonly Elevation s_level1 = new(
        new Shadow(0, 2, new Color(0, 0, 0, 0.30f)),
        new Shadow(1, 3, new Color(0, 0, 0, 0.15f)));
    private static readonly ElevationToken s_standardElevation = ElevationToken.Define(s_level1, s_level1, default);

    /// <summary>Creates a standard bottom sheet over the bottom edge of the caller's content.</summary>
    /// <param name="content">The page the sheet rises over.</param>
    /// <param name="sheet">The sheet's own content.</param>
    /// <param name="state">The sheet's state, if the caller keeps it; a new one otherwise.</param>
    /// <param name="metrics">The peek height; 56 when omitted.</param>
    /// <param name="shape">The polygon the sheet is drawn as, or <see langword="null"/> for its rounded top edge.</param>
    internal static Node Standard(Node content, Node sheet, MaterialBottomSheetState? state = null,
        MaterialSheetMetrics? metrics = null, MaterialPolygon? shape = null)
    {
        ArgumentNullException.ThrowIfNull(content); ArgumentNullException.ThrowIfNull(sheet);
        state ??= new MaterialBottomSheetState();
        metrics ??= MaterialSheetMetrics.Default;
        MaterialBottomSheetState held = state;
        Node handle = StandardDragHandle(held);
        ScrollViewNode body = ScrollView(sheet, ScrollAxes.Vertical);
        Node panel = MaterialSheetSession.Surface(sheet, MaximumWidth, SheetEdge.Bottom, body, handle, shape);
        body.ScrollBars(false).TestId("material-standard-sheet-scroll");
        if (shape is null)
            panel.Elevation(s_standardElevation);
        panel.Role(SemanticRole.Dialog).Semantics(s => s.Name("Bottom sheet").Modal(false));
        // Source: BottomSheetScaffold.kt, StandardBottomSheet: anchoredDraggable on the whole sheet.
        MaterialSheetSession.AttachDrag(panel, held, SheetEdge.Bottom, null);
        return new MaterialStandardBottomLayout(content, panel, MaximumWidth, held, metrics.Value);
    }

    /// <summary>The standard sheet's handle, a button that steps the sheet.</summary>
    // Source: BottomSheetScaffold.kt, StandardBottomSheet, the handle's clickable: Expanded -> hide() when the sheet has
    // a hidden value, partialExpand() otherwise; PartiallyExpanded -> expand(); else show(). Its semantics offer expand
    // when partially expanded and collapse otherwise, and dismiss when the sheet has a hidden value. Ours: the wording
    // of the description and the actions; the reference's strings are platform resources.
    private static Node StandardDragHandle(MaterialBottomSheetState state)
    {
        Node handle = new MaterialRipple(MaterialColors.OnSurfaceVariant).Wrap(MaterialSheetSession.DragHandle())
            .Clickable(() =>
            {
                switch (state.CurrentValue)
                {
                    case MaterialSheetValue.Expanded:
                        if (!state.SkipHiddenState)
                            state.Hide();
                        else if (!state.SkipPartiallyExpanded)
                            state.PartialExpand();
                        break;
                    case MaterialSheetValue.PartiallyExpanded:
                        state.Expand();
                        break;
                    default:
                        state.Show();
                        break;
                }
            })
            .ClicksOnEnter().Focusable()
            .Role(SemanticRole.Button).AccessibleName("Drag handle")
            .ToolTip("Drag handle")
            .AccessibleAction("Expand bottom sheet", () =>
            {
                if (state.CurrentValue == MaterialSheetValue.PartiallyExpanded)
                    state.Expand();
            })
            .TestId("material-bottom-sheet-handle");
        if (!state.SkipPartiallyExpanded)
        {
            handle.AccessibleAction("Collapse bottom sheet", () =>
            {
                if (state.CurrentValue != MaterialSheetValue.PartiallyExpanded && state.HasPartiallyExpandedState)
                    state.PartialExpand();
            });
        }

        if (!state.SkipHiddenState)
            handle.AccessibleAction("Dismiss bottom sheet", state.Hide);
        return handle;
    }

    /// <summary>Shows a modal bottom sheet over the current window and returns a handle to close it.</summary>
    /// <param name="host">The window to show it over.</param>
    /// <param name="content">The sheet's content, which scrolls inside it.</param>
    /// <param name="accessibleName">The dialog's name.</param>
    /// <param name="onDismiss">Runs once the sheet has closed.</param>
    /// <param name="shape">The polygon the sheet is drawn as, or <see langword="null"/> for its rounded top edge.</param>
    /// <param name="skipPartiallyExpanded">Whether the sheet opens fully instead of at its partially expanded anchor.</param>
    internal static MaterialSheetSession Show(WindowHost host, Node content, string accessibleName = "Bottom sheet",
        Action? onDismiss = null, MaterialPolygon? shape = null, bool skipPartiallyExpanded = false)
    {
        ArgumentNullException.ThrowIfNull(host); ArgumentNullException.ThrowIfNull(content);
        return MaterialSheetSession.Show(host, content, SheetEdge.Bottom, accessibleName, onDismiss, shape: shape,
            skipPartiallyExpanded: skipPartiallyExpanded);
    }
}

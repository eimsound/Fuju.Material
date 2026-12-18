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
    // The shadow is MaterialElevation's for the level, and none in a high-contrast theme.
    private static readonly ElevationToken s_standardElevation = MaterialElevation.Level1Popup;

    /// <summary>Creates a standard bottom sheet over the bottom edge of the caller's content.</summary>
    /// <param name="content">The page the sheet rises over.</param>
    /// <param name="sheet">The sheet's own content.</param>
    /// <param name="state">The sheet's state, if the caller keeps it; a new one otherwise.</param>
    /// <param name="metrics">The peek height; 56 when omitted.</param>
    /// <param name="shape">The polygon the sheet is drawn as, or <see langword="null"/> for its rounded top edge.</param>
    /// <param name="topBar">The page's optional top bar.</param>
    /// <param name="snackbarHost">The snackbar shown over both the page and the sheet.</param>
    /// <param name="maxWidth">The sheet's width limit.</param>
    /// <param name="swipeEnabled">Whether to accept drags and nested scrolls.</param>
    /// <param name="showDragHandle">Whether to include the handle.</param>
    internal static Node Standard(Node content, Node sheet, MaterialBottomSheetState? state = null,
        MaterialSheetMetrics? metrics = null, MaterialPolygon? shape = null, Node? topBar = null,
        Node? snackbarHost = null, float maxWidth = MaximumWidth, bool swipeEnabled = true, bool showDragHandle = true)
    {
        ArgumentNullException.ThrowIfNull(content); ArgumentNullException.ThrowIfNull(sheet);
        state ??= new MaterialBottomSheetState();
        metrics ??= MaterialSheetMetrics.Default;
        // Source: BottomSheetScaffold.kt, StandardBottomSheet omits the handle row for a null dragHandle.
        Node? handle = showDragHandle ? StandardDragHandle(state, swipeEnabled) : null;
        ScrollViewNode body = ScrollView(sheet, ScrollAxes.Vertical);
        Node panel = MaterialSheetSession.Surface(sheet, maxWidth, SheetEdge.Bottom, body, handle, shape);
        body.ScrollBars(false).TestId("material-standard-sheet-scroll");
        if (shape is null)
            panel.Elevation(s_standardElevation);
        panel.Role(SemanticRole.Dialog).DefaultName(static () => MaterialText.BottomSheetPaneTitle).Semantics(static s => s.Modal(false));
        // Source: BottomSheetScaffold.kt, StandardBottomSheet enables both nestedScroll and
        // anchoredDraggable on the whole sheet only when sheetSwipeEnabled is true.
        if (swipeEnabled)
            MaterialSheetSession.AttachDrag(panel, state, SheetEdge.Bottom, null);
        return new MaterialStandardBottomLayout(content, panel, maxWidth, state, metrics.Value, topBar, snackbarHost);
    }

    /// <summary>The standard sheet's handle, a button that steps the sheet.</summary>
    // Source: BottomSheetScaffold.kt, StandardBottomSheet, the handle's clickable: Expanded -> hide() when the sheet has
    // a hidden value, partialExpand() otherwise; PartiallyExpanded -> expand(); else show(). Its semantics offer expand
    // when partially expanded and collapse otherwise, and dismiss when the sheet has a hidden value. Ours: the wording
    // of the description and the actions; the reference's strings are platform resources.
    private static Node StandardDragHandle(MaterialBottomSheetState state, bool swipeEnabled)
    {
        Node handle = new MaterialRipple(MaterialColors.OnSurfaceVariant).Wrap(MaterialSheetSession.DragHandle())
            .Clickable(() =>
            {
                switch (state.CurrentValue)
                {
                    case MaterialSheetValue.Expanded:
                        if (!state.SkipHiddenState)
                            state.Hide();
                        else if (state.HasPartiallyExpandedState)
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
            .Role(SemanticRole.Button).DefaultName(static () => MaterialText.BottomSheetDragHandleDescription)
            .ToolTip(static () => Text(static () => MaterialText.BottomSheetDragHandleDescription).Wrap())
            .TestId("material-bottom-sheet-handle");
        // Source: BottomSheetScaffold.kt, DragHandleWithTooltip keeps the click but does
        // not offer the swipe actions to accessibility when sheetSwipeEnabled is false.
        if (!swipeEnabled)
            return handle;
        handle.AccessibleAction(static () => MaterialText.BottomSheetExpandDescription, () =>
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

        if (!state.SkipHiddenState)
            handle.AccessibleAction(static () => MaterialText.BottomSheetDismissDescription, state.Hide);
        return handle;
    }

    /// <summary>Shows a modal bottom sheet over the current window and returns a handle to close it.</summary>
    /// <param name="host">The window to show it over.</param>
    /// <param name="content">The sheet's content, which scrolls inside it.</param>
    /// <param name="accessibleName">The dialog's name.</param>
    /// <param name="onDismiss">Runs once the sheet has closed.</param>
    /// <param name="shape">The polygon the sheet is drawn as, or <see langword="null"/> for its rounded top edge.</param>
    /// <param name="skipPartiallyExpanded">Whether the sheet opens fully instead of at its partially expanded anchor.</param>
    /// <param name="options">The dismissal, gesture and width choices of <see cref="MaterialUI.ModalBottomSheet"/>.</param>
    internal static MaterialSheetSession Show(WindowHost host, Node content, string? accessibleName = null,
        Action? onDismiss = null, MaterialPolygon? shape = null, bool skipPartiallyExpanded = false,
        MaterialModalSheetOptions options = default)
    {
        ArgumentNullException.ThrowIfNull(host); ArgumentNullException.ThrowIfNull(content);
        if (options.MaxWidth is { } width && !(width > 0))
            throw new ArgumentOutOfRangeException("sheetMaxWidth");
        return MaterialSheetSession.Show(host, content, SheetEdge.Bottom, accessibleName, onDismiss, shape: shape,
            skipPartiallyExpanded: skipPartiallyExpanded, options: options);
    }
}

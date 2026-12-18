using System.Globalization;
using Fuju;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

public static partial class MaterialUI
{
    /// <summary>Draws the position of a scroller without intercepting input. Stack this over the scroller
    /// and turn off its own bar on that axis.</summary>
    /// <param name="state">The scroll view or virtual list whose position to follow.</param>
    /// <param name="orientation">Vertical along the end edge, horizontal along the bottom.</param>
    /// <param name="thumbColor">The thumb's colour role. Defaults to outline at 70 percent opacity.</param>
    /// <param name="trackColor">The track's colour role. Transparent when omitted.</param>
    /// <param name="thickness">Thickness of the track and thumb in logical pixels.</param>
    /// <param name="thumbMinLength">Minimum length of the thumb. Shorter tracks stay hidden.</param>
    /// <param name="thumbMaxLengthFraction">Maximum fraction of the track occupied by the thumb, from zero to one.</param>
    /// <param name="isFadeEnabled">Whether to hide the bar after scrolling stops.</param>
    /// <param name="fadeDurationMillis">How long the fade takes, in milliseconds.</param>
    /// <param name="fadeDelayMillis">How long to wait after the last scroll, in milliseconds.</param>
    /// <param name="mainAxisTrackInset">Space at both ends of the track.</param>
    /// <param name="crossAxisTrackInset">Space from the end or bottom edge.</param>
    public static MaterialScrollbarNode NonInteractiveScrollbar(
        Scroller state, Orientation orientation = Orientation.Vertical,
        ColorToken? thumbColor = null, ColorToken? trackColor = null,
        float thickness = MaterialScrollbarDefaults.Thickness,
        float thumbMinLength = MaterialScrollbarDefaults.ThumbMinLength,
        float thumbMaxLengthFraction = MaterialScrollbarDefaults.ThumbMaxLengthFraction,
        bool isFadeEnabled = true,
        int fadeDurationMillis = MaterialScrollbarDefaults.ThumbFadeDurationMillis,
        int fadeDelayMillis = MaterialScrollbarDefaults.ThumbFadeDelayMillis,
        float mainAxisTrackInset = MaterialScrollbarDefaults.MainAxisTrackInset,
        float crossAxisTrackInset = MaterialScrollbarDefaults.CrossAxisTrackInset) =>
        new(state, orientation, thumbColor, trackColor, thickness, thumbMinLength, thumbMaxLengthFraction,
            isFadeEnabled, fadeDurationMillis, fadeDelayMillis, mainAxisTrackInset, crossAxisTrackInset);

    /// <summary>Places a refresh indicator over scrollable content when pulled down at its start.</summary>
    /// <param name="isRefreshing">The application's current refresh state, read again when it changes.</param>
    /// <param name="onRefresh">Requests a refresh once on release past the threshold.</param>
    /// <param name="content">The page or list to refresh.</param>
    /// <param name="state">The pull state to follow or drive. A new one when omitted.</param>
    /// <param name="indicator">Builds the top-centred indicator. The default is a circular arrow and spinner.
    /// Pass <see cref="MaterialPullToRefreshDefaults.LoadingIndicator"/> for the Expressive form.</param>
    /// <param name="enabled">Whether pulling can request a refresh. External refreshes still show.</param>
    /// <param name="threshold">The distance to exceed after resistance, half the distance dragged.</param>
    /// <param name="maxDistance">How far the indicator's bottom sits below the top while refreshing.</param>
    public static MaterialPullToRefreshBoxNode PullToRefreshBox(
        Func<bool> isRefreshing,
        Action onRefresh,
        Node content,
        MaterialPullToRefreshState? state = null,
        Func<MaterialPullToRefreshState, Node>? indicator = null,
        bool enabled = true,
        float threshold = MaterialPullToRefreshDefaults.PositionalThreshold,
        float maxDistance = MaterialPullToRefreshDefaults.IndicatorMaxDistance) =>
        new(isRefreshing, onRefresh, content, state, indicator, enabled, threshold, maxDistance);

    /// <summary>An uncontained shape-morphing indicator driven by progress from zero to one.</summary>
    /// <param name="progress">The progress to show, from 0 to 1.</param>
    /// <param name="name">An empty string follows the localised default. Pass <see langword="null"/> for none.</param>
    /// <param name="shapes">
    /// The shapes to morph through, from <see cref="MaterialShapes"/> or a polygon of the caller's own; the default is the
    /// reference's circle into a soft burst.
    /// </param>
    public static MaterialLoadingIndicatorNode DeterminateLoadingIndicator(
        Func<double> progress,
        string? name = "",
        IReadOnlyList<MaterialPolygon>? shapes = null) =>
        MaterialLoadingIndicator.Determinate(progress, name, shapes);

    /// <summary>A contained shape-morphing indicator driven by progress from zero to one.</summary>
    /// <param name="progress">The progress to show, from 0 to 1.</param>
    /// <param name="name">An empty string follows the localised default. Pass <see langword="null"/> for none.</param>
    /// <param name="shapes">The shapes to morph through; the default is the reference's circle into a soft burst.</param>
    public static MaterialLoadingIndicatorNode ContainedDeterminateLoadingIndicator(
        Func<double> progress,
        string? name = "",
        IReadOnlyList<MaterialPolygon>? shapes = null) =>
        MaterialLoadingIndicator.ContainedDeterminate(progress, name, shapes);

    /// <summary>An uncontained indicator that loops through the Material shape sequence.</summary>
    /// <param name="name">An empty string follows the localised default. Pass <see langword="null"/> for none.</param>
    /// <param name="shapes">The shapes to morph through; the default is the reference's seven.</param>
    public static MaterialLoadingIndicatorNode IndeterminateLoadingIndicator(
        string? name = "",
        IReadOnlyList<MaterialPolygon>? shapes = null) =>
        MaterialLoadingIndicator.Indeterminate(name, shapes);

    /// <summary>A contained indicator that loops through the Material shape sequence.</summary>
    /// <param name="name">An empty string follows the localised default. Pass <see langword="null"/> for none.</param>
    /// <param name="shapes">The shapes to morph through; the default is the reference's seven.</param>
    public static MaterialLoadingIndicatorNode ContainedIndeterminateLoadingIndicator(
        string? name = "",
        IReadOnlyList<MaterialPolygon>? shapes = null) =>
        MaterialLoadingIndicator.ContainedIndeterminate(name, shapes);

    /// <summary>A flat linear indicator, 240 by 4 logical pixels, or indeterminate when <paramref name="progress"/> is null.</summary>
    public static MaterialProgressNode LinearProgress(Func<double>? progress = null) => MaterialProgress.Linear(progress);

    /// <summary>A flat circular indicator, 40 by 40 logical pixels, or indeterminate when <paramref name="progress"/> is null.</summary>
    public static MaterialProgressNode CircularProgress(Func<double>? progress = null) => MaterialProgress.Circular(progress);

    /// <summary>A wavy linear indicator, 240 by 10 logical pixels, or indeterminate when <paramref name="progress"/> is null.</summary>
    public static MaterialProgressNode WavyLinearProgress(Func<double>? progress = null) => MaterialProgress.LinearWavy(progress);

    /// <summary>A wavy circular indicator, 48 by 48 logical pixels, or indeterminate when <paramref name="progress"/> is null.</summary>
    public static MaterialProgressNode WavyCircularProgress(Func<double>? progress = null) => MaterialProgress.CircularWavy(progress);

    /// <summary>Attaches a Material tooltip to its anchor, using a fresh surface for each opening.</summary>
    /// <param name="anchor">The node described by the tooltip.</param>
    /// <param name="state">Controls whether this tooltip is open.</param>
    /// <param name="contentFactory">Creates the content, usually a plain or rich tooltip surface.</param>
    /// <param name="position">The preferred side. Start and end follow the anchor's reading direction.</param>
    /// <param name="spacing">The gap in logical pixels. Allow another eight for an optional caret.</param>
    /// <param name="enableUserInput">Whether hover, keyboard focus and touch or pen holds can open the tooltip.</param>
    /// <param name="hasAction">Whether the tooltip contains actions reachable with the keyboard.</param>
    public static PopupNode TooltipBox(Node anchor, MaterialTooltipState state, Func<Node> contentFactory,
        MaterialTooltipAnchorPosition position = MaterialTooltipAnchorPosition.Above,
        float spacing = MaterialLabel.Gap, bool enableUserInput = true, bool hasAction = false) =>
        MaterialTooltipBox.Create(anchor, state, contentFactory, position, spacing, enableUserInput, hasAction);

    /// <summary>Builds a plain tooltip for a <see cref="TooltipBox"/>.</summary>
    /// <param name="content">The hint, usually a wrapping text node.</param>
    /// <param name="showCaret">Draw an arrow pointing to the anchor.</param>
    /// <param name="maxWidth">The maximum surface width, including padding, in logical pixels.</param>
    /// <param name="containerColor">The background and caret colour. Defaults to the inverse surface.</param>
    /// <param name="contentColor">The foreground colour. Defaults to the text role on the inverse surface.</param>
    public static Node PlainTooltipSurface(Node content, bool showCaret = false,
        float maxWidth = MaterialTooltipStyles.MaxWidth,
        ColorToken? containerColor = null, ColorToken? contentColor = null) =>
        MaterialTooltipStyles.Anchored(content, showCaret, maxWidth, containerColor, contentColor);

    /// <summary>
    /// Attaches an anchored, nonmodal rich tooltip to <paramref name="anchor"/>. It opens when the pointer rests on the
    /// anchor, on a touch or pen hold, when the anchor takes keyboard focus, or when <paramref name="state"/>
    /// is opened. The tooltip prefers the space above the anchor.
    /// </summary>
    public static PopupNode RichTooltip(Node anchor, MaterialRichTooltipState state, Func<Node> contentFactory) =>
        MaterialTooltipBox.Create(anchor, state, contentFactory, hasAction: true, richShortcut: true);

    /// <summary>Attaches a rich tooltip on a preferred side, flipping at the window edge.</summary>
    /// <param name="anchor">The control described by the tooltip.</param>
    /// <param name="state">Controls the lifetime of this tooltip.</param>
    /// <param name="contentFactory">Builds a fresh surface for each opening.</param>
    /// <param name="position">The preferred side. Start and end follow the anchor's reading direction.</param>
    /// <param name="spacing">Distance between the anchor and the tooltip, in logical pixels.</param>
    /// <param name="enableUserInput">Whether hover, touch or pen holds and keyboard focus open the tooltip. The caller can always open it.</param>
    public static PopupNode RichTooltip(Node anchor, MaterialRichTooltipState state, Func<Node> contentFactory,
        MaterialTooltipAnchorPosition position, float spacing = MaterialLabel.Gap, bool enableUserInput = true) =>
        MaterialTooltipBox.Create(anchor, state, contentFactory, position, spacing, enableUserInput,
            hasAction: true, richShortcut: true);

    /// <summary>
    /// Builds one rich tooltip surface: its supporting <paramref name="text"/>, under an optional
    /// <paramref name="title"/> and over an optional <paramref name="action"/>. Call from
    /// <see cref="RichTooltip(Node, MaterialRichTooltipState, Func{Node})"/>'s content factory so every opening gets fresh nodes.
    /// </summary>
    /// <remarks>
    /// The title is set in title-small and the text in body-medium, both on-surface-variant; the action in label-large
    /// and primary. Escape, a press outside it and the pointer leaving dismiss the tooltip; it has no close control.
    /// </remarks>
    public static Node RichTooltipSurface(Node text, Node? title, Node? action) => MaterialRichTooltip.Surface(text, title, action);

    /// <summary>
    /// Builds the rich tooltip's content. Return it directly from the tooltip factory to point an optional
    /// caret at the anchor. The four colour roles follow the theme at the anchor.
    /// </summary>
    public static Node RichTooltipSurface(Node text, Node? title = null, Node? action = null,
        bool showCaret = false, MaterialRichTooltipColors? colors = null) =>
        MaterialRichTooltip.Surface(text, title, action, showCaret, colors);

    /// <summary>Creates a Material snackbar. Actions are inline by default and keyboard-operable.</summary>
    /// <remarks>Call this method on the window's UI thread when the returned node is mounted or updated.</remarks>
    public static Node Snackbar(
        string message,
        string? actionLabel = null,
        Action? onAction = null,
        Action? onDismiss = null,
        bool actionOnNewLine = false) =>
        MaterialSnackbar.Create(message, actionLabel, onAction, onDismiss, actionOnNewLine);

    /// <summary>Shows a basic dialog with caller-built content and actions. The confirmation action receives initial focus by default.</summary>
    public static MaterialDialogSession Dialog(
        WindowHost host,
        string title,
        Node content,
        Node confirmButton,
        Node? dismissButton = null,
        Node? icon = null,
        Node? initialFocus = null,
        Action? onDismiss = null,
        bool dismissOnClickOutside = true) =>
        MaterialDialog.Show(host, title, content, confirmButton, dismissButton, icon, initialFocus, onDismiss, dismissOnClickOutside);

    /// <summary>Shows the caller's own surface with the width, modal focus and motion of a Material dialog.</summary>
    /// <remarks>
    /// The name is for accessibility only. Content supplies its own background, padding, shape and controls.
    /// By default the first tab stop takes focus. Supply <paramref name="onDismissRequest"/> to handle an
    /// outside press or Escape yourself. Call <see cref="MaterialDialogSession.Dismiss"/> to accept the request.
    /// <paramref name="onDismiss"/> runs after an accepted dismissal.
    /// </remarks>
    public static MaterialDialogSession BasicAlertDialog(
        WindowHost host,
        string accessibleName,
        Node content,
        Node? initialFocus = null,
        Action? onDismiss = null,
        bool dismissOnClickOutside = true,
        bool dismissOnEscape = true,
        Action? onDismissRequest = null) =>
        MaterialDialog.ShowBasic(host, accessibleName, content, initialFocus, onDismiss, dismissOnClickOutside,
            dismissOnEscape, onDismissRequest);

    /// <summary>Shows a Material alert with optional icon, title, supporting text and dismissal action.</summary>
    /// <remarks>
    /// Give the dialog an accessible name even when it has no visible title. The primary action takes
    /// initial focus unless another control is requested. The actions stay below scrolling content.
    /// </remarks>
    public static MaterialDialogSession AlertDialog(
        WindowHost host,
        string accessibleName,
        Node confirmButton,
        Node? title = null,
        Node? text = null,
        Node? dismissButton = null,
        Node? icon = null,
        Node? initialFocus = null,
        Action? onDismiss = null,
        bool dismissOnClickOutside = true,
        bool dismissOnEscape = true,
        Action? onDismissRequest = null) =>
        MaterialDialog.ShowAlert(host, accessibleName, confirmButton, title, text, dismissButton, icon, initialFocus,
            onDismiss, dismissOnClickOutside, dismissOnEscape, onDismissRequest);

    /// <summary>Shows a full-screen dialog with a pinned title and action bar. Dismissal is explicit or via Escape.</summary>
    public static MaterialDialogSession FullScreenDialog(
        WindowHost host,
        string title,
        Node content,
        Node confirmButton,
        Node? dismissButton = null,
        Node? initialFocus = null,
        Action? onDismiss = null) =>
        MaterialDialog.ShowFullScreen(host, title, content, confirmButton, dismissButton, initialFocus, onDismiss);

    /// <summary>Creates a standard bottom sheet over the bottom edge of the caller's content.</summary>
    /// <remarks>
    /// The sheet is as tall as its content, up to the height it is given, and rests on anchors measured against that
    /// height: partially expanded shows <see cref="MaterialSheetMetrics.PeekHeight"/> of it (56 dp, SheetDefaults'
    /// SheetPeekHeight) and expanded shows all of it, so give it a bounded height (<c>.Height(360)</c>, a stretched row, a
    /// window-sized region). In an unbounded column the sheet sits open under the page. The whole sheet can be dragged
    /// and settles on an anchor when released; a press on its handle steps to the next one.
    /// </remarks>
    /// <param name="content">The page the sheet rises over.</param>
    /// <param name="sheet">The sheet's own content.</param>
    /// <param name="state">The sheet's state, if the caller keeps it; a new one otherwise.</param>
    /// <param name="metrics">The peek height; 56 when omitted.</param>
    /// <param name="shape">The polygon the sheet is drawn as, or <see langword="null"/> for its rounded top edge.</param>
    public static Node BottomSheet(
        Node content,
        Node sheet,
        MaterialBottomSheetState? state = null,
        MaterialSheetMetrics? metrics = null,
        MaterialPolygon? shape = null) =>
        MaterialBottomSheet.Standard(content, sheet, state, metrics, shape);

    /// <summary>Builds a page with a standard bottom sheet, an optional top bar and a snackbar host.</summary>
    /// <param name="content">Builds the page below the bar. Apply the supplied bottom padding to keep its end above the sheet at its peek stop.</param>
    /// <param name="sheet">Content to show below the sheet's handle.</param>
    /// <param name="state">The state controlling the sheet. A new one starts partially expanded.</param>
    /// <param name="topBar">An optional bar above the page, behind the sheet.</param>
    /// <param name="snackbarHost">A snackbar or a <see cref="MaterialSnackbarHost"/>. It sits just above the partially expanded sheet and at the bottom otherwise.</param>
    /// <param name="metrics">The peek height, 56 logical pixels by default.</param>
    /// <param name="sheetMaxWidth">How wide the centred sheet can grow. Positive infinity allows the full page width.</param>
    /// <param name="shape">An optional polygon in place of the rounded top edge.</param>
    /// <param name="sheetSwipeEnabled">Whether a drag on the sheet or its list can move it. The handle still responds to a click.</param>
    /// <param name="showDragHandle">Whether to show the handle above the sheet content.</param>
    /// <exception cref="ArgumentOutOfRangeException">The width is not positive.</exception>
    public static Node BottomSheetScaffold(
        Func<Insets, Node> content,
        Node sheet,
        MaterialBottomSheetState? state = null,
        Node? topBar = null,
        Node? snackbarHost = null,
        MaterialSheetMetrics? metrics = null,
        float sheetMaxWidth = MaterialBottomSheet.MaximumWidth,
        MaterialPolygon? shape = null,
        bool sheetSwipeEnabled = true,
        bool showDragHandle = true)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(sheet);
        if (!(sheetMaxWidth > 0))
            throw new ArgumentOutOfRangeException(nameof(sheetMaxWidth));
        // Source: BottomSheetScaffold.kt, BottomSheetScaffold passes sheetPeekHeight as the
        // body's bottom padding and sets the page's surface and content colours.
        MaterialSheetMetrics sizing = metrics ?? MaterialSheetMetrics.Default;
        Node page = content(new Insets(0, 0, 0, sizing.PeekHeight));
        return MaterialBottomSheet.Standard(page, sheet, state, sizing, shape, topBar, snackbarHost,
                sheetMaxWidth, sheetSwipeEnabled, showDragHandle)
            .Background(MaterialColors.Surface).Foreground(MaterialColors.OnSurface);
    }

    /// <summary>Shows a modal bottom sheet over the current window and returns a handle to close it.</summary>
    /// <remarks>
    /// The sheet opens at its partially expanded anchor, which shows half the window's height of it, or all of it where
    /// it is shorter than that. A press on its handle or a drag opens it fully; Escape steps a fully open sheet back to
    /// that anchor and dismisses it from there, and the scrim dismisses it at once.
    /// </remarks>
    /// <param name="host">The window to show it over.</param>
    /// <param name="content">The sheet's content, which scrolls inside it.</param>
    /// <param name="accessibleName">The dialog's name.</param>
    /// <param name="onDismiss">Runs once the sheet has closed.</param>
    /// <param name="shape">The polygon the sheet is drawn as, or <see langword="null"/> for its rounded top edge.</param>
    /// <param name="skipPartiallyExpanded">Whether the sheet opens fully instead of at its partially expanded anchor.</param>
    /// <param name="confirmHide">
    /// Asked before the sheet hides, whether the scrim, Escape, the handle, a drag or <see cref="MaterialSheetSession.Close"/>
    /// asks; returning <see langword="false"/> keeps the sheet open with its content, focus and scroll position, so the
    /// application can ask about unsaved work first and call <see cref="MaterialSheetSession.Dispose"/> or
    /// <see cref="MaterialSheetSession.Close"/> once it allows closing. Compose's <c>confirmValueChange(Hidden)</c>.
    /// </param>
    /// <param name="sheetGesturesEnabled">Whether a drag on the sheet or its content can move it. The handle still responds to a press.</param>
    /// <param name="dismissOnClickOutside">Whether a press on the scrim dismisses the sheet.</param>
    /// <param name="dismissOnEscape">Whether Escape steps the sheet down and dismisses it, as Back does on a phone.</param>
    /// <param name="sheetMaxWidth">How wide the centred sheet can grow, 640 by default.</param>
    /// <param name="showDragHandle">Whether the sheet shows its drag handle.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="sheetMaxWidth"/> is not positive.</exception>
    public static MaterialSheetSession ModalBottomSheet(
        WindowHost host,
        Node content,
        string? accessibleName = null,
        Action? onDismiss = null,
        MaterialPolygon? shape = null,
        bool skipPartiallyExpanded = false,
        Func<bool>? confirmHide = null,
        bool sheetGesturesEnabled = true,
        bool dismissOnClickOutside = true,
        bool dismissOnEscape = true,
        float sheetMaxWidth = MaterialBottomSheet.MaximumWidth,
        bool showDragHandle = true) =>
        MaterialBottomSheet.Show(host, content, accessibleName, onDismiss, shape, skipPartiallyExpanded,
            new MaterialModalSheetOptions(confirmHide, !sheetGesturesEnabled, !dismissOnClickOutside,
                !dismissOnEscape, sheetMaxWidth, !showDragHandle));

    /// <summary>Creates a standard side sheet alongside the caller's content.</summary>
    /// <param name="content">The page the sheet sits beside.</param>
    /// <param name="sheet">The sheet's own content, which scrolls inside it.</param>
    /// <param name="rightToLeft">Whether the sheet sits at the left edge; <see langword="null"/> follows the layout direction.</param>
    /// <param name="shape">The polygon the sheet is drawn as, or <see langword="null"/> for its rounded page-facing edge.</param>
    public static Node SideSheet(
        Node content,
        Node sheet,
        bool? rightToLeft = null,
        MaterialPolygon? shape = null) =>
        MaterialSideSheet.Standard(content, sheet, rightToLeft, shape);

    /// <summary>Shows a modal side sheet over the current window.</summary>
    /// <param name="host">The window to show it over.</param>
    /// <param name="content">The sheet's content, which scrolls inside it.</param>
    /// <param name="accessibleName">The dialog's name.</param>
    /// <param name="onDismiss">Runs once the sheet has closed.</param>
    /// <param name="rightToLeft">Whether the sheet sits at the left edge; <see langword="null"/> follows the window.</param>
    /// <param name="shape">The polygon the sheet is drawn as, or <see langword="null"/> for its rounded page-facing edge.</param>
    /// <param name="confirmHide">Asked before the sheet hides; returning <see langword="false"/> keeps it open, as for <see cref="ModalBottomSheet"/>.</param>
    /// <param name="dismissOnClickOutside">Whether a press on the scrim dismisses the sheet.</param>
    /// <param name="dismissOnEscape">Whether Escape dismisses the sheet.</param>
    public static MaterialSheetSession ModalSideSheet(
        WindowHost host,
        Node content,
        string? accessibleName = null,
        Action? onDismiss = null,
        bool? rightToLeft = null,
        MaterialPolygon? shape = null,
        Func<bool>? confirmHide = null,
        bool dismissOnClickOutside = true,
        bool dismissOnEscape = true) =>
        MaterialSideSheet.ShowModal(host, content, accessibleName, onDismiss, rightToLeft, shape,
            new MaterialModalSheetOptions(confirmHide, keepsOnClickOutside: !dismissOnClickOutside,
                keepsOnEscape: !dismissOnEscape));
}

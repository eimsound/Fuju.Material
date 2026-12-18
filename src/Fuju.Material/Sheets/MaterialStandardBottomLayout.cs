using Fuju.Animation;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A standard bottom sheet over its page, from BottomSheetScaffold.kt's layout: the page fills the region and the sheet
/// is placed over its bottom edge, showing as much of itself as its state has it show.
/// </summary>
internal sealed class MaterialStandardBottomLayout : Layout
{
    private readonly float _maxWidth;
    private readonly MaterialBottomSheetState _state;
    private readonly MaterialSheetMetrics _metrics;
    private readonly int _panel;
    private readonly bool _hasBar;
    private readonly bool _hasSnackbar;
    private Effect? _effect;

    public MaterialStandardBottomLayout(Node content, Node panel, float maxWidth, MaterialBottomSheetState state,
        MaterialSheetMetrics metrics, Node? topBar, Node? snackbarHost)
    {
        _maxWidth = maxWidth;
        _state = state;
        _metrics = metrics;
        // Source: BottomSheetScaffold.kt, BottomSheetScaffoldLayout paints the body, bar, sheet
        // and snackbar in that order, so even a full-height sheet leaves actions on top.
        _hasBar = topBar is not null;
        _hasSnackbar = snackbarHost is not null;
        _panel = _hasBar ? 2 : 1;
        AddChild(content);
        if (topBar is not null)
            AddChild(topBar);
        AddChild(panel);
        if (snackbarHost is not null)
            AddChild(snackbarHost);
        // Ours: the reference's scaffold fills its window, so the part of a sheet below its bottom edge is off screen;
        // this one can be a region of a page, and clips what hangs below it.
        this.Clip();
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        // Source: BottomSheetScaffold.kt, StandardBottomSheet: isHiddenAnchorAvailable = ... || !state.skipHiddenState.
        _state.HiddenIsAnchor = !_state.SkipHiddenState;
        // The panel and snackbar move without changing the measured size of the scaffold.
        _state.Attach(this, WindowHost?.Clock, InvalidateOwnLayout);
        _effect = Effect.Start(() =>
        {
            _ = _state.Visible;
            InvalidateOwnLayout();
        });
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _effect?.Dispose();
        _effect = null;
        _state.Detach();
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // Each child is measured once. Given a height, the page fills it and the sheet lies over its bottom edge; in an
        // unbounded column, where there is no edge to lie over, both keep their own heights and the sheet sits open
        // under the page.
        var loose = new Constraints(0, constraints.MaxWidth, 0, constraints.MaxHeight);
        Size bar = _hasBar ? children[1].Measure(loose) : default;
        // Source: BottomSheetScaffold.kt, BottomSheetScaffoldLayout deducts the bar from
        // the body's height only. The sheet can cover the whole page, including the bar.
        float available = Math.Max(0, constraints.MaxHeight - bar.Height);
        Size page = children[0].Measure(new Constraints(
            constraints.HasBoundedWidth ? constraints.MaxWidth : 0, constraints.MaxWidth,
            constraints.HasBoundedHeight ? available : 0, available));
        children[0].Place(0, bar.Height);
        if (_hasBar)
            children[1].Place(0, 0);

        // Ours: when neither the page nor the sheet limits the width, use the standard
        // sheet width as the preferred size instead of handing children an infinite minimum.
        float preferred = float.IsFinite(_maxWidth) ? _maxWidth : MaterialBottomSheet.MaximumWidth;
        float width = constraints.HasBoundedWidth ? constraints.MaxWidth
            : Math.Max(Math.Max(page.Width, bar.Width), Math.Max(constraints.MinWidth, preferred));
        // Source: BottomSheetScaffold.kt, StandardBottomSheet: widthIn(max = sheetMaxWidth)
        // .fillMaxWidth().requiredHeightIn(min = peekHeight).
        float panelWidth = Math.Min(width, _maxWidth);
        float peek = _metrics.PeekHeight;
        Size panel = children[_panel].Measure(new Constraints(panelWidth, panelWidth,
            Math.Min(peek, constraints.MaxHeight), constraints.MaxHeight));
        float height = constraints.HasBoundedHeight ? constraints.MaxHeight
            : Math.Max(constraints.MinHeight, bar.Height + page.Height + panel.Height);
        // Source: BottomSheetScaffold.kt, draggableAnchors: PartiallyExpanded at layoutHeight - peekHeight,
        // unless zero or the sheet is exactly that tall. Expanded at layoutHeight - sheetHeight.
        bool partial = constraints.HasBoundedHeight && peek > 0 && peek != panel.Height;
        _state.SetAnchors(partial ? Math.Min(peek, panel.Height) : float.NaN, panel.Height > 0 ? panel.Height : float.NaN);
        float top = height - (constraints.HasBoundedHeight ? _state.Visible : panel.Height);
        children[_panel].Place((width - panelWidth) / 2, top);
        if (_hasSnackbar)
        {
            // Source: BottomSheetScaffoldLayout, snackbarOffsetY follows the live sheet offset
            // only while the last settled value is PartiallyExpanded.
            LayoutChild host = children[_panel + 1];
            float bottom = _state.CurrentValue == MaterialSheetValue.PartiallyExpanded ? top : height;
            Size snackbar = host.Measure(new Constraints(0, width, 0, height));
            host.Place((width - snackbar.Width) / 2, bottom - snackbar.Height);
        }
        return new Size(width, height);
    }
}

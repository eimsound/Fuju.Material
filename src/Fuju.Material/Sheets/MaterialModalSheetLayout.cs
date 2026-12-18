using Fuju.Animation;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The overlay layout of a modal sheet: a scrim under the sheet, and the sheet placed where its state has it.</summary>
internal sealed class MaterialModalSheetLayout : Layout
{
    private readonly SheetEdge _edge;
    private readonly float _maxWidth;
    private readonly WindowHost _host;
    private readonly MaterialBottomSheetState _state;
    private readonly MaterialSafeDrawing _insets;

    /// <summary>How opaque the scrim is, from zero to one, before <see cref="MaterialColors.ScrimOpacity"/> scales it.</summary>
    public readonly Animated<float> ScrimAlpha;

    /// <summary>Creates the overlay around a sheet at the given edge.</summary>
    /// <param name="edge">The edge the sheet is anchored to.</param>
    /// <param name="maxWidth">The sheet's maximum width.</param>
    /// <param name="rightToLeft">Whether the sheet is mirrored; <see langword="null"/> follows the host.</param>
    /// <param name="host">The window the overlay covers.</param>
    /// <param name="state">The sheet's state, which this layout anchors.</param>
    public MaterialModalSheetLayout(SheetEdge edge, float maxWidth, bool? rightToLeft, WindowHost host,
        MaterialBottomSheetState state)
    {
        _edge = edge;
        _maxWidth = maxWidth;
        _host = host;
        _state = state;
        _insets = new MaterialSafeDrawing(this, InvalidateLayout);
        ScrimAlpha = Animated.Create(0, host.Clock);
        if (rightToLeft is { } rtl)
            this.Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
        state.HiddenIsAnchor = true;
        state.Attach(this, host.Clock, InvalidateLayout);
        state.ValueChanged += FadeScrim;
        Binding<float>.Start(this, () => _state.Visible,
            static (node, _) => ((MaterialModalSheetLayout)node).InvalidateLayout());
    }

    /// <inheritdoc/>
    protected override void OnMount() => _insets.Mount();

    /// <inheritdoc/>
    protected override void OnUnmount() => _insets.Unmount();

    /// <summary>Puts the scrim and the sheet under the overlay.</summary>
    public void SetChildren(Node scrim, Node panel)
    {
        AddChild(scrim);
        AddChild(panel);
    }

    /// <summary>Stops following the state, once the overlay has been removed.</summary>
    public void Release()
    {
        _state.ValueChanged -= FadeScrim;
        _state.Detach();
        ScrimAlpha.Stop();
    }

    /// <summary>
    /// Fades the scrim in while the sheet is heading anywhere but hidden, and out otherwise, apart from the sheet's own
    /// movement.
    /// </summary>
    // Source: ModalBottomSheet.kt, ModalBottomSheet: isScrimVisible = sheetState.targetValue != Hidden, animated by
    // animateFloatAsState on MotionSchemeKeyTokens.DefaultEffects.
    private void FadeScrim()
    {
        float target = _state.TargetValue != MaterialSheetValue.Hidden ? 1 : 0;
        if (_host.Clock.ReducesMotion)
            ScrimAlpha.SnapTo(target);
        else
            _ = ScrimAlpha.AnimateTo(target, MaterialMotionTokens.EffectsDefault.At(this));
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.HasBoundedWidth
            ? Math.Min(constraints.MaxWidth, _host.Size.Width)
            : _host.Size.Width;
        float height = constraints.HasBoundedHeight
            ? Math.Min(constraints.MaxHeight, _host.Size.Height)
            : _host.Size.Height;
        Size size = constraints.Constrain(new Size(width, height));

        // Each child is measured once.
        children[0].Measure(Constraints.Tight(size));
        children[0].Place(0, 0);

        float panelWidth = Math.Min(size.Width, _maxWidth);
        if (_edge == SheetEdge.Bottom)
        {
            // Source: BottomSheet.kt, BottomSheetImpl: the sheet is as tall as its content up to the height it is given,
            // which for ModalBottomSheet is the window's. Ours: the reference lets a full sheet reach the top edge and pads
            // its content by the part of the status bar it covers; here the sheet stops under the status bar.
            float tallest = Math.Max(0, size.Height - _insets.Edges.Top);
            Size panel = children[1].Measure(new Constraints(panelWidth, panelWidth, 0, tallest));
            // Source: BottomSheet.kt, draggableAnchors and calculatePartiallyExpandedOffset with
            // isBottomSheetPartiallyExpandedDeterministicEnabled (true by default): Hidden at the full height,
            // PartiallyExpanded showing min(fullHeight / 2, sheetHeight), Expanded showing the whole sheet.
            float expanded = Math.Min(panel.Height, size.Height);
            _state.SetAnchors(
                MathF.Min(size.Height / 2, panel.Height),
                panel.Height > 0 ? expanded : float.NaN);
            children[1].Place((size.Width - panelWidth) / 2, size.Height - _state.Visible);
        }
        else
        {
            // Ours: the reference has no side sheet. It spans the window's height, as the official side sheet spec
            // draws it, and has the two values a sheet without a partial anchor has.
            children[1].Measure(Constraints.Tight(new Size(panelWidth, size.Height)));
            _state.SetAnchors(float.NaN, panelWidth > 0 ? panelWidth : float.NaN);
            // Flow-relative: the end edge is the window's left in a right-to-left layout.
            children[1].Place(size.Width - _state.Visible, 0);
        }

        return size;
    }
}

using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The visible panel of a standard bottom sheet: its handle row above its content.</summary>
internal sealed class MaterialStandardBottomPanel : Layout
{
    private const int HandleIndex = 0;
    private const int BodyIndex = 1;

    private readonly MaterialBottomSheetState _state;
    private readonly PathBuilder _path = new();
    private MaterialPolygon? _shape;

    /// <summary>Creates the panel around its handle and body.</summary>
    public MaterialStandardBottomPanel(Node body, Node handle, MaterialBottomSheetState state)
    {
        _state = state;
        AddChild(handle);
        AddChild(body);
        handle.OnControlKeyDown(OnHandleKey, first: true);
        handle.TestId("material-bottom-sheet-handle");
    }

    /// <summary>Draws the panel as a polygon from the shape family instead of rounding its top pair.</summary>
    /// <remarks>
    /// Ours: the reference shapes a sheet with corners, so a polygon sheet has no counterpart there. The panel and its content
    /// are clipped to the outline, drawing and hit testing alike.
    /// </remarks>
    internal MaterialPolygon? Shape
    {
        get => _shape;
        set
        {
            _shape = value;
            ClipShape = value?.ToShape();
            InvalidatePaint();
        }
    }

    /// <inheritdoc/>
    protected override void PaintContent(PaintContext context) => MaterialSheetShape.Paint(context, Bounds.Size, _path, _shape);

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

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // The panel is content-sized when nothing bounds its height — a gallery column does not — and takes what it is
        // given when something does, up to its own maximum. Reading MaxHeight without that check made the panel
        // infinite in an unbounded column and pushed it out of the window.
        float rowHeight = Math.Min(MaterialSheetLayoutMetrics.HandleSize,
            constraints.HasBoundedHeight ? constraints.MaxHeight : MaterialSheetLayoutMetrics.HandleSize);
        // The body is measured once, as wide as the panel and no taller than the room under the handle.
        float heightCap = Math.Min(MaterialSheetLayoutMetrics.MaximumHeight,
            constraints.HasBoundedHeight ? constraints.MaxHeight : float.PositiveInfinity);
        float bodyCap = Math.Max(0, heightCap - rowHeight);
        Size body = children[BodyIndex].Measure(constraints.HasBoundedWidth
            ? new Constraints(constraints.MaxWidth, constraints.MaxWidth, 0, bodyCap)
            : new Constraints(0, float.PositiveInfinity, 0, bodyCap));
        float naturalHeight = Math.Min(MaterialSheetLayoutMetrics.MaximumHeight, rowHeight + body.Height);
        float width = constraints.HasBoundedWidth ? constraints.MaxWidth : body.Width;
        float height = constraints.HasBoundedHeight
            ? Math.Min(constraints.MaxHeight, naturalHeight)
            : naturalHeight;
        Size size = constraints.Constrain(new Size(width, height));

        // The handle is a centred square target, and the strip beside it belongs to the sheet: a caller that wants a
        // close action puts one in the content, where the reference leaves it too.
        rowHeight = Math.Min(MaterialSheetLayoutMetrics.HandleSize, height);
        children[HandleIndex].Measure(Constraints.Tight(
            new Size(Math.Min(MaterialSheetLayoutMetrics.HandleSize, width), rowHeight)));
        children[HandleIndex].Place((width - children[HandleIndex].Size.Width) / 2, 0);

        children[BodyIndex].Place(0, rowHeight);
        return size;
    }
}

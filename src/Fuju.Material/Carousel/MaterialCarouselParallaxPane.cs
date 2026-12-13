using Fuju.Graphics;

namespace Fuju.Material;

/// <summary>Clips a carousel item to its mask and moves its content by the parallax distance.</summary>
/// <remarks>The node keeps the item's own size, so keyboard anchors and semantics do not move with the mask; only
/// painting is clipped, as the reference's layer clip is.</remarks>
internal sealed class MaterialCarouselParallaxPane : Node
{
    private float _maskStart;
    private float _maskEnd;
    private float _parallax;
    private readonly float _cornerRadius;

    internal MaterialCarouselParallaxPane(Node content, float cornerRadius = 0)
    {
        _cornerRadius = cornerRadius;
        AddChild(content);
    }

    internal void SetParallax(in MaterialCarouselParallaxInfo info)
    {
        if (_maskStart.Equals(info.MaskStart) && _maskEnd.Equals(info.MaskEnd) &&
            _parallax.Equals(info.Parallax))
        {
            return;
        }

        _maskStart = info.MaskStart;
        _maskEnd = info.MaskEnd;
        _parallax = info.Parallax;
        InvalidatePaint();
    }

    /// <inheritdoc/>
    protected override void PaintChildren(PaintContext context)
    {
        float width = Bounds.Width;
        if (!(width > 0) || !(_maskEnd > _maskStart))
        {
            return;
        }

        // The reading direction puts the item's logical start at its right edge and turns the content the other way.
        float start = IsRightToLeft ? width - _maskEnd : _maskStart;
        float end = IsRightToLeft ? width - _maskStart : _maskEnd;
        float shift = IsRightToLeft ? -_parallax : _parallax;
        // Source: carousel/CarouselParallaxScrollEffect.kt, MaskShape.createOutline: the item's shape is made for the
        // mask's size, so a cut edge keeps its corners; a corner is at most half the shorter side.
        bool masked = start > 0 || end < width || _cornerRadius > 0;
        float radius = MathF.Min(_cornerRadius, MathF.Min(end - start, Bounds.Height) / 2f);
        if (masked && !context.PushClip(new Rect(start, 0, end - start, Bounds.Height), new CornerRadii(radius)))
        {
            return;
        }

        PaintContext.TransformState? transform = shift == 0
            ? null
            : context.PushTransform(shift, 0, 1, 0, 0, subpixel: true);
        base.PaintChildren(context);
        if (transform is { } state)
        {
            context.PopTransform(state);
        }

        if (masked)
        {
            context.PopClip();
        }
    }
}

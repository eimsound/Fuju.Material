// Adapted from PullToRefresh.kt, Copyright 2023 The Android Open Source Project,
// licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).
using Fuju.Graphics;
using Fuju.Styling;

namespace Fuju.Material;

/// <summary>The circular arrow shown while the user is pulling.</summary>
internal sealed class MaterialPullToRefreshArrow : Node
{
    // Source: PullToRefresh.kt, SpinnerSize, StrokeWidth, ArcRadius, ArrowWidth and ArrowHeight.
    internal const float Side = 16;
    internal const float Stroke = 2.5f;
    private const float Radius = 5.5f + Stroke / 2;
    private const float ArrowWidth = 10;
    private const float ArrowHeight = 5;

    private readonly PathBuilder _path = new();
    private float _progress;

    public MaterialPullToRefreshArrow(MaterialPullToRefreshState state)
    {
        // Source: CircularArrowProgressIndicator, targetAlpha, MinAlpha and MaxAlpha.
        this.Width(Side).Height(Side)
            .Opacity(() => state.DistanceFraction >= 1 ? 1f : .3f)
            .Transition(StyleProperties.Opacity, MaterialMotionTokens.EffectsDefault);
        Binding<float>.Start(this, () => state.DistanceFraction, static (node, progress) =>
        {
            var arrow = (MaterialPullToRefreshArrow)node;
            arrow._progress = progress;
            arrow.InvalidatePaint();
        });
    }

    protected override void PaintContent(PaintContext context)
    {
        // Source: PullToRefresh.kt, ArrowValues and MaxProgressArc. The canvas also rotates by the
        // raw rotation in degrees, in addition to startAngle and endAngle measured in turns.
        float adjusted = Math.Max(Math.Min(1, _progress) - .4f, 0) * 5 / 3;
        if (adjusted == 0)
            return;
        float rotation = (-.25f + .4f * adjusted + MaterialPullToRefreshDefaults.Tension(_progress)) * .5f;
        float start = rotation * 360 + rotation;
        float sweep = adjusted * .8f * 360;
        Point center = new(Bounds.Width / 2, Bounds.Height / 2);
        Color color = context.Theme.Get(MaterialColors.OnSurfaceVariant);
        _path.Clear();
        _path.AddArc(center, Radius, start, sweep);
        context.StrokePath(_path, default, 1, color, Stroke, StrokeJoin.Miter, StrokeCap.Butt);

        // Source: drawArrow, an open, stroked triangle at the arc's end.
        float angle = (start + sweep - Stroke) * (MathF.PI / 180);
        (float sin, float cos) = MathF.SinCos(angle);
        float half = ArrowWidth * adjusted / 2;
        Point left = Rotate(Radius - half, -Stroke);
        Point tip = Rotate(Radius, ArrowHeight * adjusted - Stroke);
        Point right = Rotate(Radius + half, -Stroke);
        _path.Clear();
        _path.MoveTo(left.X, left.Y).LineTo(tip.X, tip.Y).LineTo(right.X, right.Y);
        context.StrokePath(_path, default, 1, color, Stroke, StrokeJoin.Miter, StrokeCap.Butt);

        Point Rotate(float x, float y) => new(center.X + x * cos - y * sin, center.Y + x * sin + y * cos);
    }
}

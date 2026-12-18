using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The exposed dropdown's trailing chevron: the filled triangle the reference draws, turned over while its menu is open
/// (ExposedDropdownMenuDefaults rotates its trailing icon by 180 degrees).
/// </summary>
internal sealed class MaterialChevron : Layout, IAnimator
{
    /// <summary>The angle in degrees between the closed and open arrow.</summary>
    internal const float OpenAngle = 180;

    private readonly CanvasNode _canvas;
    private Track _angle;
    private float _target;
    private AnimationClock? _clock;

    internal MaterialChevron()
    {
        _canvas = Canvas(Paint);
        AddChild(_canvas);
    }

    internal void Bind(Func<bool> isOpen)
    {
        Retarget(isOpen());
        Binding<bool>.Start(this, isOpen, static (node, open) => ((MaterialChevron)node).Retarget(open));
    }

    private void Retarget(bool open)
    {
        float target = open ? OpenAngle : 0;
        if (target == _target)
            return;
        _target = target;
        AnimationClock? clock = WindowHost is { IsShowing: true } host ? host.Clock : null;
        if (clock is null || clock.ReducesMotion)
        {
            _clock?.Remove(this);
            _clock = null;
            _angle.SnapTo(new Vector4(target, 0, 0, 0));
        }
        else
        {
            _angle.StartSpring(_angle.Value, new Vector4(target, 0, 0, 0), MaterialMotionTokens.SpatialFast.At(this));
            _clock = clock;
            if (!clock.IsAnimating(this))
                clock.Add(this);
        }

        _canvas.InvalidatePaint();
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        bool running = _angle.Advance(now, reduceMotion);
        _canvas.InvalidatePaint();
        if (!running)
            _clock = null;
        return running;
    }

    protected override void OnUnmount()
    {
        _clock?.Remove(this);
        _clock = null;
        base.OnUnmount();
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(MaterialTextFieldTokens.IconSlot, MaterialTextFieldTokens.IconSlot));
        children[0].Measure(Constraints.Tight(size));
        children[0].Place(0, 0);
        return size;
    }

    private void Paint(CanvasContext context)
    {
        Size size = context.Size;
        if (!(size.Width > 0) || !(size.Height > 0))
            return;
        float centerX = size.Width / 2, centerY = size.Height / 2;
        float half = MaterialTextFieldTokens.IconSize / 2;
        float radians = _angle.Value.X * MathF.PI / 180;
        float cos = MathF.Cos(radians), sin = MathF.Sin(radians);

        // A downward triangle of the reference's proportions, rotated about the icon's centre.
        Span<Point> corners =
        [
            Rotate(-half * 0.5f, -half * 0.375f),
            Rotate(half * 0.5f, -half * 0.375f),
            Rotate(0, half * 0.4375f),
        ];
        PathBuilder path = context.NewPath();
        path.MoveTo(corners[0].X, corners[0].Y)
            .LineTo(corners[1].X, corners[1].Y)
            .LineTo(corners[2].X, corners[2].Y)
            .Close();
        context.FillPath(path, context.Resolve(MaterialColors.OnSurfaceVariant));

        Point Rotate(float x, float y) => new(
            centerX + (x * cos) - (y * sin),
            centerY + (x * sin) + (y * cos));
    }
}

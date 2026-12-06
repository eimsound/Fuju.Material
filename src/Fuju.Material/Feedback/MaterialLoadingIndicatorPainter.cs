using Fuju.Graphics;

namespace Fuju.Material;

/// <summary>The values a loading indicator's painting reads: the frame it is in and the shapes it turns through.</summary>
internal readonly struct MaterialLoadingIndicatorPaintState
{
    internal MaterialLoadingIndicatorPaintState(double shown, bool indeterminate, long startTicks, long nowTicks,
        float scaleFactor, IReadOnlyList<MaterialPolygonMorph> morphs)
    {
        Shown = shown;
        Indeterminate = indeterminate;
        StartTicks = startTicks;
        NowTicks = nowTicks;
        ScaleFactor = scaleFactor;
        Morphs = morphs;
    }

    internal double Shown { get; }
    internal bool Indeterminate { get; }
    internal long StartTicks { get; }
    internal long NowTicks { get; }
    internal float ScaleFactor { get; }
    internal IReadOnlyList<MaterialPolygonMorph> Morphs { get; }
}

/// <summary>
/// Draws the loading indicator: the contained circle, and one morph frame of the shape sequence, scaled and turned. The
/// node owns the value, the cycle and the semantics; this owns the frame's geometry, the morph timing and the paint.
/// </summary>
internal sealed class MaterialLoadingIndicatorPainter
{
    // Source: AndroidX LoadingIndicator.kt: MorphIntervalMillis and GlobalRotationDurationMillis.
    private const int MorphIntervalMilliseconds = 650; // Source: LoadingIndicator.kt, MorphIntervalMillis.
    private const int GlobalRotationMilliseconds = 4666; // Source: LoadingIndicator.kt, GlobalRotationDurationMillis.
    // Source: AndroidX LoadingIndicator.kt: spring(dampingRatio=.6, stiffness=200, visibilityThreshold=.1).
    private const float SpringDamping = .6f;
    private const float SpringStiffness = 200f;

    private static readonly long MorphInterval = TimeSpan.FromMilliseconds(MorphIntervalMilliseconds).Ticks;
    private static readonly long GlobalRotationDuration = TimeSpan.FromMilliseconds(GlobalRotationMilliseconds).Ticks;

    private readonly PathBuilder _path = new();
    private readonly PathBuilder _containerPath = new();

    /// <summary>Draws the indicator's current frame into its own bounds.</summary>
    internal void Paint(PaintContext context, Size size, in MaterialLoadingIndicatorPaintState state, bool contained,
        Color primary, Color primaryContainer, Color onPrimaryContainer, MaterialPolygon? containerShape = null)
    {
        float width = size.Width, height = size.Height;
        if (!context.PushClip(new Rect(0, 0, width, height), default))
            return;

        if (contained)
        {
            if (containerShape is null)
            {
                float side = MathF.Min(width, height);
                _containerPath.Clear()
                    .MoveTo(width / 2, (height / 2) - (side / 2))
                    .AddArc(new Point(width / 2, height / 2), side / 2, -90, 360)
                    .Close();
            }
            else
            {
                _containerPath.Clear();
                MaterialPolygon normalized = containerShape.Normalized();
                bool first = true;
                foreach (MaterialPolygonCubic cubic in normalized.Cubics)
                {
                    if (first)
                    {
                        _containerPath.MoveTo(cubic.Anchor0.X * width, cubic.Anchor0.Y * height);
                        first = false;
                    }
                    _containerPath.CubicTo(cubic.Control0.X * width, cubic.Control0.Y * height,
                        cubic.Control1.X * width, cubic.Control1.Y * height,
                        cubic.Anchor1.X * width, cubic.Anchor1.Y * height);
                }
                _containerPath.Close();
            }
            context.FillPath(_containerPath, default, 1, primaryContainer);
        }

        (int index, float morph, float morphRotation, float globalRotation) frame = state.Indeterminate
            ? IndeterminateState(state.StartTicks, state.NowTicks, state.Morphs.Count)
            : DeterminateState(state.Shown, state.Morphs.Count);
        float activeScale = MathF.Min(width, height) * state.ScaleFactor;
        float radians = (frame.morphRotation + frame.globalRotation) * MathF.PI / 180;
        float sin = MathF.Sin(radians), cos = MathF.Cos(radians);
        IReadOnlyList<MaterialPolygonCubic> cubics = state.Morphs[frame.index].CubicsAt(frame.morph);

        // The frame is placed by its own middle, as LoadingIndicator.kt's processPath does, and then centred again once it has
        // turned: a shape whose middle is not the middle of its box — a pentagon's bounds are not centred on its centre — would
        // otherwise orbit, and turning it about the box's middle would let a lopsided frame drift off centre. Ours: the
        // second centring, which the reference leaves to the canvas's own rotation.
        Rect frameBounds = TightBounds(cubics);
        float middleX = frameBounds.X + (frameBounds.Width / 2), middleY = frameBounds.Y + (frameBounds.Height / 2);
        var placed = new MaterialPolygonCubic[cubics.Count];
        MaterialBounds turned = default;
        for (int i = 0; i < cubics.Count; i++)
        {
            MaterialPolygonCubic cubic = cubics[i];
            Transform(cubic.Anchor0, activeScale, width / 2, height / 2, sin, cos, middleX, middleY, out float ax, out float ay);
            Transform(cubic.Control0, activeScale, width / 2, height / 2, sin, cos, middleX, middleY, out float c0x, out float c0y);
            Transform(cubic.Control1, activeScale, width / 2, height / 2, sin, cos, middleX, middleY, out float c1x, out float c1y);
            Transform(cubic.Anchor1, activeScale, width / 2, height / 2, sin, cos, middleX, middleY, out float bx, out float by);
            placed[i] = new MaterialPolygonCubic(
                new Point(ax, ay), new Point(c0x, c0y), new Point(c1x, c1y), new Point(bx, by));
            turned = placed[i].IncludeTightBounds(turned);
        }

        Rect turnedBounds = turned.ToRect();
        float shiftX = (width / 2) - (turnedBounds.X + (turnedBounds.Width / 2));
        float shiftY = (height / 2) - (turnedBounds.Y + (turnedBounds.Height / 2));
        _path.Clear();
        for (int i = 0; i < placed.Length; i++)
        {
            MaterialPolygonCubic cubic = placed[i];
            if (i == 0)
                _path.MoveTo(cubic.Anchor0.X + shiftX, cubic.Anchor0.Y + shiftY);
            _path.CubicTo(cubic.Control0.X + shiftX, cubic.Control0.Y + shiftY,
                cubic.Control1.X + shiftX, cubic.Control1.Y + shiftY, cubic.Anchor1.X + shiftX, cubic.Anchor1.Y + shiftY);
        }

        _path.Close();
        context.FillPath(_path, default, 1, contained ? onPrimaryContainer : primary);
        context.PopClip();
    }

    /// <summary>
    /// How far a shape has to shrink to stay inside a box of its own size while it turns, from the indicator's
    /// <c>max(scaleX, scaleY)</c> choice per polygon: its widest side against the circle its furthest point sweeps.
    /// </summary>
    internal static float RotationSafeScale(MaterialPolygon shape)
    {
        MaterialPolygon normalized = shape.Normalized();
        Rect bounds = normalized.Bounds();
        float widest = MathF.Max(bounds.Width, bounds.Height);
        float diameter = MathF.Max(.0001f, normalized.MaxRadius * 2);
        return widest / diameter;
    }

    /// <summary>The morph fraction an indeterminate indicator has reached after the elapsed spring.</summary>
    internal static float SpringProgress(float seconds) => Math.Clamp(SpringValue(seconds), 0, 1);

    /// <summary>The frame and within-frame fraction a determinate value selects.</summary>
    internal static (int index, double fraction) Segment(double value, int count)
    {
        double scaled = Math.Clamp(value, 0, 1) * count;
        int index = Math.Min((int)scaled, count - 1);
        return (index, value >= 1 ? 1 : scaled - index);
    }

    private static (int index, float morph, float morphRotation, float globalRotation) DeterminateState(double shown, int count)
    {
        (int index, double fraction) = Segment(shown, count - 1);
        return (index, (float)fraction, (float)(-shown * 180), 0);
    }

    private static (int index, float morph, float morphRotation, float globalRotation) IndeterminateState(
        long start, long now, int count)
    {
        long elapsed = Math.Max(0, now - Math.Max(0, start));
        int index = (int)(elapsed / MorphInterval % count);
        float seconds = (float)(elapsed % MorphInterval) / TimeSpan.TicksPerSecond;
        float spring = SpringValue(seconds);
        float morphRotation = ((index + 1) * 90) + (spring * 90);
        float globalRotation = (float)(elapsed % GlobalRotationDuration) / GlobalRotationDuration * 360;
        return (index, Math.Clamp(spring, 0, 1), morphRotation, globalRotation);
    }

    // Analytical unit-mass under-damped spring response. The source uses Animatable.spring and
    // hides numerical overshoot by clamping morph geometry to [0,1]. The 650ms delayed restart
    // and angle still use this spring value, matching the source's separate morph and rotation.
    private static float SpringValue(float seconds)
    {
        float omega = MathF.Sqrt(SpringStiffness);
        float damped = omega * MathF.Sqrt(1 - (SpringDamping * SpringDamping));
        float coefficient = SpringDamping / MathF.Sqrt(1 - (SpringDamping * SpringDamping));
        return 1 - (MathF.Exp(-SpringDamping * omega * seconds)
            * (MathF.Cos(damped * seconds) + (coefficient * MathF.Sin(damped * seconds))));
    }

    /// <summary>
    /// The box an outline covers as it is drawn, from the curves' extremes: a canvas reports a path's tight bounds, and a
    /// rounded corner's control points lie outside the curve they shape.
    /// </summary>
    private static Rect TightBounds(IReadOnlyList<MaterialPolygonCubic> cubics)
    {
        MaterialBounds bounds = default;
        foreach (MaterialPolygonCubic cubic in cubics)
            bounds = cubic.IncludeTightBounds(bounds);
        return bounds.ToRect();
    }

    /// <summary>
    /// Places a point of the outline in the box: scaled about the outline's own middle, then turned about the box's middle, as
    /// the reference scales the path and turns the canvas.
    /// </summary>
    private static void Transform(Point point, float scale, float cx, float cy, float sin, float cos,
        float middleX, float middleY, out float x, out float y)
    {
        float dx = (point.X - middleX) * scale, dy = (point.Y - middleY) * scale;
        x = cx + (dx * cos) - (dy * sin);
        y = cy + (dx * sin) + (dy * cos);
    }
}

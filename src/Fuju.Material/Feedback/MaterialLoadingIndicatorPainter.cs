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
/// Draws the loading indicator: the contained form's container, and one morph frame of the shape sequence, scaled and turned. The
/// node owns the value, the cycle and the semantics; this owns the frame's geometry, the morph timing and the paint.
/// </summary>
internal sealed class MaterialLoadingIndicatorPainter
{
    private const int MorphIntervalMilliseconds = 650; // Source: LoadingIndicator.kt, MorphIntervalMillis.
    private const int GlobalRotationMilliseconds = 4666; // Source: LoadingIndicator.kt, GlobalRotationDurationMillis.
    // Source: LoadingIndicator.kt, LoadingIndicatorImpl: spring(dampingRatio = 0.6f, stiffness = 200f,
    // visibilityThreshold = 0.1f).
    private const float SpringDamping = .6f;
    private const float SpringStiffness = 200f;
    private const float SpringVisibilityThreshold = .1f;

    /// <summary>How long the morph's spring runs before the animation ends and its value becomes the target.</summary>
    internal static readonly float SpringSeconds = SpringDurationMilliseconds() / 1000f;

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
                // Source: LoadingIndicatorTokens.kt, ContainerShape = CornerFull: the box clipped to corners of half
                // its shorter side, a circle only while the box is square.
                float r = MathF.Min(width, height) / 2;
                _containerPath.Clear()
                    .MoveTo(r, 0)
                    .LineTo(width - r, 0)
                    .AddArc(new Point(width - r, r), r, -90, 90)
                    .LineTo(width, height - r)
                    .AddArc(new Point(width - r, height - r), r, 0, 90)
                    .LineTo(r, height)
                    .AddArc(new Point(r, height - r), r, 90, 90)
                    .LineTo(0, r)
                    .AddArc(new Point(r, r), r, 180, 90)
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
        LastMorphRotation = frame.morphRotation;
        float radians = (frame.morphRotation + frame.globalRotation) * MathF.PI / 180;
        float sin = MathF.Sin(radians), cos = MathF.Cos(radians);
        IReadOnlyList<MaterialPolygonCubic> cubics = state.Morphs[frame.index].CubicsAt(frame.morph);

        // Source: LoadingIndicator.kt, processPath and the `rotate` around it: the frame is scaled, moved so that the
        // middle of its bounds is the middle of the box, and the canvas is then turned about the middle of the box.
        // Nothing centres it again once it has turned.
        Rect frameBounds = PathBounds(cubics);
        float middleX = frameBounds.X + (frameBounds.Width / 2), middleY = frameBounds.Y + (frameBounds.Height / 2);
        _path.Clear();
        for (int i = 0; i < cubics.Count; i++)
        {
            MaterialPolygonCubic cubic = cubics[i];
            Transform(cubic.Control0, activeScale, width / 2, height / 2, sin, cos, middleX, middleY, out float c0x, out float c0y);
            Transform(cubic.Control1, activeScale, width / 2, height / 2, sin, cos, middleX, middleY, out float c1x, out float c1y);
            Transform(cubic.Anchor1, activeScale, width / 2, height / 2, sin, cos, middleX, middleY, out float bx, out float by);
            if (i == 0)
            {
                Transform(cubic.Anchor0, activeScale, width / 2, height / 2, sin, cos, middleX, middleY, out float ax, out float ay);
                _path.MoveTo(ax, ay);
                LastFirstPoint = new Point(ax, ay);
            }

            _path.CubicTo(c0x, c0y, c1x, c1y, bx, by);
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

    /// <summary>The last frame's turn from its morphs alone, for tests.</summary>
    internal float LastMorphRotation { get; private set; }

    /// <summary>Where the last frame's outline started, for tests.</summary>
    internal Point LastFirstPoint { get; private set; }

    /// <summary>The morph progress an indeterminate indicator has reached this long into a morph interval.</summary>
    internal static float SpringProgress(float seconds) => SpringValue(seconds % (MorphIntervalMilliseconds / 1000f));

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
        // Source: LoadingIndicator.kt, LoadingIndicatorImpl: morphRotationTargetAngle starts at a quarter turn and takes
        // another, modulo a full turn, with every morph; it counts morphs, not places in the shape sequence, so it does
        // not start again when the sequence does.
        float morphRotation = ((elapsed / MorphInterval + 1) % 4 * 90) + (spring * 90);
        float globalRotation = (float)(elapsed % GlobalRotationDuration) / GlobalRotationDuration * 360;
        // Source: LoadingIndicator.kt, LoadingIndicatorImpl: `progress = morphProgress.value` goes to Morph.toPath as
        // it is, overshoot included (the comment beside it speaks of a coerced value, but nothing coerces it), and
        // the same value turns the shape.
        return (index, spring, morphRotation, globalRotation);
    }

    // Source: LoadingIndicator.kt, LoadingIndicatorImpl with animation-core's FloatSpringSpec.getDurationNanos and
    // TargetBasedAnimation.getValueFromNanos: the spring's value is read until the estimated duration has passed and is
    // the target from then on, so the overshoot ends in a step back to 1; the next morph starts 650 ms after this one
    // did. The value itself is the unit-mass under-damped response SpringSimulation computes.
    private static float SpringValue(float seconds)
    {
        if (seconds >= SpringSeconds)
            return 1;
        float omega = MathF.Sqrt(SpringStiffness);
        float damped = omega * MathF.Sqrt(1 - (SpringDamping * SpringDamping));
        float coefficient = SpringDamping / MathF.Sqrt(1 - (SpringDamping * SpringDamping));
        return 1 - (MathF.Exp(-SpringDamping * omega * seconds)
            * (MathF.Cos(damped * seconds) + (coefficient * MathF.Sin(damped * seconds))));
    }

    // Source: animation-core SpringEstimation.kt, estimateAnimationDurationMillis and estimateUnderDamped, called as
    // FloatSpringSpec.getDurationNanos calls it: displacement and velocity divided by the visibility threshold, delta 1.
    private static long SpringDurationMilliseconds()
    {
        double dampingCoefficient = 2.0 * SpringDamping * Math.Sqrt(SpringStiffness);
        double partialRoot = (dampingCoefficient * dampingCoefficient) - (4.0 * SpringStiffness);
        double rootReal = -dampingCoefficient * 0.5;
        double rootImaginary = Math.Sqrt(Math.Abs(partialRoot)) * 0.5;
        double p0 = Math.Abs((0f - 1f) / SpringVisibilityThreshold);
        double c2 = -rootReal * p0 / rootImaginary;
        double c = Math.Sqrt((p0 * p0) + (c2 * c2));
        return (long)(Math.Log(1.0 / c) / rootReal * 1000.0);
    }

    /// <summary>
    /// The bounds <c>processPath</c> centres by, <c>Path.getBounds()</c>.
    /// </summary>
    // Ours: taken as the box of the anchors and control points, which is what the Android and Skia paths behind
    // Compose's Path report; that is those platforms' behaviour, not something Compose's own sources state.
    private static Rect PathBounds(IReadOnlyList<MaterialPolygonCubic> cubics)
    {
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        foreach (MaterialPolygonCubic cubic in cubics)
        {
            Include(cubic.Anchor0);
            Include(cubic.Control0);
            Include(cubic.Control1);
            Include(cubic.Anchor1);
        }

        return cubics.Count == 0 ? default : new Rect(minX, minY, maxX - minX, maxY - minY);

        void Include(Point point)
        {
            minX = MathF.Min(minX, point.X);
            minY = MathF.Min(minY, point.Y);
            maxX = MathF.Max(maxX, point.X);
            maxY = MathF.Max(maxY, point.Y);
        }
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

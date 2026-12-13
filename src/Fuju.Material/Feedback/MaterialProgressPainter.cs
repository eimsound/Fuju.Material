using Fuju.Animation;
using Fuju.Graphics;

namespace Fuju.Material;

/// <summary>The values a progress painting reads: where it is, what form it takes, and how far its cycle has run.</summary>
internal readonly struct MaterialProgressPaintState
{
    internal MaterialProgressPaintState(double shown, bool indeterminate, bool circular, bool wavy, float thickness,
        bool rightToLeft, long startTicks, long nowTicks, bool reduceMotion, float waveAmplitude,
        StrokeCap strokeCap, float gap, float stopSize, float amplitudeScale, float waveLength, float waveSpeed,
        bool trackVisible)
    {
        Shown = shown;
        Indeterminate = indeterminate;
        Circular = circular;
        Wavy = wavy;
        Thickness = thickness;
        RightToLeft = rightToLeft;
        StartTicks = startTicks;
        NowTicks = nowTicks;
        ReduceMotion = reduceMotion;
        WaveAmplitude = waveAmplitude;
        StrokeCap = strokeCap;
        Gap = gap;
        StopSize = stopSize;
        AmplitudeScale = amplitudeScale;
        WaveLength = waveLength;
        WaveSpeed = waveSpeed;
        TrackVisible = trackVisible;
    }

    internal double Shown { get; }
    internal bool Indeterminate { get; }
    internal bool Circular { get; }
    internal bool Wavy { get; }
    internal float Thickness { get; }
    internal bool RightToLeft { get; }
    internal long StartTicks { get; }
    internal long NowTicks { get; }
    internal bool ReduceMotion { get; }
    internal float WaveAmplitude { get; }
    internal StrokeCap StrokeCap { get; }
    internal float Gap { get; }
    internal float StopSize { get; }
    internal float AmplitudeScale { get; }
    internal float WaveLength { get; }
    internal float WaveSpeed { get; }
    internal bool TrackVisible { get; }
}

/// <summary>
/// Draws a progress indicator's four forms: the flat line, the wavy line, the circle and the wavy circle. The node owns
/// the value, the cycle and the semantics; this owns the geometry and the paint.
/// </summary>
internal sealed class MaterialProgressPainter
{
    // Source: ProgressIndicatorTokens TrackActiveSpace and LinearProgressIndicatorTokens StopSize.
    internal const float DefaultGap = 4;
    internal const float DefaultStopSize = 4;
    // Source: androidx.compose.material3 1.5.0, ProgressIndicator.kt, LinearAnimationDuration (1750 ms).
    private static readonly long LinearCycle = TimeSpan.FromMilliseconds(1750).Ticks;
    // Source: ProgressIndicator.kt, six-second global rotation and progress keyframes.
    private static readonly long CircularCycle = TimeSpan.FromSeconds(6).Ticks;
    // Source: androidx.compose.material3 1.5.0 tokens: LinearProgressIndicatorTokens.ActiveWaveWavelength (40 px),
    // ActiveWaveAmplitude (3 px), and CircularProgressIndicatorTokens.ActiveWaveWavelength (15 px).
    // The wavy defaults use one wavelength per second.
    private const float LinearDeterminateWaveLength = 40;
    private const float LinearIndeterminateWaveLength = 20;
    private const float CircularWaveLength = 15;
    private const float LinearWaveAmplitude = 3;
    // Source: ProgressIndicator.kt, first/second line head and tail keyframes (1750 ms cycle).
    private const int FirstDuration = 1000; // Source: ProgressIndicator.kt, FirstLineHeadDuration and FirstLineTailDuration.
    private const int FirstTailDelay = 250; // Source: ProgressIndicator.kt, FirstLineTailDelay.
    private const int SecondHeadDelay = 650; // Source: ProgressIndicator.kt, SecondLineHeadDelay.
    private const int SecondTailDelay = 900; // Source: ProgressIndicator.kt, SecondLineTailDelay.
    private const int SecondDuration = 850; // Source: ProgressIndicator.kt, SecondLineHeadDuration and SecondLineTailDuration.
    // Source: androidx.compose.material3 1.5.0 MotionTokens.EasingEmphasizedAccelerateCubicBezier.
    private static readonly Easing IndeterminateEasing = Easing.CubicBezier(0.3f, 0, 0.8f, 0.15f);
    // Source: ProgressIndicator.kt, CircularProgressEasing = MotionTokens.EasingStandardCubicBezier.
    private static readonly Easing CircularProgressEasing = Easing.CubicBezier(0.2f, 0, 0, 1);

    // A bounded 128-segment PathMeasure approximation, as the reference's own contour cache.
    private const int CircularSampleCapacity = 2048;
    private readonly PathBuilder _path = new();
    private readonly float[] _circularArcLengths = new float[CircularSampleCapacity];
    private readonly Point[] _circularSamples = new Point[CircularSampleCapacity];
    private int _circularSampleCount;
    private int _circularVertexCount;
    private MaterialPolygon? _circularStar;
    private int _circularStarVertices;
    private float _circularStarAmplitude;
    private int _circularStartIndex;
    private float _circularStartT;
    private float _circularStartDistance;
    private Point _circularStartPoint;
    private MaterialProgressPaintState _state;

    private double Shown => _state.Shown;
    private bool Indeterminate => _state.Indeterminate;
    private bool Wavy => _state.Wavy;
    private float Thickness => _state.Thickness;
    private bool RightToLeft => _state.RightToLeft;
    private long StartTicks => _state.StartTicks;
    private long NowTicks => _state.NowTicks;
    private bool ReduceMotion => _state.ReduceMotion;
    private float WaveAmplitude => _state.WaveAmplitude;
    private StrokeCap Cap => _state.StrokeCap;
    private float Gap => _state.Gap;
    private float StopSize => _state.StopSize;
    private float AmplitudeScale => _state.AmplitudeScale;
    private bool TrackVisible => _state.TrackVisible;

    /// <summary>The contour points the last wavy circle measured, for tests and diagnostics.</summary>
    internal Point[] CircularSamples => _circularSamples.AsSpan(0, _circularSampleCount).ToArray();

    internal Point LastCircularActiveStart { get; private set; }
    internal Point LastCircularActiveEnd { get; private set; }
    internal Point LastCircularTrackStart { get; private set; }
    internal Point LastCircularTrackEnd { get; private set; }
    internal float LastCircularTrackGapLength { get; private set; }
    internal float LastCircularTrackStartDistance { get; private set; }
    internal float LastCircularTrackEndDistance { get; private set; }
    internal float LastCircularProgressLength { get; private set; }
    internal float LastCircularProgressContourLength { get; private set; }
    internal float LastCircularTrackStartAngle { get; private set; }
    internal float LastCircularGapSweep { get; private set; }
    internal float LastCircularWaveShiftDegrees { get; private set; }

    /// <summary>Draws the indicator's current form into its own bounds.</summary>
    internal void Paint(PaintContext context, in MaterialProgressPaintState state, Color active, Color track, Color stop,
        Size size)
    {
        _state = state;
        float width = size.Width;
        float height = size.Height;
        if (!context.PushClip(new Rect(0, 0, width, height), default))
            return;
        if (state.Circular)
        {
            // Source: ProgressIndicatorDefaults.circularIndeterminateTrackColor is transparent; the wavy form keeps its
            // track, whose default is the track role.
            Color circleTrack = state.Indeterminate && !state.Wavy ? Color.Transparent : track;
            PaintCircle(context, active, circleTrack, width, height);
        }
        else if (state.Wavy)
            PaintWavyLine(context, active, track, stop, width, height);
        else
            PaintFlatLine(context, active, track, stop, width, height);
        context.PopClip();
    }

    private void PaintFlatLine(PaintContext context, Color active, Color track, Color stop, float width, float height)
    {
        float y = height / 2;
        // Source: ProgressIndicator.kt, LinearProgressIndicator: adjustedGapSize. The source's stroke is the height
        // of its canvas; a stroke taller than the line is long draws with butt caps and takes no room for them.
        bool caps = Cap != StrokeCap.Butt && Thickness <= width;
        float gapFraction = (caps ? Gap + Thickness : Gap) / width;
        if (!Indeterminate)
        {
            float progress = (float)Shown;
            float trackStart = progress + MathF.Min(progress, gapFraction);
            if (TrackVisible && trackStart <= 1)
            {
                DrawLinear(context, track, trackStart, 1, y, width, caps);
            }

            DrawLinear(context, active, 0, progress, y, width, caps);
            DrawStop(context, stop, width, height);
            return;
        }

        // Source: ProgressIndicator.kt, the indeterminate LinearProgressIndicator's canvas: the track runs from the
        // first line's head to the end, between the second line's head and the first line's tail, and from the
        // start to the second line's tail. The second line trails the first.
        (float firstTail, float firstHead, float secondTail, float secondHead) = IndeterminateLineKeyframes();
        if (TrackVisible && firstHead < 1 - gapFraction)
        {
            DrawLinear(context, track, firstHead > 0 ? firstHead + gapFraction : 0, 1, y, width, caps);
        }

        if (firstHead - firstTail > 0)
        {
            DrawLinear(context, active, firstHead, firstTail, y, width, caps);
        }

        if (TrackVisible && firstTail > gapFraction)
        {
            DrawLinear(context, track, secondHead > 0 ? secondHead + gapFraction : 0,
                firstTail < 1 ? firstTail - gapFraction : 1, y, width, caps);
        }

        if (secondHead - secondTail > 0)
        {
            DrawLinear(context, active, secondHead, secondTail, y, width, caps);
        }

        if (TrackVisible && secondTail > gapFraction)
        {
            DrawLinear(context, track, 0, secondTail < 1 ? secondTail - gapFraction : 1, y, width, caps);
        }
    }

    /// <summary>Draws one piece of a flat line between two fractions of the width.</summary>
    // Source: ProgressIndicator.kt, drawLinearIndicator: with caps the ends are kept half a stroke inside the
    // width, so a cap is never cut and the smallest progress is a dot; a piece of no length is not drawn.
    private void DrawLinear(PaintContext context, Color color, float startFraction, float endFraction, float y,
        float width, bool caps)
    {
        float barStart = (RightToLeft ? 1 - endFraction : startFraction) * width;
        float barEnd = (RightToLeft ? 1 - startFraction : endFraction) * width;
        if (!caps)
        {
            if (barStart != barEnd)
            {
                _path.Clear();
                _path.MoveTo(barStart, y).LineTo(barEnd, y);
                context.StrokePath(_path, default, 1, color, Thickness, StrokeJoin.Round, StrokeCap.Butt);
            }

            return;
        }

        if (MathF.Abs(endFraction - startFraction) > 0)
        {
            float capOffset = Thickness / 2;
            StrokePath(context, Math.Clamp(barStart, capOffset, width - capOffset),
                Math.Clamp(barEnd, capOffset, width - capOffset), y, color, Thickness);
        }
    }

    /// <summary>The two active pieces of an indeterminate line, at their head and tail.</summary>
    private (float FirstTail, float FirstHead, float SecondTail, float SecondHead) IndeterminateLineKeyframes()
    {
        // Ours: with reduced motion the line is one still piece over the middle half; the source keeps animating.
        if (ReduceMotion)
            return (0.25f, 0.75f, 0, 0);

        long time = StartTicks < 0 ? 0 : (NowTicks - StartTicks) % LinearCycle;
        float milliseconds = time / (float)TimeSpan.TicksPerMillisecond;
        return (
            Keyframe(milliseconds, FirstTailDelay, FirstDuration),
            Keyframe(milliseconds, 0, FirstDuration),
            Keyframe(milliseconds, SecondTailDelay, SecondDuration),
            Keyframe(milliseconds, SecondHeadDelay, SecondDuration));
    }

    private void PaintWavyLine(PaintContext context, Color active, Color track, Color stop, float width, float height)
    {
        float y = height / 2;
        float wavelength = float.IsNaN(_state.WaveLength)
            ? (Indeterminate ? LinearIndeterminateWaveLength : LinearDeterminateWaveLength)
            : _state.WaveLength;
        float phase = Indeterminate && ReduceMotion ? 0 : Phase(wavelength);
        float amplitude = LinearWaveAmplitude * (Indeterminate ? 1 : WaveAmplitude) * AmplitudeScale;
        float progress = (float)Shown;
        (float firstTail, float firstHead, float secondTail, float secondHead) =
            Indeterminate ? IndeterminateLineKeyframes() : (0, progress, 0, 0);
        int pieces = Indeterminate ? 2 : 1;

        // Source: internal/LinearWavyProgressModifiers.kt, LinearProgressDrawingCache.updateFullPaths: the room a
        // cap takes at each end. The indicator and its track share one stroke width here.
        float cap = Cap == StrokeCap.Butt || height > width ? 0 : Thickness / 2;

        // Source: LinearProgressDrawingCache.updateDrawPaths. The active pieces go from the start to the end and
        // the track is drawn between them from the end to the start; only the active indicator waves.
        float adjustedGap = Gap;
        bool activeVisible = false;
        float nextEndTrackOffset = width - cap;
        Span<float> tails = [0, 0];
        Span<float> heads = [0, 0];
        // Each stretch of the source's one track path is stroked as a line of its own.
        float cursor = nextEndTrackOffset;
        for (int i = 0; i < pieces; i++)
        {
            float tailFraction = i == 0 ? firstTail : secondTail;
            float headFraction = i == 0 ? firstHead : secondHead;
            float barTail = tailFraction * width;
            float barHead = headFraction * width;
            if (i == 0)
            {
                // The gap opens as the progress enters the track, once there is room for the caps.
                adjustedGap = barHead < cap ? 0 : MathF.Min(barHead - cap, Gap);
                activeVisible = barHead >= cap;
            }

            float adjustedHead = Math.Clamp(barHead, cap, width - cap);
            float adjustedTail = Math.Clamp(barTail, cap, width - cap);
            bool drawn = MathF.Abs(headFraction - tailFraction) > 0;
            tails[i] = drawn ? adjustedTail : 0;
            heads[i] = drawn ? adjustedHead : 0;
            float spacing = activeVisible ? adjustedGap + (cap * 2) : adjustedGap;
            if (nextEndTrackOffset > adjustedHead + spacing)
            {
                float to = MathF.Max(cap, adjustedHead + spacing);
                TrackLine(context, track, cursor, to, width, y);
                cursor = to;
            }

            if (barHead > barTail)
            {
                nextEndTrackOffset = MathF.Max(cap, adjustedTail - spacing);
                cursor = nextEndTrackOffset;
            }
        }

        if (nextEndTrackOffset > cap)
        {
            TrackLine(context, track, cursor, cap, width, y);
        }

        for (int i = 0; i < pieces; i++)
        {
            if (heads[i] > tails[i])
            {
                WavePath(tails[i], heads[i], width, y, amplitude, phase, wavelength, RightToLeft);
                context.StrokePath(_path, default, 1, active, Thickness, StrokeJoin.Round, Cap);
            }
        }

        if (!Indeterminate)
            DrawWavyStop(context, stop, width, height, progress, cap);
    }

    private void TrackLine(PaintContext context, Color track, float from, float to, float width, float y)
    {
        if (TrackVisible)
        {
            StrokePath(context, TrackX(from, width), TrackX(to, width), y, track, Thickness);
        }
    }

    /// <summary>A distance along a wavy line as an x, from the reading direction's start.</summary>
    private float TrackX(float distance, float width) => RightToLeft ? width - distance : distance;

    // Source: internal/LinearWavyProgressModifiers.kt, drawStopIndicator: the stop sits at the end of the track,
    // a quarter of the stroke in when it is smaller than the stroke, and shrinks as the progress reaches it.
    private void DrawWavyStop(PaintContext context, Color stop, float width, float height, float progress, float cap)
    {
        float stopSize = MathF.Min(Thickness, StopSize);
        float xOffset = stopSize == Thickness ? 0 : Thickness / 4;
        float x = width - stopSize - xOffset;
        float progressX = (width * progress) + cap;
        if (x <= progressX)
        {
            stopSize = MathF.Max(0, stopSize - (progressX - x));
            x = progressX;
        }

        if (stopSize <= 0)
            return;
        if (RightToLeft)
        {
            x = width - x - stopSize;
        }

        if (Cap == StrokeCap.Round)
        {
            _path.Clear();
            _path.AddCircle(new Point(x + (stopSize / 2), height / 2), stopSize / 2);
            context.FillPath(_path, default, 1, stop);
            return;
        }

        context.FillQuad(new Rect(x, (height - stopSize) / 2, stopSize, stopSize), stop, default, default, default);
    }

    /// <summary>Draws the linear stop mark: a dot for a round cap, a square for the other caps.</summary>
    private void DrawStop(PaintContext context, Color stop, float width, float height) =>
        DrawStopShape(context, stop, width, height, MathF.Min(StopSize, height));

    private void DrawStopShape(PaintContext context, Color stop, float width, float height, float stopSize)
    {
        float offset = MathF.Min((height - stopSize) / 2, 6);
        float x = RightToLeft ? offset : width - stopSize - offset;
        float y = (height - stopSize) / 2;
        if (Cap == StrokeCap.Round)
        {
            _path.Clear();
            _path.AddCircle(new Point(x + (stopSize / 2), height / 2), stopSize / 2);
            context.FillPath(_path, default, 1, stop);
            return;
        }
        context.FillQuad(new Rect(x, y, stopSize, stopSize), stop, default, default, default);
    }

    private void PaintCircle(PaintContext context, Color active, Color track, float width, float height)
    {
        float size = MathF.Min(width, height);
        float stroke = Thickness;
        float radius = (size - stroke) / 2;
        float cx = width / 2, cy = height / 2;
        // Determinate arcs start at 12 o'clock; an indeterminate one starts at 3 before the global and additional
        // rotations, as drawArc's 0 does.
        float start = Indeterminate ? 0 : -90;
        float sweep = Indeterminate ? IndeterminateSweep(out start) : (float)(Shown * 360);

        float progressFraction = Math.Clamp(sweep / 360, 0, 1);
        float wavelength = float.IsNaN(_state.WaveLength) ? CircularWaveLength : _state.WaveLength;
        float phase = Phase(wavelength);
        float amplitude = Indeterminate ? 1 : WaveAmplitude;
        float contourLength = MathF.Tau * radius;
        float progressDistance = progressFraction * contourLength;
        Point activeStart = default, activeEnd = default;
        if (Wavy)
        {
            _circularVertexCount = Math.Max(5, (int)MathF.Round(MathF.Tau * radius / wavelength));
            int count = BuildCircularStar(_circularVertexCount, AmplitudeScale * amplitude, phase, start, cx, cy, radius);
            contourLength = _circularArcLengths[count - 1];
            progressDistance = progressFraction * contourLength;
            activeStart = _circularStartPoint;
            activeEnd = PointAtDistanceFrom(count, _circularStartIndex, progressDistance);
            LastCircularProgressContourLength = contourLength;
            LastCircularProgressLength = progressDistance;
            LastCircularWaveShiftDegrees = _circularVertexCount > 0 ? phase * 360f / _circularVertexCount : 0;
        }
        else
        {
            LastCircularProgressContourLength = contourLength;
            LastCircularProgressLength = progressDistance;
            LastCircularWaveShiftDegrees = 0;
            activeStart = CircularPoint(cx, cy, radius, start, 0, 0, 5);
            activeEnd = CircularPoint(cx, cy, radius, start + sweep, 0, 0, 5);
        }

        // Compose's cache measures the progress and circular track independently. Progress is
        // trimmed by its own contour fraction; the track starts at endProgress * trackLength,
        // then omits gapSize + two round-cap radii. Keep those distances separate here too.
        float trackLength = MathF.Tau * radius;
        float trackGapSize = MathF.Min(progressDistance, Gap);
        float capInset = Cap == StrokeCap.Butt ? 0 : MathF.Min(progressDistance, stroke / 2);
        float trackSpacing = trackGapSize + (capInset * 2);
        float gapSweep = trackSpacing / trackLength * 360;
        float trackStartDistance = (progressFraction * trackLength) + trackSpacing;
        float trackEndDistance = trackLength - trackSpacing;
        // Place the track's two ends from the active path's own endpoints: the rounded star's arc length
        // does not map linearly to angle, so angle-based ends would leave the gap visibly skewed.
        float activeStartAngle = AngleOf(cx, cy, activeStart);
        float activeEndAngle = AngleOf(cx, cy, activeEnd);
        float startRadius = MathF.Max(1, Distance(cx, cy, activeStart));
        float endRadius = MathF.Max(1, Distance(cx, cy, activeEnd));
        float startGapAngle = trackSpacing / startRadius * (180 / MathF.PI);
        float endGapAngle = trackSpacing / endRadius * (180 / MathF.PI);
        float trackStartAngle = (activeEndAngle + endGapAngle) % 360;
        float trackEndAngle = (activeStartAngle - startGapAngle + 360) % 360;
        float trackSweep = (trackEndAngle - trackStartAngle + 360) % 360;
        if (!Wavy)
        {
            // Source: ProgressIndicator.kt, CircularProgressIndicator: the gap is an angle measured on the circle
            // of the indicator's full size, `(gap + stroke) / (PI * size.width) * 360`, and never more than the
            // sweep itself.
            float adjustedGap = Cap == StrokeCap.Butt || height > width ? Gap : Gap + stroke;
            float gapSizeSweep = adjustedGap / (MathF.PI * width) * 360;
            gapSweep = MathF.Min(sweep, gapSizeSweep);
            trackStartAngle = Wrap(start + sweep + gapSweep);
            trackSweep = MathF.Max(0, 360 - sweep - (gapSweep * 2));
            trackEndAngle = Wrap(trackStartAngle + trackSweep);
        }

        LastCircularTrackGapLength = trackSpacing;
        LastCircularTrackStartDistance = trackStartDistance;
        LastCircularTrackEndDistance = trackEndDistance;
        LastCircularGapSweep = gapSweep;
        LastCircularTrackStartAngle = trackStartAngle;
        LastCircularActiveStart = activeStart;
        LastCircularActiveEnd = activeEnd;
        LastCircularTrackStart = CircularPoint(cx, cy, radius, trackStartAngle, 0, 0, 5);
        LastCircularTrackEnd = CircularPoint(cx, cy, radius, trackEndAngle, 0, 0, 5);

        if (trackSweep > 0 && TrackVisible)
        {
            _path.Clear();
            _path.AddArc(new Point(cx, cy), radius, LastCircularTrackStartAngle, trackSweep);
            context.StrokePath(_path, default, 1, track, stroke, StrokeJoin.Round, Cap);
        }

        if (sweep <= 0)
            return;
        if (!Wavy)
        {
            _path.Clear();
            _path.AddArc(new Point(cx, cy), radius, start, MathF.Min(sweep, 360));
        }
        else
        {
            BuildCircularStarPath(progressDistance);
        }

        context.StrokePath(_path, default, 1, active, stroke, StrokeJoin.Round, Cap);
    }

    /// <summary>Samples the reference's rounded star, morphed from the circle by the amplitude, into the contour arrays.</summary>
    /// <returns>The number of points sampled.</returns>
    private int BuildCircularStar(int vertices, float amplitude, float phase, float startAngle, float cx, float cy,
        float radius)
    {
        amplitude = Math.Clamp(amplitude, 0, 1);
        if (amplitude <= .001f)
        {
            const int circleSegments = 128;
            float circleRotation = startAngle - (phase * 360f / vertices);
            float circleRadians = circleRotation * MathF.PI / 180;
            float circleSin = MathF.Sin(circleRadians), circleCos = MathF.Cos(circleRadians);
            for (int i = 0; i < circleSegments; i++)
            {
                float angle = MathF.Tau * i / circleSegments;
                float dx = radius * MathF.Cos(angle), dy = radius * MathF.Sin(angle);
                _circularSamples[i] = new Point(cx + (dx * circleCos) - (dy * circleSin),
                    cy + (dx * circleSin) + (dy * circleCos));
                _circularArcLengths[i] = i == 0 ? 0 : _circularArcLengths[i - 1] + (MathF.Tau * radius / circleSegments);
            }
            _circularSampleCount = circleSegments;
            return circleSegments;
        }
        if (_circularStar is null || _circularStarVertices != vertices ||
            MathF.Abs(_circularStarAmplitude - amplitude) > .002f)
        {
            int count = vertices * 2;
            var points = new (Point Point, MaterialCornerRounding Rounding)[count];
            for (int i = 0; i < count; i++)
            {
                float angle = MathF.Tau * i / count;
                float r = (i & 1) == 0 ? 1 : 1 - (.25f * amplitude);
                points[i] = (new Point(r * MathF.Cos(angle), r * MathF.Sin(angle)),
                    (i & 1) == 0
                        ? MaterialCornerRounding.Smoothed(.35f, .4f)
                        : MaterialCornerRounding.Arc(.5f));
            }
            _circularStar = new MaterialPolygon(points, new Point(0, 0)).Normalized();
            _circularStarVertices = vertices;
            _circularStarAmplitude = amplitude;
        }

        // The reference turns the wave path by the offset; one vertex is one wavelength.
        float rotation = startAngle - (phase * 360f / vertices);
        float radians = rotation * MathF.PI / 180;
        float sin = MathF.Sin(radians), cos = MathF.Cos(radians);
        int index = 0;
        float total = 0;
        Point previous = default;
        foreach (MaterialPolygonCubic cubic in _circularStar!.Cubics)
        {
            for (int step = 0; step < 16; step++)
            {
                float t = step / 16f;
                Point p = CubicAt(cubic, t);
                float dx = (p.X - .5f) * radius * 2, dy = (p.Y - .5f) * radius * 2;
                var point = new Point(cx + (dx * cos) - (dy * sin), cy + (dx * sin) + (dy * cos));
                if (index > 0)
                {
                    float px = point.X - previous.X, py = point.Y - previous.Y;
                    total += MathF.Sqrt((px * px) + (py * py));
                    _circularArcLengths[index] = total;
                }
                else
                {
                    _circularArcLengths[0] = 0;
                }
                _circularSamples[index++] = point;
                previous = point;
                if (index >= CircularSampleCapacity)
                {
                    break;
                }
            }
            if (index >= CircularSampleCapacity)
            {
                break;
            }
        }
        // Close the contour with the polygon's first point.
        if (index > 0)
        {
            Point first = _circularSamples[0];
            float px = first.X - previous.X, py = first.Y - previous.Y;
            total += MathF.Sqrt((px * px) + (py * py));
            if (index < CircularSampleCapacity)
            {
                _circularSamples[index] = first;
                _circularArcLengths[index] = total;
                index++;
            }
        }
        _circularSampleCount = index;
        (_circularStartIndex, _circularStartT, _circularStartPoint) = InterpolateAtAngle(index, cx, cy, startAngle);
        _circularStartDistance = StartDistance(index);
        return index;
    }

    private Point PointAtDistanceFrom(int count, int startIndex, float distance)
    {
        if (count == 0)
            return default;
        float total = _circularArcLengths[count - 1];
        float wanted = MathF.Max(0, distance) % MathF.Max(.0001f, total);
        float startDistance = _circularStartDistance;
        int index = startIndex;
        for (int step = 0; step < count && wanted > .0001f; step++)
        {
            int next = (index + 1) % count;
            float segment = next == 0 ? total - _circularArcLengths[index] : _circularArcLengths[next] - _circularArcLengths[index];
            if (wanted <= segment)
            {
                float t = segment <= 0 ? 0 : wanted / segment;
                Point a = _circularSamples[index], b = _circularSamples[next];
                return new Point(a.X + ((b.X - a.X) * t), a.Y + ((b.Y - a.Y) * t));
            }
            wanted -= segment;
            index = next;
        }
        return _circularSamples[index];
    }

    private (int Index, float T, Point Point) InterpolateAtAngle(int count, float cx, float cy, float angle)
    {
        int best = 0;
        float bestDelta = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            float delta = MathF.Abs(Wrap(AngleOf(cx, cy, _circularSamples[i]) - angle));
            if (delta < bestDelta)
            {
                bestDelta = delta;
                best = i;
            }
        }
        int next = (best + 1) % count;
        float from = AngleOf(cx, cy, _circularSamples[best]);
        float to = AngleOf(cx, cy, _circularSamples[next]);
        float span = Wrap(to - from);
        float wanted = Wrap(angle - from);
        float t = span < 180 && span > .0001f ? Math.Clamp(wanted / span, 0, 1) : 0;
        Point a = _circularSamples[best], b = _circularSamples[next];
        return (best, t, new Point(a.X + ((b.X - a.X) * t), a.Y + ((b.Y - a.Y) * t)));
    }

    private float StartDistance(int count)
    {
        int next = (_circularStartIndex + 1) % count;
        float total = _circularArcLengths[count - 1];
        float segment = next == 0 ? total - _circularArcLengths[_circularStartIndex]
            : _circularArcLengths[next] - _circularArcLengths[_circularStartIndex];
        return _circularArcLengths[_circularStartIndex] + (segment * _circularStartT);
    }

    private static float Wrap(float degrees)
    {
        float wrapped = degrees % 360;
        return wrapped < 0 ? wrapped + 360 : wrapped;
    }

    private void BuildCircularStarPath(float distance)
    {
        int count = _circularSampleCount;
        _path.Clear();
        if (count == 0)
            return;
        float total = _circularArcLengths[count - 1];
        if (!(total > 0))
        {
            return;
        }
        float wanted = MathF.Min(distance, total);
        _path.MoveTo(_circularStartPoint.X, _circularStartPoint.Y);
        int index = _circularStartIndex;
        int firstNext = (index + 1) % count;
        float firstSegment = firstNext == 0 ? total - _circularArcLengths[index]
            : _circularArcLengths[firstNext] - _circularArcLengths[index];
        float walked = firstSegment * (1 - _circularStartT);
        for (int step = 0; step < count && walked < wanted; step++)
        {
            int next = (index + 1) % count;
            float segment = next == 0 ? total - _circularArcLengths[index] : _circularArcLengths[next] - _circularArcLengths[index];
            if (walked + segment >= wanted)
            {
                Point end = PointAtDistanceFrom(count, _circularStartIndex, wanted);
                _path.LineTo(end.X, end.Y);
                break;
            }
            walked += segment;
            Point p = _circularSamples[next];
            _path.LineTo(p.X, p.Y);
            index = next;
        }
    }

    private static Point CubicAt(MaterialPolygonCubic cubic, float t)
    {
        float u = 1 - t;
        float a = u * u * u, b = 3 * u * u * t, c = 3 * u * t * t, d = t * t * t;
        return new Point(
            (a * cubic.Anchor0.X) + (b * cubic.Control0.X) + (c * cubic.Control1.X) + (d * cubic.Anchor1.X),
            (a * cubic.Anchor0.Y) + (b * cubic.Control0.Y) + (c * cubic.Control1.Y) + (d * cubic.Anchor1.Y));
    }

    /// <summary>How far round an indeterminate circle's active arc reaches, and where it starts.</summary>
    private float IndeterminateSweep(out float start)
    {
        start = 0;
        long time = StartTicks < 0 ? 0 : (NowTicks - StartTicks) % CircularCycle;
        float phase = time / (float)CircularCycle;
        // The reference's indeterminate arc starts at 3 o'clock (its drawArc startAngle is 0); only the
        // determinate indicator starts at 12 o'clock.
        start = ReduceMotion ? 0 : (phase * 1080) + CircularAdditionalRotation(time);
        // Source: ProgressIndicator.kt, circularIndeterminateProgressAnimationSpec:
        // `CircularIndeterminateMaxProgress at 3000 using CircularProgressEasing`. A keyframe's easing is "for the
        // interval started with the just provided timestamp" (animation-core AnimationSpec.kt, KeyframesSpecBaseConfig
        // .using; VectorizedKeyframesSpec.getEasedTimeFromIndex reads `keyframes[timeMin]?.easing ?: defaultEasing`,
        // and the default is LinearEasing). So the sweep grows linearly and shrinks on the standard curve.
        // Ours: with reduced motion the arc is a still 0.35 of the circle; the source keeps animating.
        float progress = ReduceMotion
            ? 0.35f
            : time < CircularCycle / 2
                ? 0.1f + (0.77f * (time / (float)(CircularCycle / 2)))
                : 0.87f - (0.77f * CircularProgressEasing.Evaluate(
                    (time - (CircularCycle / 2)) / (float)(CircularCycle / 2)));
        return progress * 360;
    }

    private void StrokePath(PaintContext context, float x1, float x2, float y, Color color, float thickness)
    {
        _path.Clear();
        _path.MoveTo(x1, y).LineTo(x2, y);
        context.StrokePath(_path, default, 1, color, thickness, StrokeJoin.Round, Cap);
    }

    private static float Keyframe(float milliseconds, float delay, float duration)
    {
        if (milliseconds <= delay)
            return 0;
        if (milliseconds >= delay + duration)
            return 1;
        return IndeterminateEasing.Evaluate((milliseconds - delay) / duration);
    }

    private static float CircularAdditionalRotation(long time)
    {
        const long rotationDuration = 300 * TimeSpan.TicksPerMillisecond; // Source: ProgressIndicator.kt, CircularAnimationAdditionalRotationDuration.
        const long rotationDelay = 1500 * TimeSpan.TicksPerMillisecond; // Source: ProgressIndicator.kt, CircularAnimationAdditionalRotationDelay.
        long within = time % rotationDelay;
        int turn = (int)(time / rotationDelay);
        // Source: ProgressIndicator.kt, circularIndeterminateRotationAnimationSpec: `90f at 300 using
        // EasingEmphasizedDecelerateCubicBezier` puts that curve on the interval that starts at 300 ms, which holds
        // at 90, and names no curve for the others. Every quarter turn therefore runs on the keyframes' default,
        // LinearEasing (animation-core VectorizedKeyframesSpec.getEasedTimeFromIndex), and the emphasized curve
        // has no effect on what is drawn.
        float part = within < rotationDuration ? within / (float)rotationDuration : 1;
        return (turn * 90) + (part * 90);
    }

    private void WavePath(float start, float end, float width, float centerY, float amplitude, float phase,
        float wavelength, bool rightToLeft)
    {
        _path.Clear();
        // AndroidX lays out alternating quadratic half-waves and extracts exact progress segments
        // with PathMeasure. Build only the requested interval; cubic Hermite controls represent
        // each clipped quadratic segment exactly using the public PathBuilder API.
        float half = wavelength / 2;
        float shift = phase * wavelength;
        if (end <= start)
            return;
        float first = start + shift;
        float k = MathF.Floor(first / half);
        float anchor = (k * half) - shift;
        float cursor = start;
        float firstT = (cursor - anchor) / half;
        float firstSign = ((int)k & 1) == 0 ? 1 : -1;
        float firstY = Quadratic(centerY, centerY + (firstSign * amplitude * 2), centerY, firstT);
        _path.MoveTo(
            rightToLeft ? width - cursor : cursor,
            rightToLeft ? (2 * centerY) - firstY : firstY);
        while (cursor < end)
        {
            float segmentStart = anchor;
            float segmentEnd = segmentStart + half;
            float from = MathF.Max(cursor, segmentStart);
            float to = MathF.Min(end, segmentEnd);
            float t0 = (from - segmentStart) / half;
            float t1 = (to - segmentStart) / half;
            float sign = ((int)k & 1) == 0 ? 1 : -1;
            float controlY = centerY + (sign * amplitude * 2);
            float y0 = Quadratic(centerY, controlY, centerY, t0);
            float y1 = Quadratic(centerY, controlY, centerY, t1);
            float slope0 = QuadraticSlope(centerY, controlY, centerY, t0, half);
            float slope1 = QuadraticSlope(centerY, controlY, centerY, t1, half);
            float dx = to - from;
            float c1x = from + (dx / 3);
            float c2x = to - (dx / 3);
            float c1y = y0 + (slope0 * dx / 3);
            float c2y = y1 - (slope1 * dx / 3);
            _path.CubicTo(
                rightToLeft ? width - c1x : c1x,
                rightToLeft ? (2 * centerY) - c1y : c1y,
                rightToLeft ? width - c2x : c2x,
                rightToLeft ? (2 * centerY) - c2y : c2y,
                rightToLeft ? width - to : to,
                rightToLeft ? (2 * centerY) - y1 : y1);
            cursor = to;
            anchor = segmentEnd;
            k++;
        }
    }

    private static float Quadratic(float from, float control, float to, float t)
    {
        float inverse = 1 - t;
        return (inverse * inverse * from) + (2 * inverse * t * control) + (t * t * to);
    }

    private static float QuadraticSlope(float from, float control, float to, float t, float length) =>
        2 * (((1 - t) * (control - from)) + (t * (to - control))) / length;

    private static float Distance(float cx, float cy, Point point)
    {
        float dx = point.X - cx, dy = point.Y - cy;
        return MathF.Sqrt((dx * dx) + (dy * dy));
    }

    private static float AngleOf(float cx, float cy, Point point) =>
        (MathF.Atan2(point.Y - cy, point.X - cx) * 180 / MathF.PI + 360) % 360;

    /// <summary>The wave's phase at the current time: one wavelength per second by default, or the caller's speed.</summary>
    private float Phase(float wavelength)
    {
        if (ReduceMotion || StartTicks < 0 || !(wavelength > 0))
        {
            return 0;
        }
        double seconds = (NowTicks - StartTicks) / (double)TimeSpan.TicksPerSecond;
        float speed = float.IsNaN(_state.WaveSpeed) ? wavelength : _state.WaveSpeed;
        double cycles = seconds * speed / wavelength;
        return (float)(cycles - Math.Floor(cycles));
    }

    private static Point CircularPoint(float cx, float cy, float radius, float angle, float amplitude, float phase, int vertices)
    {
        float theta = angle * (MathF.PI / 180);
        // One phase cycle moves the profile by one vertex, which is one wavelength: the reference moves the wave
        // one wavelength per second at its default speed.
        float cycle = (theta / MathF.Tau * vertices) - phase;
        float f = cycle - MathF.Floor(cycle);
        float u = f < .5f ? f * 2 : (f - .5f) * 2;
        float smooth = u * u * (3 - (2 * u));
        // Rounded star radii alternate 1 and .75; smoothstep softens the outer/inner joins.
        float radial = f < .5f ? 1 - (.25f * smooth) : .75f + (.25f * smooth);
        float r = radius * (1 - (amplitude * (1 - radial)));
        return new Point(cx + (r * MathF.Cos(theta)), cy + (r * MathF.Sin(theta)));
    }
}

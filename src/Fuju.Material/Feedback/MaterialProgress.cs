using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3 Expressive linear and circular progress indicators.</summary>
/// <remarks>Flat and wavy forms support determinate and indeterminate progress. A determinate value is a fraction from zero to one.</remarks>
public static class MaterialProgress
{
    /// <summary>A flat linear indicator, 240 by 4 logical pixels, or indeterminate when <paramref name="progress"/> is null.</summary>
    public static MaterialProgressNode Linear(Func<double>? progress = null) => new(progress, circular: false, wavy: false);

    /// <summary>A flat circular indicator, 40 by 40 logical pixels, or indeterminate when <paramref name="progress"/> is null.</summary>
    public static MaterialProgressNode Circular(Func<double>? progress = null) => new(progress, circular: true, wavy: false);

    /// <summary>A wavy linear indicator, 240 by 10 logical pixels, or indeterminate when <paramref name="progress"/> is null.</summary>
    public static MaterialProgressNode LinearWavy(Func<double>? progress = null) => new(progress, circular: false, wavy: true);

    /// <summary>A wavy circular indicator, 48 by 48 logical pixels, or indeterminate when <paramref name="progress"/> is null.</summary>
    public static MaterialProgressNode CircularWavy(Func<double>? progress = null) => new(progress, circular: true, wavy: true);
}

/// <summary>A passive Material progress indicator node.</summary>
/// <remarks>
/// It does not take keyboard focus or accept input. Determinate values are reported as a read-only progress range;
/// indeterminate values have no numeric range. Motion stops when the node is unmounted, hidden, or reduced motion is on.
/// </remarks>
public sealed class MaterialProgressNode : Node, IAnimator
{
    // Source: androidx.compose.material3 1.5.0, ProgressIndicator.kt (linear 240 px) and
    // WavyProgressIndicator.kt with LinearProgressIndicatorTokens.kt and CircularProgressIndicatorTokens.kt.
    private const float LinearWidth = 240;
    internal const float DefaultThickness = 4;
    // Source: ProgressIndicatorTokens TrackActiveSpace, LinearProgressIndicatorTokens StopSize.
    private const float TrackGap = 4;

    private const float WavyHeight = 10;
    private const float CircularSize = 40;
    private const float WavyCircularSize = 48;
    // Source: androidx.compose.material3 1.5.0, ProgressIndicator.kt, LinearAnimationDuration (1750 ms).
    private static readonly long LinearCycle = TimeSpan.FromMilliseconds(1750).Ticks;
    // Source: ProgressIndicator.kt, six-second global rotation and progress keyframes.
    private static readonly long CircularCycle = TimeSpan.FromSeconds(6).Ticks;
    // Source: androidx.compose.material3 1.5.0 tokens: LinearProgressIndicatorTokens.ActiveWaveWavelength (40 px),
    // ActiveWaveAmplitude (3 px), and CircularProgressIndicatorTokens.ActiveWaveWavelength (15 px),
    // ActiveWaveAmplitude (1.6 px). The wavy defaults use one wavelength per second.
    private const float LinearDeterminateWaveLength = 40;
    private const float LinearIndeterminateWaveLength = 20;
    private const float CircularWaveLength = 15;
    private const float LinearWaveAmplitude = 3;
    private const float CircularWaveAmplitude = 1.6f;
    // Source: ProgressIndicator.kt, first/second line head and tail keyframes (1750 ms cycle).
    private const int FirstDuration = 1000; // Source: ProgressIndicator.kt, FirstLineHeadDuration and FirstLineTailDuration.
    private const int FirstTailDelay = 250; // Source: ProgressIndicator.kt, FirstLineTailDelay.
    private const int SecondHeadDelay = 650; // Source: ProgressIndicator.kt, SecondLineHeadDelay.
    private const int SecondTailDelay = 900; // Source: ProgressIndicator.kt, SecondLineTailDelay.
    private const int SecondDuration = 850; // Source: ProgressIndicator.kt, SecondLineHeadDuration and SecondLineTailDuration.
    // Source: androidx.compose.material3 1.5.0 MotionTokens.EasingEmphasizedAccelerateCubicBezier.
    private static readonly Easing IndeterminateEasing = Easing.CubicBezier(0.3f, 0, 0.8f, 0.15f);
    // Source: MotionTokens.EasingEmphasizedDecelerateCubicBezier and EasingStandardCubicBezier.
    private static readonly Easing CircularRotationEasing = Easing.CubicBezier(0.05f, 0.7f, 0.1f, 1);
    private static readonly Easing CircularProgressEasing = Easing.CubicBezier(0.2f, 0, 0, 1); // Source: MotionTokens.EasingStandardCubicBezier.
    // Source: WavyProgressIndicator.kt, DurationLong2 (500 ms), increasing uses EasingStandardCubicBezier.
    private static readonly Motion AmplitudeIncrease = Motion.Milliseconds(500, Easing.CubicBezier(0.2f, 0, 0, 1));
    // Source: WavyProgressIndicator.kt, DurationLong2 (500 ms), decreasing uses EasingEmphasizedAccelerateCubicBezier.
    private static readonly Motion AmplitudeDecrease = Motion.Milliseconds(500, Easing.CubicBezier(0.3f, 0, 0.8f, 0.15f));
    private static readonly long WaveCycle = TimeSpan.TicksPerSecond;

    private readonly Func<double>? _progress;
    private readonly bool _circular;
    private readonly bool _wavy;
    private readonly PathBuilder _path = new();
    private readonly float[] _circularArcLengths = new float[129]; // bounded 128-segment PathMeasure approximation
    private readonly Point[] _circularSamples = new Point[129];
    private int _circularVertexCount;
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
    private readonly Animated<float>? _waveAmplitude;
    private AnimationClock? _clock;
    private long _start = -1;
    private long _now;
    private double _shown;

    internal MaterialProgressNode(Func<double>? progress, bool circular, bool wavy)
    {
        _progress = progress;
        _circular = circular;
        _wavy = wavy;
        if (progress is not null && wavy)
        {
            _waveAmplitude = Animated.Create(WaveAmplitudeTarget(0));
            Binding<float>.Start(this, () => _waveAmplitude.Value, static (node, _) => ((MaterialProgressNode)node).InvalidatePaint());
        }
        if (progress is not null)
        {
            Binding<double>.Start(this, progress, static (node, value) => ((MaterialProgressNode)node).OnProgress(value));
            _shown = Fraction(Reactive.Untracked(progress));
            _waveAmplitude?.SnapTo(WaveAmplitudeTarget(_shown));
        }
    }

    /// <summary>Whether this indicator has no determinate value.</summary>
    public bool IsIndeterminate => _progress is null;

    /// <summary>The current determinate fraction, or NaN for an indeterminate indicator.</summary>
    public double Progress => _progress is null ? double.NaN : _shown;

    private static double Fraction(double value) => double.IsFinite(value) ? Math.Clamp(value, 0, 1) : 0;

    private void OnProgress(double value)
    {
        _shown = Fraction(value);
        if (_waveAmplitude is { } amplitude)
        {
            float target = WaveAmplitudeTarget(_shown);
            if (WindowHost?.Clock.ReducesMotion == true)
                amplitude.SnapTo(target);
            else if (amplitude.Target != target)
                _ = amplitude.AnimateTo(target, target > amplitude.Value ? AmplitudeIncrease : AmplitudeDecrease);
        }
        if (ShouldAnimate && WindowHost is { } host)
            Start(host);
        else if (!ShouldAnimate)
            _clock?.Remove(this);
        InvalidatePaint();
        InvalidateSemantics();
    }

    private bool ShouldAnimate => IsIndeterminate || (_wavy && _shown > 0.1 && _shown < 0.95);

    private static float WaveAmplitudeTarget(double progress) => progress > 0.1 && progress < 0.95 ? 1 : 0;

    private float _thickness = DefaultThickness;

    /// <summary>
    /// The track's thickness, in logical pixels. A flat indicator's stroke, its stop mark, the space before it and a
    /// circular indicator's stroke all follow it; the wavy forms keep their own height and wave, which is what draws
    /// them. Ours: the pinned source's indicators take no thickness, their values come from tokens.
    /// </summary>
    public float Thickness => _thickness;

    /// <summary>Sets the track's thickness.</summary>
    /// <param name="pixels">A positive, finite length in logical pixels.</param>
    /// <exception cref="ArgumentOutOfRangeException">The thickness is not a finite, positive length.</exception>
    public MaterialProgressNode SetThickness(float pixels)
    {
        if (!float.IsFinite(pixels) || pixels <= 0)
            throw new ArgumentOutOfRangeException(nameof(pixels), pixels, "The thickness must be a finite, positive length.");
        if (_thickness.Equals(pixels))
            return this;
        _thickness = pixels;
        InvalidateLayout();
        InvalidatePaint();
        return this;
    }

    /// <inheritdoc/>
    protected override Size MeasureContent(LayoutPass pass, in Constraints constraints, in Edges padding)
    {
        float width = _circular ? (_wavy ? WavyCircularSize : CircularSize) : LinearWidth;
        float height = _circular ? width : (_wavy ? WavyHeight : _thickness);
        return constraints.Constrain(new Size(width, height));
    }

    /// <inheritdoc/>
    protected override SemanticRole SemanticRoleHint => SemanticRole.ProgressIndicator;

    /// <inheritdoc/>
    protected override void DescribeSemantics(SemanticsBuilder semantics)
    {
        if (!IsIndeterminate)
            semantics.Range(_shown, 0, 1).ReadOnly();
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        if (ShouldAnimate && WindowHost is { } host)
            Start(host);
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _clock?.Remove(this);
        _clock = null;
        _start = -1;
        _waveAmplitude?.Stop();
    }

    private void Start(WindowHost host)
    {
        if (!ShouldAnimate || host.Clock.ReducesMotion || !IsEffectivelyVisible)
            return;
        _clock = host.Clock;
        host.Clock.Add(this);
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        if (reduceMotion || !IsEffectivelyVisible)
            return false;
        _now = now.Ticks;
        if (_start < 0)
            _start = _now;
        InvalidatePaint();
        return ShouldAnimate;
    }

    /// <inheritdoc/>
    protected override void PaintContent(PaintContext context)
    {
        if (ShouldAnimate && WindowHost is { IsShowing: true } host && !host.Clock.ReducesMotion && !host.Clock.IsAnimating(this))
            Start(host);

        Theme theme = context.Theme;
        Color active = theme.Get(MaterialColors.Primary);
        Color track = theme.Get(MaterialColors.SecondaryContainer);
        float width = Bounds.Size.Width;
        float height = Bounds.Size.Height;
        if (!context.PushClip(new Rect(0, 0, width, height), default))
            return;
        if (_circular)
            PaintCircle(context, active, track, width, height);
        else if (_wavy)
            PaintWavyLine(context, active, track, width, height);
        else
            PaintFlatLine(context, active, track, width, height);
        context.PopClip();
    }

    private void PaintFlatLine(PaintContext context, Color active, Color track, float width, float height)
    {
        float y = height / 2;
        if (!IsIndeterminate)
        {
            float end = (float)(_shown * width);
            float gap = MathF.Min(end, TrackGap + _thickness) / width;
            DrawSegment(context, track, MathF.Min(1, (float)_shown + gap), 1, y, width);
            if (end > 0)
            {
                float start = IsRightToLeft ? width - end : 0;
                StrokePath(context, start, start + end, y, active, _thickness);
            }
            float stopX = IsRightToLeft ? _thickness / 2 : width - _thickness / 2;
            StrokePath(context, stopX, stopX, y, active, _thickness);
            return;
        }

        float firstHead = 0, firstTail = 0, secondHead = 0, secondTail = 0;

        if (WindowHost?.Clock.ReducesMotion == true)
        {
            firstTail = 0.25f;
            firstHead = 0.75f;
        }
        else
        {
            long time = _start < 0 ? 0 : (_now - _start) % LinearCycle;
            float milliseconds = time / (float)TimeSpan.TicksPerMillisecond;
            firstHead = Keyframe(milliseconds, 0, FirstDuration);
            firstTail = Keyframe(milliseconds, FirstTailDelay, FirstDuration);
            secondHead = Keyframe(milliseconds, SecondHeadDelay, SecondDuration);
            secondTail = Keyframe(milliseconds, SecondTailDelay, SecondDuration);
        }
        // Compose draws the active pieces and leaves an adjusted gap in the complementary track.
        DrawSegment(context, active, firstTail, firstHead, y, width);
        DrawSegment(context, active, secondTail, secondHead, y, width);
        float gapFraction = (TrackGap + _thickness) / width;
        DrawSegment(context, track, 0, MathF.Max(0, firstTail - gapFraction), y, width);
        DrawSegment(context, track, MathF.Min(1, firstHead + gapFraction), MathF.Max(0, secondTail - gapFraction), y, width);
        DrawSegment(context, track, MathF.Min(1, secondHead + gapFraction), 1, y, width);
    }

    private void PaintWavyLine(PaintContext context, Color active, Color track, float width, float height)
    {
        float y = height / 2;
        float phase = WindowHost?.Clock.ReducesMotion == true || _start < 0 ? 0 : ((_now - _start) % WaveCycle) / (float)WaveCycle;
        float amplitude = LinearWaveAmplitude * (IsIndeterminate ? 1 : _waveAmplitude?.Value ?? WaveAmplitudeTarget(_shown));
        float wavelength = IsIndeterminate ? LinearIndeterminateWaveLength : LinearDeterminateWaveLength;
        float progress = (float)_shown;
        float firstTail = 0, firstHead = 0, secondTail = 0, secondHead = 0;
        if (IsIndeterminate)
        {
            if (WindowHost?.Clock.ReducesMotion == true)
            {
                firstTail = 0.25f;
                firstHead = 0.75f;
            }
            else
            {
                long time = _start < 0 ? 0 : (_now - _start) % LinearCycle;
                float ms = time / (float)TimeSpan.TicksPerMillisecond;
                firstTail = Keyframe(ms, FirstTailDelay, FirstDuration);
                firstHead = Keyframe(ms, 0, FirstDuration);
                secondTail = Keyframe(ms, SecondTailDelay, SecondDuration);
                secondHead = Keyframe(ms, SecondHeadDelay, SecondDuration);
            }
            float gap = (TrackGap + _thickness) / width;
            DrawWavyTrack(context, track, 0, MathF.Max(0, firstTail - gap), width, y, amplitude, phase, wavelength);
            DrawWavyTrack(context, track, MathF.Min(1, firstHead + gap), MathF.Max(0, secondTail - gap), width, y, amplitude, phase, wavelength);
            DrawWavyTrack(context, track, MathF.Min(1, secondHead + gap), 1, width, y, amplitude, phase, wavelength);
        }
        else
            DrawWavyTrack(context, track, progress + (TrackGap + _thickness) / width, 1, width, y, amplitude, phase, wavelength);

        if (!IsIndeterminate)
            DrawWavySegment(context, active, 0, progress, width, y, amplitude, phase, wavelength);
        else if (WindowHost?.Clock.ReducesMotion == true)
            DrawWavySegment(context, active, 0.25f, 0.75f, width, y, amplitude, 0, wavelength);
        else
        {
            DrawWavySegment(context, active, firstTail, firstHead, width, y, amplitude, phase, wavelength);
            DrawWavySegment(context, active, secondTail, secondHead, width, y, amplitude, phase, wavelength);
        }
        if (!IsIndeterminate)
            DrawWavyStop(context, active, width, height, progress);
    }

    private void DrawWavySegment(PaintContext context, Color active, float tail, float head, float width, float y, float amplitude, float phase, float wavelength)
    {
        if (head <= tail)
            return;
        float start = width * tail;
        float end = width * head;
        WavePath(start, end, width, y, amplitude, phase, wavelength, IsRightToLeft);
        context.StrokePath(_path, default, 1, active, _thickness, StrokeJoin.Round, StrokeCap.Round);
    }

    private void DrawWavyTrack(PaintContext context, Color track, float start, float end, float width, float y, float amplitude, float phase, float wavelength)
    {
        if (end <= start)
            return;
        WavePath(width * start, width * end, width, y, amplitude, phase, wavelength, IsRightToLeft);
        context.StrokePath(_path, default, 1, track, _thickness, StrokeJoin.Round, StrokeCap.Round);
    }

    private void DrawWavyStop(PaintContext context, Color active, float width, float height, float progress)
    {
        float stopSize = MathF.Min(MathF.Min(_thickness, height), width * (1 - progress));
        float stopX = IsRightToLeft ? 0 : width - stopSize;
        if (stopSize <= 0)
            return;
        _path.Clear();
        _path.AddCircle(new Point(stopX + stopSize / 2, height / 2), stopSize / 2);
        context.FillPath(_path, default, 1, active);
    }

    private void PaintCircle(PaintContext context, Color active, Color track, float width, float height)
    {
        float size = MathF.Min(width, height);
        float stroke = _thickness;
        float radius = (size - stroke) / 2;
        float cx = width / 2, cy = height / 2;
        float start = IsIndeterminate ? 0 : -90;
        float sweep;
        if (IsIndeterminate)
        {
            long time = _start < 0 ? 0 : (_now - _start) % CircularCycle;
            float phase = time / (float)CircularCycle;
            bool reducedMotion = WindowHost?.Clock.ReducesMotion == true;
            start += reducedMotion ? 0 : phase * 1080 + CircularAdditionalRotation(time);
            float progress = reducedMotion ? 0.35f : time < CircularCycle / 2
                ? 0.1f + 0.77f * CircularProgressEasing.Evaluate(time / (float)(CircularCycle / 2))
                : 0.87f - 0.77f * ((time - (CircularCycle / 2)) / (float)(CircularCycle / 2));
            sweep = progress * 360;
        }
        else
            sweep = (float)(_shown * 360);

        float progressFraction = sweep / 360;
        if (_wavy)
        {
            float amplitude = IsIndeterminate ? 1 : _waveAmplitude?.Value ?? WaveAmplitudeTarget(_shown);
            float phase = WindowHost?.Clock.ReducesMotion == true || _start < 0
                ? 0 : ((_now - _start) % WaveCycle) / (float)WaveCycle;
            sweep = CircularSweepForLength(cx, cy, radius, start, amplitude, phase, sweep / 360) * 360;
        }

        // Compose's cache measures the progress and circular track independently. Progress is
        // trimmed by its own contour fraction; the track starts at endProgress * trackLength,
        // then omits gapSize + two round-cap radii. Keep those distances separate here too.
        float trackLength = MathF.Tau * radius;
        float progressPathLength = _wavy ? _circularArcLengths[128] : trackLength;
        float progressDistance = Math.Clamp(progressFraction, 0, 1) * progressPathLength;
        float trackGapSize = MathF.Min(progressDistance, TrackGap);
        float capInset = MathF.Min(progressDistance, stroke / 2);
        float trackSpacing = trackGapSize + capInset * 2;
        float gapSweep = trackSpacing / trackLength * 360;
        float trackStartDistance = Math.Clamp(progressFraction, 0, 1) * trackLength + trackSpacing;
        float trackEndDistance = trackLength - trackSpacing;
        float trackStartAngle = start + progressFraction * 360 + gapSweep;
        float trackEndAngle = start + 360 - gapSweep;
        float trackSweep = MathF.Max(0, trackEndAngle - trackStartAngle);
        LastCircularTrackGapLength = trackSpacing;
        LastCircularTrackStartDistance = trackStartDistance;
        LastCircularTrackEndDistance = trackEndDistance;
        LastCircularProgressLength = progressDistance;
        LastCircularProgressContourLength = progressPathLength;
        LastCircularGapSweep = gapSweep;
        LastCircularTrackStartAngle = trackStartAngle;
        float morphAmplitude = _wavy ? radius * .25f * (IsIndeterminate ? 1 : _waveAmplitude?.Value ?? 0) : 0;
        float wavePhase = _start < 0 ? 0 : ((_now - _start) % WaveCycle) / (float)WaveCycle;
        LastCircularActiveStart = CircularPoint(cx, cy, radius, start, morphAmplitude, wavePhase, _circularVertexCount);
        LastCircularActiveEnd = CircularPoint(cx, cy, radius, start + sweep, morphAmplitude, wavePhase, _circularVertexCount);
        LastCircularTrackStart = CircularPoint(cx, cy, radius, trackStartAngle, 0, 0, _circularVertexCount);
        LastCircularTrackEnd = CircularPoint(cx, cy, radius, trackEndAngle, 0, 0, _circularVertexCount);
        if (trackSweep > 0)
        {
            _path.Clear();
            _path.AddArc(new Point(cx, cy), radius, LastCircularTrackStartAngle, trackSweep);
            context.StrokePath(_path, default, 1, track, stroke, StrokeJoin.Round, StrokeCap.Round);
        }
        if (sweep <= 0)
            return;
        if (!_wavy)
        {
            _path.Clear();
            _path.AddArc(new Point(cx, cy), radius, start, MathF.Min(sweep, 360));
        }
        else
        {
            float amplitude = IsIndeterminate ? 1 : _waveAmplitude?.Value ?? WaveAmplitudeTarget(_shown);
            CircularWavePath(cx, cy, radius, start, MathF.Min(sweep, 360), amplitude,
                WindowHost?.Clock.ReducesMotion == true || _start < 0 ? 0 : ((_now - _start) % WaveCycle) / (float)WaveCycle);
        }
        context.StrokePath(_path, default, 1, active, stroke, StrokeJoin.Round, StrokeCap.Round);
    }

    private void StrokePath(PaintContext context, float x1, float x2, float y, Color color, float thickness)
    {
        _path.Clear();
        _path.MoveTo(x1, y).LineTo(x2, y);
        context.StrokePath(_path, default, 1, color, thickness, StrokeJoin.Round, StrokeCap.Round);
    }

    private float Keyframe(float milliseconds, float delay, float duration)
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
        float part = within < rotationDuration ? CircularRotationEasing.Evaluate(within / (float)rotationDuration) : 1;
        return turn * 90 + part * 90;
    }

    private void DrawSegment(PaintContext context, Color color, float tail, float head, float y, float width)
    {
        if (head <= tail)
            return;
        float left = IsRightToLeft ? 1 - head : tail;
        float right = IsRightToLeft ? 1 - tail : head;
        StrokePath(context, left * width, right * width, y, color, _thickness);
    }

    private void WavePath(float start, float end, float width, float centerY, float amplitude, float phase, float wavelength, bool rightToLeft)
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
        float anchor = k * half - shift;
        float cursor = start;
        float firstT = (cursor - anchor) / half;
        float firstSign = ((int)k & 1) == 0 ? 1 : -1;
        float firstY = Quadratic(centerY, centerY + firstSign * amplitude * 2, centerY, firstT);
        _path.MoveTo(rightToLeft ? width - cursor : cursor, rightToLeft ? 2 * centerY - firstY : firstY);
        while (cursor < end)
        {
            float segmentStart = anchor;
            float segmentEnd = segmentStart + half;
            float from = MathF.Max(cursor, segmentStart);
            float to = MathF.Min(end, segmentEnd);
            float t0 = (from - segmentStart) / half;
            float t1 = (to - segmentStart) / half;
            float sign = ((int)k & 1) == 0 ? 1 : -1;
            float controlY = centerY + sign * amplitude * 2;
            float y0 = Quadratic(centerY, controlY, centerY, t0);
            float y1 = Quadratic(centerY, controlY, centerY, t1);
            float slope0 = QuadraticSlope(centerY, controlY, centerY, t0, half);
            float slope1 = QuadraticSlope(centerY, controlY, centerY, t1, half);
            float dx = to - from;
            float c1x = from + dx / 3;
            float c2x = to - dx / 3;
            float c1y = y0 + slope0 * dx / 3;
            float c2y = y1 - slope1 * dx / 3;
            _path.CubicTo(rightToLeft ? width - c1x : c1x, rightToLeft ? 2 * centerY - c1y : c1y,
                rightToLeft ? width - c2x : c2x, rightToLeft ? 2 * centerY - c2y : c2y,
                rightToLeft ? width - to : to, rightToLeft ? 2 * centerY - y1 : y1);
            cursor = to;
            anchor = segmentEnd;
            k++;
        }
    }

    private static float Quadratic(float from, float control, float to, float t)
    {
        float inverse = 1 - t;
        return inverse * inverse * from + 2 * inverse * t * control + t * t * to;
    }

    private static float QuadraticSlope(float from, float control, float to, float t, float length) =>
        2 * ((1 - t) * (control - from) + t * (to - control)) / length;

    private void CircularWavePath(float cx, float cy, float radius, float start, float sweep, float amplitude, float phase)
    {
        // Source: CircularWavyProgressModifiers.kt / graphics-shapes RoundedPolygon Morph. This
        // bounded desktop contour samples the normalized circle-to-star radial profile at the
        // wavelength-derived vertex count. The eased corners approximate .35/.4 outer and .5 inner
        // CornerRounding; exact graphics-shapes cubic smoothing is outside this renderer's contract.
        _path.Clear();
        float angleSteps = Math.Clamp(sweep / 360, 0, 1) * 128;
        int whole = (int)angleSteps;
        float tail = angleSteps - whole;
        Point first = _circularSamples[0];
        _path.MoveTo(first.X, first.Y);
        for (int i = 1; i <= whole; i++)
        {
            Point p = _circularSamples[i];
            _path.LineTo(p.X, p.Y);
        }
        if (tail > 0 && whole < 128)
        {
            Point a = _circularSamples[whole], b = _circularSamples[whole + 1];
            _path.LineTo(a.X + (b.X - a.X) * tail, a.Y + (b.Y - a.Y) * tail);
        }
    }

    private float CircularSweepForLength(float cx, float cy, float radius, float start, float amplitude, float phase, float fraction)
    {
        const int segments = 128;
        _circularVertexCount = Math.Max(5, (int)MathF.Round(MathF.Tau * radius / CircularWaveLength));
        _circularArcLengths[0] = 0;
        Point previous = CircularPoint(cx, cy, radius, start, amplitude, phase, _circularVertexCount);
        _circularSamples[0] = previous;
        for (int i = 1; i <= segments; i++)
        {
            Point current = CircularPoint(cx, cy, radius, start + (360f * i / segments), amplitude, phase, _circularVertexCount);
            float dx = current.X - previous.X, dy = current.Y - previous.Y;
            _circularArcLengths[i] = _circularArcLengths[i - 1] + MathF.Sqrt(dx * dx + dy * dy);
            _circularSamples[i] = current;
            previous = current;
        }
        float wanted = Math.Clamp(fraction, 0, 1) * _circularArcLengths[segments];
        int lo = 0, hi = segments;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) / 2;
            if (_circularArcLengths[mid] < wanted) lo = mid; else hi = mid;
        }
        float span = _circularArcLengths[hi] - _circularArcLengths[lo];
        float local = span <= 0 ? 0 : (wanted - _circularArcLengths[lo]) / span;
        return (lo + local) * (360f / segments);
    }

    private static Point CircularPoint(float cx, float cy, float radius, float angle, float amplitude, float phase, int vertices)
    {
        float theta = angle * (MathF.PI / 180);
        float cycle = theta / MathF.Tau * vertices - phase * vertices;
        float f = cycle - MathF.Floor(cycle);
        float u = f < .5f ? f * 2 : (f - .5f) * 2;
        float smooth = u * u * (3 - 2 * u);
        // Rounded star radii alternate 1 and .75; smoothstep softens the outer/inner joins.
        float radial = f < .5f ? 1 - .25f * smooth : .75f + .25f * smooth;
        float r = radius * (1 - amplitude * (1 - radial));
        return new Point(cx + r * MathF.Cos(theta), cy + r * MathF.Sin(theta));
    }
}

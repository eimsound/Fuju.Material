using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Theming;

namespace Fuju.Material;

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
    private const float WavyHeight = 10;
    private const float CircularSize = 40;
    private const float WavyCircularSize = 48;
    // Source: WavyProgressIndicator.kt, DurationLong2 (500 ms), increasing uses EasingStandardCubicBezier.
    private static readonly Motion AmplitudeIncrease = Motion.Milliseconds(500, Easing.CubicBezier(0.2f, 0, 0, 1));
    // Source: WavyProgressIndicator.kt, DurationLong2 (500 ms), decreasing uses EasingEmphasizedAccelerateCubicBezier.
    private static readonly Motion AmplitudeDecrease = Motion.Milliseconds(500, Easing.CubicBezier(0.3f, 0, 0.8f, 0.15f));

    private readonly Func<double>? _progress;
    private readonly bool _circular;
    private readonly bool _wavy;
    private readonly MaterialProgressPainter _painter = new();
    private readonly Animated<float>? _waveAmplitude;
    private float _amplitudeShown;
    private AnimationClock? _clock;
    private long _start = -1;
    private long _now;
    private double _shown;
    private float _thickness = DefaultThickness;
    private float _gap = MaterialProgressPainter.DefaultGap;
    private float _stopSize = MaterialProgressPainter.DefaultStopSize;
    private MaterialProgressColors _colors = MaterialProgressColors.Default;
    private StrokeCap _strokeCap = StrokeCap.Round;
    private float _amplitudeScale = 1;
    private float _waveLength = float.NaN;
    private float _waveSpeed = float.NaN;
    private bool _trackVisible = true;

    internal MaterialProgressNode(Func<double>? progress, bool circular, bool wavy)
    {
        _progress = progress;
        _circular = circular;
        _wavy = wavy;
        if (progress is not null && wavy)
        {
            _waveAmplitude = Animated.Create(WaveAmplitudeTarget(0));
            Binding<float>.Start(this, () => _waveAmplitude.Value,
                static (node, value) =>
                {
                    MaterialProgressNode self = (MaterialProgressNode)node;
                    self._amplitudeShown = value;
                    self.InvalidatePaint();
                });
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

    /// <summary>
    /// The track's thickness, in logical pixels. A flat indicator's stroke, the space before its stop mark and a
    /// circular indicator's stroke all follow it; the stop mark keeps its own size, as the reference's
    /// <c>StopSize</c> does. The wavy forms keep their own height and wave, which is what draws them.
    /// </summary>
    public float Thickness => _thickness;

    /// <summary>The colour roles the indicator paints with.</summary>
    public MaterialProgressColors Colors => _colors;

    /// <summary>The cap at each end of the active indicator, its track and its stop mark.</summary>
    public StrokeCap StrokeCap => _strokeCap;

    /// <summary>The gap between the active indicator and the track, in logical pixels.</summary>
    public float Gap => _gap;

    /// <summary>The linear stop mark's size, in logical pixels.</summary>
    public float StopSize => _stopSize;

    /// <summary>The share of the default wave amplitude the wavy forms draw.</summary>
    public float WaveAmplitude => _amplitudeScale;

    /// <summary>The wave's length in logical pixels, or NaN for the form's default.</summary>
    public float WaveLength => _waveLength;

    /// <summary>The wave's speed in logical pixels per second, or NaN for one wavelength per second.</summary>
    public float WaveSpeed => _waveSpeed;

    /// <summary>Whether the track behind the active indicator is painted.</summary>
    public bool IsTrackVisible => _trackVisible;

    /// <summary>Sets the track's thickness.</summary>
    /// <param name="pixels">A positive, finite length in logical pixels.</param>
    /// <exception cref="ArgumentOutOfRangeException">The thickness is not a finite, positive length.</exception>
    public MaterialProgressNode SetThickness(float pixels)
    {
        if (!float.IsFinite(pixels) || pixels <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pixels), pixels, "The thickness must be a finite, positive length.");
        }
        if (_thickness.Equals(pixels))
            return this;
        _thickness = pixels;
        InvalidateLayout();
        InvalidatePaint();
        return this;
    }

    /// <summary>Sets the colour roles; a theme switch still resolves them.</summary>
    public MaterialProgressNode SetColors(MaterialProgressColors colors)
    {
        if (_colors == colors)
        {
            return this;
        }
        _colors = colors;
        InvalidatePaint();
        return this;
    }

    /// <summary>Sets the active indicator's, track's and stop mark's cap.</summary>
    public MaterialProgressNode SetStrokeCap(StrokeCap cap)
    {
        if (_strokeCap == cap)
        {
            return this;
        }
        _strokeCap = cap;
        InvalidatePaint();
        return this;
    }

    /// <summary>Sets the gap between the active indicator and the track.</summary>
    /// <param name="pixels">A finite, non-negative length in logical pixels.</param>
    public MaterialProgressNode SetGap(float pixels)
    {
        if (!float.IsFinite(pixels) || pixels < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pixels), pixels,
                "The gap must be a finite, non-negative length.");
        }
        if (_gap.Equals(pixels))
        {
            return this;
        }
        _gap = pixels;
        InvalidatePaint();
        return this;
    }

    /// <summary>Shows or removes the track, as the guidance asks inside a button.</summary>
    public MaterialProgressNode SetTrackVisible(bool visible)
    {
        if (_trackVisible == visible)
        {
            return this;
        }
        _trackVisible = visible;
        InvalidatePaint();
        return this;
    }

    /// <summary>Sets the share of the default wave amplitude the wavy forms draw.</summary>
    /// <param name="amplitude">From 0, which draws no wave, to 1, the full wave.</param>
    public MaterialProgressNode SetWaveAmplitude(float amplitude)
    {
        if (!float.IsFinite(amplitude) || amplitude < 0 || amplitude > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(amplitude), amplitude,
                "The amplitude must be finite, from 0 to 1.");
        }
        if (_amplitudeScale.Equals(amplitude))
        {
            return this;
        }
        _amplitudeScale = amplitude;
        InvalidatePaint();
        return this;
    }

    /// <summary>Sets the wave's length in logical pixels.</summary>
    /// <param name="pixels">A finite, positive length, or NaN for the form's default.</param>
    public MaterialProgressNode SetWaveLength(float pixels)
    {
        if (!float.IsNaN(pixels) && (!float.IsFinite(pixels) || pixels <= 0))
        {
            throw new ArgumentOutOfRangeException(nameof(pixels), pixels,
                "The wavelength must be a finite, positive length or NaN for the default.");
        }
        if (_waveLength.Equals(pixels))
        {
            return this;
        }
        _waveLength = pixels;
        InvalidatePaint();
        return this;
    }

    /// <summary>Sets the wave's speed in logical pixels per second.</summary>
    /// <param name="pixelsPerSecond">A finite, non-negative speed, or NaN for one wavelength per second.</param>
    public MaterialProgressNode SetWaveSpeed(float pixelsPerSecond)
    {
        if (!float.IsNaN(pixelsPerSecond) && (!float.IsFinite(pixelsPerSecond) || pixelsPerSecond < 0))
        {
            throw new ArgumentOutOfRangeException(nameof(pixelsPerSecond), pixelsPerSecond,
                "The wave speed must be finite, non-negative, or NaN for one wavelength per second.");
        }
        if (_waveSpeed.Equals(pixelsPerSecond))
        {
            return this;
        }
        _waveSpeed = pixelsPerSecond;
        InvalidatePaint();
        return this;
    }

    /// <summary>Sets the linear stop mark's size.</summary>
    /// <param name="pixels">A finite, positive length in logical pixels, never larger than the track.</param>
    public MaterialProgressNode SetStopSize(float pixels)
    {
        if (!float.IsFinite(pixels) || pixels <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pixels), pixels,
                "The stop size must be a finite, positive length.");
        }
        if (_stopSize.Equals(pixels))
        {
            return this;
        }
        _stopSize = pixels;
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

    /// <inheritdoc/>
    protected override void PaintContent(PaintContext context)
    {
        if (ShouldAnimate && WindowHost is { IsShowing: true } host
            && !host.Clock.ReducesMotion && !host.Clock.IsAnimating(this))
        {
            Start(host);
        }

        var state = new MaterialProgressPaintState(
            _shown,
            IsIndeterminate,
            _circular,
            _wavy,
            _thickness,
            IsRightToLeft,
            _start,
            _now,
            WindowHost?.Clock.ReducesMotion == true,
            CurrentAmplitude,
            _strokeCap,
            _gap,
            _stopSize,
            _amplitudeScale,
            _waveLength,
            _waveSpeed,
            _trackVisible);
        _painter.Paint(
            context,
            state,
            context.Theme.Get(_colors.Active),
            context.Theme.Get(_colors.Track),
            context.Theme.Get(_colors.Stop),
            Bounds.Size);
    }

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

    // Source: internal/LinearWavyProgressModifiers.kt, updateOffsetAnimation: the wave's offset always runs, and is
    // drawn while the amplitude is above zero, so the wave keeps moving while its amplitude falls.
    private bool ShouldAnimate => IsIndeterminate || (_wavy && (WaveAmplitudeTarget(_shown) > 0 ||
        _amplitudeShown > 0));

    private static float WaveAmplitudeTarget(double progress) => progress > 0.1 && progress < 0.95 ? 1 : 0;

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

    internal float CurrentAmplitude => IsIndeterminate ? 1 : _waveAmplitude?.Value ?? WaveAmplitudeTarget(_shown);

    // The circular geometry the painter measured last, kept on the node for tests and diagnostics.
    internal Point[] LastCircularSamples => _painter.CircularSamples;
    internal Point LastCircularActiveStart => _painter.LastCircularActiveStart;
    internal Point LastCircularActiveEnd => _painter.LastCircularActiveEnd;
    internal Point LastCircularTrackStart => _painter.LastCircularTrackStart;
    internal Point LastCircularTrackEnd => _painter.LastCircularTrackEnd;
    internal float LastCircularTrackGapLength => _painter.LastCircularTrackGapLength;
    internal float LastCircularTrackStartDistance => _painter.LastCircularTrackStartDistance;
    internal float LastCircularTrackEndDistance => _painter.LastCircularTrackEndDistance;
    internal float LastCircularProgressLength => _painter.LastCircularProgressLength;
    internal float LastCircularProgressContourLength => _painter.LastCircularProgressContourLength;
    internal float LastCircularTrackStartAngle => _painter.LastCircularTrackStartAngle;
    internal float LastCircularGapSweep => _painter.LastCircularGapSweep;
    internal float LastCircularWaveShiftDegrees => _painter.LastCircularWaveShiftDegrees;
}

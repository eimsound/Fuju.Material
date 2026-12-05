using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3 Expressive loading indicators with progress-driven or continuous shape morphing.</summary>
public static class MaterialLoadingIndicator
{
    /// <summary>An uncontained shape-morphing indicator driven by progress from zero to one.</summary>
    public static MaterialLoadingIndicatorNode Determinate(
        Func<double> progress,
        string? name = "Loading",
        IReadOnlyList<MaterialLoadingShape>? shapes = null) => new(progress, false, name, shapes);
    /// <summary>A contained shape-morphing indicator driven by progress from zero to one.</summary>
    public static MaterialLoadingIndicatorNode ContainedDeterminate(
        Func<double> progress,
        string? name = "Loading",
        IReadOnlyList<MaterialLoadingShape>? shapes = null) => new(progress, true, name, shapes);
    /// <summary>An uncontained indicator that loops through the Material shape sequence.</summary>
    public static MaterialLoadingIndicatorNode Indeterminate(
        string? name = "Loading",
        IReadOnlyList<MaterialLoadingShape>? shapes = null) => new(null, false, name, shapes);
    /// <summary>A contained indicator that loops through the Material shape sequence.</summary>
    public static MaterialLoadingIndicatorNode ContainedIndeterminate(
        string? name = "Loading",
        IReadOnlyList<MaterialLoadingShape>? shapes = null) => new(null, true, name, shapes);
}

/// <summary>Material shape profiles accepted by a loading indicator's optional custom sequence.</summary>
public enum MaterialLoadingShape
{
    /// <summary>The ten-repetition soft burst.</summary>
    SoftBurst,
    /// <summary>The nine-point rounded cookie star.</summary>
    Cookie9,
    /// <summary>The rounded five-sided Material polygon.</summary>
    Pentagon,
    /// <summary>The rounded pill Material polygon.</summary>
    Pill,
    /// <summary>The eight-point rounded sunny star.</summary>
    Sunny,
    /// <summary>The four-repetition rounded cookie.</summary>
    Cookie4,
    /// <summary>The transformed Material oval.</summary>
    Oval,
    /// <summary>The ten-vertex Material circle.</summary>
    Circle
}

/// <summary>A passive Material 3 loading indicator, sized to 48 by 48 logical pixels.</summary>
public sealed class MaterialLoadingIndicatorNode : Node, IAnimator
{
    private const float ContainerSize = 48, ActiveSize = 38;
    // Source: AndroidX LoadingIndicator.kt: MorphIntervalMillis, GlobalRotationDurationMillis, QuarterRotation.
    private const int MorphIntervalMilliseconds = 650, GlobalRotationMilliseconds = 4666;
    // Source: AndroidX LoadingIndicator.kt: spring(dampingRatio=.6, stiffness=200, visibilityThreshold=.1).
    private const float SpringDamping = .6f, SpringStiffness = 200f;
    private static readonly long MorphInterval = TimeSpan.FromMilliseconds(MorphIntervalMilliseconds).Ticks;
    private static readonly long GlobalRotationDuration = TimeSpan.FromMilliseconds(GlobalRotationMilliseconds).Ticks;
    private static readonly MaterialLoadingShape[] s_defaultIndeterminate = [MaterialLoadingShape.SoftBurst, MaterialLoadingShape.Cookie9, MaterialLoadingShape.Pentagon, MaterialLoadingShape.Pill, MaterialLoadingShape.Sunny, MaterialLoadingShape.Cookie4, MaterialLoadingShape.Oval];
    private static readonly MaterialLoadingShape[] s_defaultDeterminate = [MaterialLoadingShape.Circle, MaterialLoadingShape.SoftBurst];
    private readonly Func<double>? _progress;
    private readonly bool _contained;
    private readonly string? _name;
    private readonly MaterialLoadingShape[] _shapes;
    private readonly MaterialLoadingShapeGeometry[] _geometry;
    private readonly PathBuilder _path = new();
    private readonly PathBuilder _containerPath = new();
    private readonly Point[] _points;
    private readonly float _scaleFactor;
    private AnimationClock? _clock;
    private long _start = -1, _now;
    private double _shown;

    internal MaterialLoadingIndicatorNode(Func<double>? progress, bool contained, string? name, IReadOnlyList<MaterialLoadingShape>? shapes)
    {
        if (name is not null) ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _progress = progress;
        _contained = contained;
        _name = name;
        IReadOnlyList<MaterialLoadingShape> sequence = shapes ?? (progress is null ? s_defaultIndeterminate : s_defaultDeterminate);
        if (sequence.Count < 2) throw new ArgumentException("A loading indicator shape sequence requires at least two shapes.", nameof(shapes));
        _shapes = new MaterialLoadingShape[sequence.Count];
        _geometry = new MaterialLoadingShapeGeometry[sequence.Count];
        float scale = 1;
        for (int i = 0; i < sequence.Count; i++)
        {
            if (!Enum.IsDefined(sequence[i])) throw new ArgumentOutOfRangeException(nameof(shapes));
            _shapes[i] = sequence[i];
            _geometry[i] = MaterialLoadingShapeGeometry.Create(sequence[i], shapes is null && progress is not null && i == 0);
            scale = MathF.Min(scale, _geometry[i].RotationSafeScale);
        }
        _scaleFactor = ActiveSize / ContainerSize * scale;
        _points = new Point[MaterialLoadingShapeGeometry.PointCount];
        if (progress is not null)
        {
            Binding<double>.Start(this, progress, static (node, value) => ((MaterialLoadingIndicatorNode)node).Show(value));
            _shown = Fraction(Reactive.Untracked(progress));
        }
    }

    /// <summary>Whether the indicator has no determinate progress value.</summary>
    public bool IsIndeterminate => _progress is null;
    /// <summary>The clamped determinate fraction or NaN for an indeterminate indicator.</summary>
    public double Progress => IsIndeterminate ? double.NaN : _shown;
    /// <summary>The current within-shape morph fraction.</summary>
    public double MorphFraction => IsIndeterminate ? SpringProgress((float)Math.Max(0, _now - Math.Max(0, _start)) / TimeSpan.TicksPerSecond) : Segment(_shown, _shapes.Length - 1).fraction;

    private static double Fraction(double value) => double.IsFinite(value) ? Math.Clamp(value, 0, 1) : 0;
    private void Show(double value) { _shown = Fraction(value); InvalidatePaint(); InvalidateSemantics(); }

    /// <inheritdoc/>
    protected override Size MeasureContent(LayoutPass pass, in Constraints constraints, in Edges padding) => constraints.Constrain(new Size(ContainerSize, ContainerSize));
    /// <inheritdoc/>
    protected override SemanticRole SemanticRoleHint => SemanticRole.ProgressIndicator;
    /// <inheritdoc/>
    protected override void DescribeSemantics(SemanticsBuilder semantics)
    {
        if (_name is not null) semantics.Name(_name);
        if (!IsIndeterminate) semantics.Range(_shown, 0, 1).ReadOnly();
    }
    /// <inheritdoc/>
    protected override void OnMount() { if (IsIndeterminate && WindowHost is { } host) Start(host); }
    /// <inheritdoc/>
    protected override void OnUnmount() { _clock?.Remove(this); _clock = null; _start = -1; }

    private void Start(WindowHost host)
    {
        if (!IsIndeterminate || host.Clock.ReducesMotion || !IsEffectivelyVisible) return;
        _clock = host.Clock;
        host.Clock.Add(this);
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        if (reduceMotion || !IsEffectivelyVisible) return false;
        _now = now.Ticks;
        if (_start < 0) _start = _now;
        InvalidatePaint();
        return IsIndeterminate;
    }

    /// <inheritdoc/>
    protected override void PaintContent(PaintContext context)
    {
        if (IsIndeterminate && WindowHost is { IsShowing: true } host && !host.Clock.ReducesMotion && !host.Clock.IsAnimating(this)) Start(host);
        float width = Bounds.Size.Width, height = Bounds.Size.Height;
        if (!context.PushClip(new Rect(0, 0, width, height), default)) return;
        if (_contained)
        {
            _containerPath.Clear().MoveTo(width / 2, height / 2 - MathF.Min(width, height) / 2)
                .AddArc(new Point(width / 2, height / 2), MathF.Min(width, height) / 2, -90, 360).Close();
            context.FillPath(_containerPath, default, 1, context.Theme.Get(MaterialColors.PrimaryContainer));
        }

        (int index, float morph, float morphRotation, float globalRotation) state = IsIndeterminate ? IndeterminateState() : DeterminateState();
        int next = IsIndeterminate ? (state.index + 1) % _shapes.Length : Math.Min(state.index + 1, _shapes.Length - 1);
        float side = MathF.Min(width, height);
        float activeScale = side * _scaleFactor;
        float rotation = state.morphRotation + state.globalRotation;
        float radians = rotation * MathF.PI / 180, sin = MathF.Sin(radians), cos = MathF.Cos(radians);
        Point last = MaterialLoadingShapeGeometry.Interpolate(_geometry[state.index], _geometry[next], _points.Length - 1, state.morph);
        Transform(last, activeScale, width / 2, height / 2, sin, cos, out float lastX, out float lastY);
        _path.Clear().MoveTo(lastX, lastY);
        for (int i = 0; i < _points.Length; i++)
        {
            Point p = MaterialLoadingShapeGeometry.Interpolate(_geometry[state.index], _geometry[next], i, state.morph);
            Transform(p, activeScale, width / 2, height / 2, sin, cos, out float x, out float y);
            _path.LineTo(x, y);
        }
        _path.Close();
        context.FillPath(_path, default, 1, context.Theme.Get(_contained ? MaterialColors.OnPrimaryContainer : MaterialColors.Primary));
        context.PopClip();
    }

    private (int index, float morph, float morphRotation, float globalRotation) DeterminateState()
    {
        (int index, double fraction) = Segment(_shown, _shapes.Length - 1);
        return (index, (float)fraction, (float)(-_shown * 180), 0);
    }

    private (int index, float morph, float morphRotation, float globalRotation) IndeterminateState()
    {
        long elapsed = Math.Max(0, _now - Math.Max(0, _start));
        int index = (int)(elapsed / MorphInterval % _shapes.Length);
        float seconds = (float)(elapsed % MorphInterval) / TimeSpan.TicksPerSecond;
        float spring = SpringValue(seconds);
        float morphRotation = (index + 1) * 90 + spring * 90;
        float globalRotation = (float)(elapsed % GlobalRotationDuration) / GlobalRotationDuration * 360;
        return (index, Math.Clamp(spring, 0, 1), morphRotation, globalRotation);
    }

    private static (int index, double fraction) Segment(double value, int count)
    {
        double scaled = Math.Clamp(value, 0, 1) * count;
        int index = Math.Min((int)scaled, count - 1);
        return (index, value >= 1 ? 1 : scaled - index);
    }

    private static float SpringProgress(float seconds) => Math.Clamp(SpringValue(seconds), 0, 1);

    // Analytical unit-mass under-damped spring response. The source uses Animatable.spring and
    // hides numerical overshoot by clamping morph geometry to [0,1]. The 650ms delayed restart
    // and angle still use this spring value, matching the source's separate morph and rotation.
    private static float SpringValue(float seconds)
    {
        float omega = MathF.Sqrt(SpringStiffness);
        float damped = omega * MathF.Sqrt(1 - SpringDamping * SpringDamping);
        float coefficient = SpringDamping / MathF.Sqrt(1 - SpringDamping * SpringDamping);
        return 1 - MathF.Exp(-SpringDamping * omega * seconds) * (MathF.Cos(damped * seconds) + coefficient * MathF.Sin(damped * seconds));
    }

    private static void Transform(Point point, float scale, float cx, float cy, float sin, float cos, out float x, out float y)
    {
        float dx = (point.X - .5f) * scale, dy = (point.Y - .5f) * scale;
        x = cx + dx * cos - dy * sin;
        y = cy + dx * sin + dy * cos;
    }
}

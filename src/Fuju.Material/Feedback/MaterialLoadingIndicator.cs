using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3 Expressive loading indicators with progress-driven or continuous shape morphing.</summary>
public static class MaterialLoadingIndicator
{
    /// <summary>An uncontained shape-morphing indicator driven by progress from zero to one.</summary>
    /// <param name="progress">The progress to show, from 0 to 1.</param>
    /// <param name="name">The indicator's accessible name, or <see langword="null"/> for none.</param>
    /// <param name="shapes">
    /// The shapes to morph through, from <see cref="MaterialShapes"/> or a polygon of the caller's own; the default is the
    /// reference's circle into a soft burst.
    /// </param>
    internal static MaterialLoadingIndicatorNode Determinate(
        Func<double> progress,
        string? name = "Loading",
        IReadOnlyList<MaterialPolygon>? shapes = null) => new(progress, false, name, shapes);

    /// <summary>A contained shape-morphing indicator driven by progress from zero to one.</summary>
    /// <param name="progress">The progress to show, from 0 to 1.</param>
    /// <param name="name">The indicator's accessible name, or <see langword="null"/> for none.</param>
    /// <param name="shapes">The shapes to morph through; the default is the reference's circle into a soft burst.</param>
    internal static MaterialLoadingIndicatorNode ContainedDeterminate(
        Func<double> progress,
        string? name = "Loading",
        IReadOnlyList<MaterialPolygon>? shapes = null) => new(progress, true, name, shapes);

    /// <summary>An uncontained indicator that loops through the Material shape sequence.</summary>
    /// <param name="name">The indicator's accessible name, or <see langword="null"/> for none.</param>
    /// <param name="shapes">The shapes to morph through; the default is the reference's seven.</param>
    internal static MaterialLoadingIndicatorNode Indeterminate(
        string? name = "Loading",
        IReadOnlyList<MaterialPolygon>? shapes = null) => new(null, false, name, shapes);

    /// <summary>A contained indicator that loops through the Material shape sequence.</summary>
    /// <param name="name">The indicator's accessible name, or <see langword="null"/> for none.</param>
    /// <param name="shapes">The shapes to morph through; the default is the reference's seven.</param>
    internal static MaterialLoadingIndicatorNode ContainedIndeterminate(
        string? name = "Loading",
        IReadOnlyList<MaterialPolygon>? shapes = null) => new(null, true, name, shapes);

    /// <summary>
    /// The sequence a looping indicator runs through, from LoadingIndicator.kt's <c>indeterminateIndicatorPolygons</c>:
    /// soft burst, nine-sided cookie, pentagon, pill, sunny, four-sided cookie and oval.
    /// </summary>
    public static IReadOnlyList<MaterialPolygon> DefaultShapes { get; } =
    [
        MaterialShapes.SoftBurst, MaterialShapes.Cookie9Sided, MaterialShapes.Pentagon, MaterialShapes.Pill,
        MaterialShapes.Sunny, MaterialShapes.Cookie4Sided, MaterialShapes.Oval,
    ];

    /// <summary>The sequence a determinate indicator morphs through, from the same source's determinate polygons.</summary>
    public static IReadOnlyList<MaterialPolygon> DefaultDeterminateShapes { get; } =
    [
        MaterialShapes.Circle, MaterialShapes.SoftBurst,
    ];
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
    private readonly Func<double>? _progress;
    private readonly bool _contained;
    private readonly string? _name;
    private readonly MaterialPolygonMorph[] _morphs;
    private readonly PathBuilder _path = new();
    private readonly PathBuilder _containerPath = new();
    private readonly float _scaleFactor;
    private AnimationClock? _clock;
    private long _start = -1, _now;
    private double _shown;

    internal MaterialLoadingIndicatorNode(Func<double>? progress, bool contained, string? name,
        IReadOnlyList<MaterialPolygon>? shapes)
    {
        if (name is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _progress = progress;
        _contained = contained;
        _name = name;
        IReadOnlyList<MaterialPolygon> sequence = shapes ??
            (progress is null ? MaterialLoadingIndicator.DefaultShapes : MaterialLoadingIndicator.DefaultDeterminateShapes);
        if (sequence.Count < 2)
            throw new ArgumentException("A loading indicator shape sequence requires at least two shapes.", nameof(shapes));

        // The indicator turns as it morphs, so every shape is scaled to stay inside its box at any angle: the reference
        // takes the worst of the sequence, so no shape in it ever clips.
        float scale = 1;
        foreach (MaterialPolygon shape in sequence)
        {
            ArgumentNullException.ThrowIfNull(shape);
            scale = MathF.Min(scale, RotationSafeScale(shape));
        }

        _scaleFactor = ActiveSize / ContainerSize * scale;
        _morphs = new MaterialPolygonMorph[sequence.Count];
        for (int i = 0; i < sequence.Count; i++)
            _morphs[i] = new MaterialPolygonMorph(sequence[i], sequence[(i + 1) % sequence.Count]);
        if (progress is not null)
        {
            Binding<double>.Start(this, progress, static (node, value) => ((MaterialLoadingIndicatorNode)node).Show(value));
            _shown = Fraction(Reactive.Untracked(progress));
        }
    }

    /// <summary>
    /// How far a shape has to shrink to stay inside a box of its own size while it turns, from the indicator's
    /// <c>max(scaleX, scaleY)</c> choice per polygon: its widest side against the circle its furthest point sweeps.
    /// </summary>
    private static float RotationSafeScale(MaterialPolygon shape)
    {
        MaterialPolygon normalized = shape.Normalized();
        Rect bounds = normalized.Bounds();
        float widest = MathF.Max(bounds.Width, bounds.Height);
        float diameter = MathF.Max(.0001f, normalized.MaxRadius * 2);
        return widest / diameter;
    }

    /// <summary>Whether the indicator has no determinate progress value.</summary>
    public bool IsIndeterminate => _progress is null;
    /// <summary>The clamped determinate fraction or NaN for an indeterminate indicator.</summary>
    public double Progress => IsIndeterminate ? double.NaN : _shown;
    /// <summary>The current within-shape morph fraction.</summary>
    public double MorphFraction => IsIndeterminate
        ? SpringProgress((float)Math.Max(0, _now - Math.Max(0, _start)) / TimeSpan.TicksPerSecond)
        : Segment(_shown, _morphs.Length - 1).fraction;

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
        float side = MathF.Min(width, height);
        float activeScale = side * _scaleFactor;
        float rotation = state.morphRotation + state.globalRotation;
        float radians = rotation * MathF.PI / 180, sin = MathF.Sin(radians), cos = MathF.Cos(radians);
        IReadOnlyList<MaterialPolygonCubic> cubics = _morphs[state.index].CubicsAt(state.morph);
        // The frame is placed by its own middle, as LoadingIndicator.kt's processPath does, and then centred again once it has
        // turned: a shape whose middle is not the middle of its box — a pentagon's bounds are not centred on its centre — would
        // otherwise orbit, and turning it about the box's middle would let a lopsided frame drift off centre. Ours: the
        // second centring, which the reference leaves to the canvas's own rotation.
        Rect frame = TightBounds(cubics);
        float middleX = frame.X + (frame.Width / 2), middleY = frame.Y + (frame.Height / 2);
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
        context.FillPath(_path, default, 1, context.Theme.Get(_contained ? MaterialColors.OnPrimaryContainer : MaterialColors.Primary));
        context.PopClip();
    }

    private (int index, float morph, float morphRotation, float globalRotation) DeterminateState()
    {
        (int index, double fraction) = Segment(_shown, _morphs.Length - 1);
        return (index, (float)fraction, (float)(-_shown * 180), 0);
    }

    private (int index, float morph, float morphRotation, float globalRotation) IndeterminateState()
    {
        long elapsed = Math.Max(0, _now - Math.Max(0, _start));
        int index = (int)(elapsed / MorphInterval % _morphs.Length);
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

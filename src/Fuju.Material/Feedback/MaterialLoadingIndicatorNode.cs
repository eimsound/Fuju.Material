using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>A passive Material 3 loading indicator, sized to 48 by 48 logical pixels.</summary>
public sealed class MaterialLoadingIndicatorNode : Node, IAnimator
{
    private const float ContainerSize = 48;
    private const float ActiveSize = 38;

    private readonly Func<double>? _progress;
    private readonly bool _contained;
    private readonly string? _name;
    private readonly MaterialPolygonMorph[] _morphs;
    private readonly MaterialLoadingIndicatorPainter _painter = new();
    private readonly float _scaleFactor;
    private MaterialLoadingIndicatorColors _colors = MaterialLoadingIndicatorColors.Default;
    private MaterialPolygon? _containerShape;
    private AnimationClock? _clock;
    private long _start = -1;
    private long _now;
    private double _shown;

    internal MaterialLoadingIndicatorNode(Func<double>? progress, bool contained, string? name,
        IReadOnlyList<MaterialPolygon>? shapes)
    {
        if (name is { Length: > 0 })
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
            scale = MathF.Min(scale, MaterialLoadingIndicatorPainter.RotationSafeScale(shape));
        }

        _scaleFactor = ActiveSize / ContainerSize * scale;
        // Source: LoadingIndicator.kt, morphSequence: each polygon is normalized before it is morphed, so a caller's
        // polygon of any size or place fills the same unit box as the built-in shapes.
        var normalized = new MaterialPolygon[sequence.Count];
        for (int i = 0; i < sequence.Count; i++)
            normalized[i] = sequence[i].Normalized();
        _morphs = new MaterialPolygonMorph[sequence.Count];
        for (int i = 0; i < sequence.Count; i++)
            _morphs[i] = new MaterialPolygonMorph(normalized[i], normalized[(i + 1) % sequence.Count]);
        if (progress is not null)
        {
            Binding<double>.Start(this, progress,
                static (node, value) => ((MaterialLoadingIndicatorNode)node).Show(value));
            _shown = Fraction(Reactive.Untracked(progress));
        }
    }

    /// <summary>Whether the indicator has no determinate progress value.</summary>
    public bool IsIndeterminate => _progress is null;

    /// <summary>The clamped determinate fraction or NaN for an indeterminate indicator.</summary>
    public double Progress => IsIndeterminate ? double.NaN : _shown;

    /// <summary>The colour roles the indicator paints with.</summary>
    public MaterialLoadingIndicatorColors Colors => _colors;

    /// <summary>The contained form's container shape, or <see langword="null"/> for the reference's fully rounded box.</summary>
    public MaterialPolygon? ContainerShape => _containerShape;

    /// <summary>Sets the contained form's container shape, or null for the fully rounded box.</summary>
    public MaterialLoadingIndicatorNode SetContainerShape(MaterialPolygon? shape)
    {
        if (ReferenceEquals(_containerShape, shape))
        {
            return this;
        }
        _containerShape = shape;
        InvalidatePaint();
        return this;
    }

    /// <summary>Sets the colour roles; a theme switch still resolves them.</summary>
    public MaterialLoadingIndicatorNode SetColors(MaterialLoadingIndicatorColors colors)
    {
        if (_colors == colors)
        {
            return this;
        }
        _colors = colors;
        InvalidatePaint();
        return this;
    }

    /// <summary>
    /// The current within-shape morph progress. An indeterminate indicator's passes 1 while its spring overshoots, as
    /// the reference's does.
    /// </summary>
    public double MorphFraction => IsIndeterminate
        ? MaterialLoadingIndicatorPainter.SpringProgress(
            (float)Math.Max(0, _now - Math.Max(0, _start)) / TimeSpan.TicksPerSecond)
        : MaterialLoadingIndicatorPainter.Segment(_shown, _morphs.Length - 1).fraction;

    private static double Fraction(double value) => double.IsFinite(value) ? Math.Clamp(value, 0, 1) : 0;

    private void Show(double value)
    {
        _shown = Fraction(value);
        InvalidatePaint();
        InvalidateSemantics();
    }

    /// <inheritdoc/>
    protected override Size MeasureContent(LayoutPass pass, in Constraints constraints, in Edges padding) =>
        constraints.Constrain(new Size(ContainerSize, ContainerSize));

    /// <inheritdoc/>
    protected override SemanticRole SemanticRoleHint => SemanticRole.ProgressIndicator;

    /// <inheritdoc/>
    protected override void DescribeSemantics(SemanticsBuilder semantics)
    {
        if (_name is not null)
            semantics.Name(_name.Length == 0 ? MaterialText.Loading : _name);
        if (!IsIndeterminate)
            semantics.Range(_shown, 0, 1).ReadOnly();
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        if (IsIndeterminate && WindowHost is { } host)
            Start(host);
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _clock?.Remove(this);
        _clock = null;
        _start = -1;
    }

    /// <inheritdoc/>
    protected override void PaintContent(PaintContext context)
    {
        if (IsIndeterminate && WindowHost is { IsShowing: true } host
            && !host.Clock.ReducesMotion && !host.Clock.IsAnimating(this))
        {
            Start(host);
        }

        var state = new MaterialLoadingIndicatorPaintState(
            _shown, IsIndeterminate, _start, _now, _scaleFactor, _morphs);
        _painter.Paint(
            context,
            Bounds.Size,
            state,
            _contained,
            context.Theme.Get(_colors.Indicator),
            context.Theme.Get(_colors.Container),
            context.Theme.Get(_colors.OnContainer),
            _containerShape);
    }

    private void Start(WindowHost host)
    {
        if (!IsIndeterminate || host.Clock.ReducesMotion || !IsEffectivelyVisible)
            return;
        _clock = host.Clock;
        host.Clock.Add(this);
    }

    internal Point LastFirstPoint => _painter.LastFirstPoint;

    internal float LastMorphRotation => _painter.LastMorphRotation;

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        if (reduceMotion || !IsEffectivelyVisible)
            return false;
        _now = now.Ticks;
        if (_start < 0)
            _start = _now;
        InvalidatePaint();
        return IsIndeterminate;
    }
}

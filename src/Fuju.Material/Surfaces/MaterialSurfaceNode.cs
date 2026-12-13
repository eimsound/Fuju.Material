using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// A Material surface: the background role it paints, the content role it hands to everything inside, its shape, and the
/// optional tonal elevation, shadow and border. Surface.kt's passive overload, as a node.
/// </summary>
/// <remarks>
/// A clickable or selectable surface puts the package's shared ripple over its content. The ripple's layers draw without
/// joining hit testing, so content with its own controls stays usable inside one.
/// </remarks>
/// <example>
/// <code>
/// MaterialSurface.Create(card).Fill(MaterialColors.SurfaceContainerLow).Corner(MaterialCorners.Large);
/// </code>
/// </example>
public sealed class MaterialSurfaceNode : Layout
{
    private readonly MaterialShapeClip _content;
    private ColorToken _fill = MaterialColors.Surface;
    private ColorToken _contentColor = MaterialColors.OnSurface;
    private MetricToken _corner = MaterialCorners.None;
    private MetricToken _tonal = MaterialElevation.Level0;
    private Elevation _shadow;
    private float _borderWidth;
    private ColorToken _borderColor = MaterialColors.OutlineVariant;
    private MaterialPolygon? _shape;
    private MaterialShapeShadow? _shapeShadow;
    private readonly PathBuilder _path = new();
    private readonly Signal<Style> _frame;

    internal MaterialSurfaceNode(Node content)
    {
        ArgumentNullException.ThrowIfNull(content);
        _content = new MaterialShapeClip(content);
        AddChild(_content);
        // A style applied outright leaves what an earlier one set, so the frame is read from a signal: a surface whose
        // content role goes away then inherits its content's colour again.
        _frame = new Signal<Style>(MaterialSurfaceStyles.FrameWith(default, _contentColor));
        this.Style(() => _frame.Value);
    }

    /// <summary>The background role; Surface by default. Changing it also pairs the content role with it.</summary>
    public ColorToken FillColor => _fill;

    /// <summary>
    /// The content role everything inside inherits, or no token (<see cref="ColorToken.IsDefined"/> is false) when the
    /// background role is paired with none and the content keeps the colour around the surface.
    /// </summary>
    public ColorToken ContentColor => _contentColor;

    /// <summary>The corner the fill, border and shadow take.</summary>
    public MetricToken CornerRadius => _corner;

    /// <summary>Paints the surface in a background role and pairs the content role with it, as Compose's
    /// <c>contentColorFor</c> does: a role the scheme pairs with nothing leaves the content the colour around the
    /// surface. <see cref="MaterialColors.Surface"/> is the default.</summary>
    /// <param name="color">The background role.</param>
    public MaterialSurfaceNode Fill(ColorToken color)
    {
        _fill = color;
        // Source: Surface.kt, contentColor = contentColorFor(color), which is LocalContentColor for a colour the scheme
        // pairs with nothing.
        _contentColor = MaterialSurface.ContentColorFor(color);
        ApplyFrame();
        InvalidatePaint();
        return this;
    }

    /// <summary>Sets the content role on its own, for a surface whose content is not the paired role.</summary>
    /// <param name="color">The content role.</param>
    public MaterialSurfaceNode Content(ColorToken color)
    {
        _contentColor = color;
        ApplyFrame();
        InvalidatePaint();
        return this;
    }

    /// <summary>
    /// Draws the surface as a polygon from <see cref="MaterialShapes"/> — or one of the caller's own — instead of a rounded
    /// rectangle. The polygon is fitted to the surface's box, so the same shape draws at any size.
    /// </summary>
    /// <remarks>
    /// The shape is the surface's fill, border and shadow, and its content is clipped to it, drawing and hit testing
    /// alike, as Surface.kt clips its content to its shape. <see cref="Corner"/> is ignored while a shape is set.
    /// </remarks>
    /// <param name="shape">The polygon to draw, or <see langword="null"/> to go back to a rounded rectangle.</param>
    public MaterialSurfaceNode Shape(MaterialPolygon? shape)
    {
        _shape = shape;
        _content.SetShape(shape);
        ApplyFrame();
        InvalidatePaint();
        return this;
    }

    /// <summary>The polygon the surface is drawn as, or <see langword="null"/> for a rounded rectangle.</summary>
    public MaterialPolygon? Polygon => _shape;

    /// <summary>Sets the corner the surface is drawn with; a square surface by default.</summary>
    /// <param name="corner">The corner radius token, such as <see cref="MaterialCorners.Large"/>.</param>
    public MaterialSurfaceNode Corner(MetricToken corner)
    {
        _corner = corner;
        // The style's corner is the one its shadow and focus visual take.
        this.CornerRadius(corner);
        InvalidatePaint();
        return this;
    }

    /// <summary>
    /// Tints a <see cref="MaterialColors.Surface"/> background with the surface-tint role by the level's depth, as
    /// <c>ColorScheme.surfaceColorAtElevation</c> does. Any other background role keeps its own colour: Compose applies the
    /// tint only to the scheme's surface, which is why a tonal surface uses that role rather than a container role.
    /// </summary>
    /// <remarks>
    /// The depth a surface is tinted by is its own level and the levels of the surfaces it is inside, as Surface.kt adds
    /// its <c>tonalElevation</c> to <c>LocalAbsoluteTonalElevation</c>.
    /// </remarks>
    /// <param name="level">The tonal elevation, from <see cref="MaterialElevation"/>.</param>
    public MaterialSurfaceNode Tonal(MetricToken level)
    {
        _tonal = level;
        InvalidatePaint();
        return this;
    }

    /// <summary>
    /// Casts a shadow of the elevation given, of the surface's corner or of its polygon, as Surface.kt hands its shape to
    /// <c>graphicsLayer(shadowElevation)</c>.
    /// </summary>
    /// <param name="shadow">The shadow.</param>
    public MaterialSurfaceNode Shadow(Elevation shadow)
    {
        _shadow = shadow;
        ApplyFrame();
        InvalidatePaint();
        return this;
    }

    /// <summary>
    /// Sets the style: the content role, which is the style's so that a surface with none inherits its content's colour,
    /// and the shadow, cast from the style while the surface is a rounded rectangle and from the polygon while it is one,
    /// since the style's shadow is cast by the box.
    /// </summary>
    private void ApplyFrame()
    {
        _frame.Value = MaterialSurfaceStyles.FrameWith(_shape is null ? _shadow : default, _contentColor);
        _shapeShadow = _shape is not null && _shadow.IsVisible
            ? new MaterialShapeShadow(MaterialShapeElevations.Fixed(_shadow))
            : null;
    }

    /// <summary>Draws a border of the width and role given; none by default.</summary>
    /// <param name="width">The stroke's width, in logical pixels.</param>
    /// <param name="color">The stroke's role.</param>
    public MaterialSurfaceNode Border(float width, ColorToken color)
    {
        _borderWidth = width;
        _borderColor = color;
        InvalidatePaint();
        return this;
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = default;
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            if (!ReferenceEquals(child.Node, _content))
                continue;
            size = child.Measure(constraints);
            child.Place(0, 0);
        }

        return size;
    }

    /// <inheritdoc/>
    protected override void PaintContent(PaintContext context)
    {
        Size size = Bounds.Size;
        if (!(size.Width > 0) || !(size.Height > 0))
            return;

        // Source: Surface.kt, absoluteElevation = LocalAbsoluteTonalElevation.current + tonalElevation.
        float depth = context.Theme.Get(_tonal);
        for (Node? ancestor = Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            if (ancestor is MaterialSurfaceNode surface)
                depth += context.Theme.Get(surface._tonal);
        }

        Color fill = Tonal(context.Theme.Get(_fill), context.Theme.Get(MaterialColors.SurfaceTint),
            depth, context.Theme.Get(MaterialColors.Surface));
        if (_shape is { } shape)
        {
            _shapeShadow?.Paint(context, shape, size);
            _path.Clear();
            shape.AddTo(_path, new Rect(0, 0, size.Width, size.Height));
            context.FillPath(_path, default, 1, fill);
            if (_borderWidth > 0)
                context.StrokePath(_path, default, 1, context.Theme.Get(_borderColor), _borderWidth);
            return;
        }

        Color border = _borderWidth > 0 ? context.Theme.Get(_borderColor) : default;
        context.FillQuad(new Rect(0, 0, size.Width, size.Height), fill, border,
            new Edges(_borderWidth), new CornerRadii(context.Theme.Get(_corner)));
    }

    /// <summary>
    /// The background at a tonal elevation: Composed of the surface-tint role over the surface role, at Compose's
    /// <c>((4.5 * ln(depth + 1)) + 2) %</c>. A background that is not the surface role is returned unchanged, as
    /// Compose's <c>surfaceColorAtElevation</c> is only applied to that role.
    /// </summary>
    private static Color Tonal(Color fill, Color tint, float depth, Color surfaceRole)
    {
        if (!(depth > 0) || fill != surfaceRole)
            return fill;
        float alpha = ((4.5f * MathF.Log(depth + 1)) + 2) / 100;
        return MaterialStateLayer.Over(tint, alpha) is var layer
            ? new Color(
                (layer.R * layer.A) + (fill.R * (1 - layer.A)),
                (layer.G * layer.A) + (fill.G * (1 - layer.A)),
                (layer.B * layer.A) + (fill.B * (1 - layer.A)),
                1)
            : fill;
    }
}

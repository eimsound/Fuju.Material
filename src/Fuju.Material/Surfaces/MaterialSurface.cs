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
    private readonly Node _content;
    private ColorToken _fill = MaterialColors.Surface;
    private ColorToken _contentColor = MaterialColors.OnSurface;
    private MetricToken _corner = MaterialCorners.None;
    private MetricToken _tonal = MaterialElevation.Level0;
    private Elevation _shadow;
    private float _borderWidth;
    private ColorToken _borderColor = MaterialColors.OutlineVariant;
    private MaterialPolygon? _shape;
    private readonly PathBuilder _path = new();

    internal MaterialSurfaceNode(Node content)
    {
        ArgumentNullException.ThrowIfNull(content);
        _content = content;
        AddChild(content);
        this.Style(MaterialSurfaceStyles.Frame).Foreground(_contentColor);
    }

    /// <summary>The background role; Surface by default. Changing it also pairs the content role with it.</summary>
    public ColorToken FillColor => _fill;

    /// <summary>The content role everything inside inherits.</summary>
    public ColorToken ContentColor => _contentColor;

    /// <summary>The corner the fill, border and shadow take.</summary>
    public MetricToken CornerRadius => _corner;

    /// <summary>Paints the surface in a background role and pairs the content role with it, as Compose's
    /// <c>contentColorFor</c> does. <see cref="MaterialColors.Surface"/> is the default.</summary>
    /// <param name="color">The background role.</param>
    public MaterialSurfaceNode Fill(ColorToken color)
    {
        _fill = color;
        _contentColor = MaterialSurface.ContentColorFor(color);
        this.Foreground(_contentColor);
        InvalidatePaint();
        return this;
    }

    /// <summary>Sets the content role on its own, for a surface whose content is not the paired role.</summary>
    /// <param name="color">The content role.</param>
    public MaterialSurfaceNode Content(ColorToken color)
    {
        _contentColor = color;
        this.Foreground(color);
        InvalidatePaint();
        return this;
    }

    /// <summary>
    /// Draws the surface as a polygon from <see cref="MaterialShapes"/> — or one of the caller's own — instead of a rounded
    /// rectangle. The polygon is fitted to the surface's box, so the same shape draws at any size.
    /// </summary>
    /// <remarks>
    /// The shape is the surface's fill and border; the content inside is laid out as it was, so content that must not show
    /// outside the shape belongs inside the surface's padding. <see cref="Corner"/> is ignored while a shape is set.
    /// Waiting on Fuju: with clipping to a path (eimsound/Fuju#2) the surface could clip its content to the shape rather than
    /// leaving that to the layout.
    /// </remarks>
    /// <param name="shape">The polygon to draw, or <see langword="null"/> to go back to a rounded rectangle.</param>
    public MaterialSurfaceNode Shape(MaterialPolygon? shape)
    {
        _shape = shape;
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
        InvalidatePaint();
        return this;
    }

    /// <summary>
    /// Tints a <see cref="MaterialColors.Surface"/> background with the surface-tint role by the level's depth, as
    /// <c>ColorScheme.surfaceColorAtElevation</c> does. Any other background role keeps its own colour: Compose applies the
    /// tint only to the scheme's surface, which is why a tonal surface uses that role rather than a container role.
    /// </summary>
    /// <param name="level">The tonal elevation, from <see cref="MaterialElevation"/>.</param>
    public MaterialSurfaceNode Tonal(MetricToken level)
    {
        _tonal = level;
        InvalidatePaint();
        return this;
    }

    /// <summary>Casts a shadow of the elevation given, from the Material elevation levels.</summary>
    /// <param name="shadow">The shadow, such as one of <see cref="MaterialSurfaceStyles"/>' card levels.</param>
    public MaterialSurfaceNode Shadow(Elevation shadow)
    {
        _shadow = shadow;
        this.Style(MaterialSurfaceStyles.Frame).Shadow(shadow);
        InvalidatePaint();
        return this;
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

        Color fill = Tonal(context.Theme.Get(_fill), context.Theme.Get(MaterialColors.SurfaceTint),
            context.Theme.Get(_tonal), context.Theme.Get(MaterialColors.Surface));
        if (_shape is { } shape)
        {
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

    /// <summary>Whether the surface is drawn with a border, for tests and diagnostics.</summary>
    internal bool HasBorder => _borderWidth > 0;

    /// <summary>The tinted background the surface paints now, for tests and diagnostics.</summary>
    internal Color PaintedFill(Theme theme) =>
        Tonal(theme.Get(_fill), theme.Get(MaterialColors.SurfaceTint), theme.Get(_tonal),
            theme.Get(MaterialColors.Surface));
}

/// <summary>Material 3's surface: the passive node, and the clickable and selectable forms Surface.kt adds.</summary>
public static class MaterialSurface
{
    /// <summary>Creates a passive surface around the content.</summary>
    /// <param name="content">The content, laid out at the surface's own size.</param>
    public static MaterialSurfaceNode Create(Node content) => new(content);

    /// <summary>Makes a configured surface clickable: a button that presses like one, with the shared ripple, focus ring
    /// and button semantics.</summary>
    /// <param name="surface">The surface, configured before it is handed over — its fill, shape and content role are what
    /// the button draws and clips to.</param>
    /// <param name="onClick">What activating it does.</param>
    /// <param name="name">The accessible name.</param>
    public static Node Clickable(MaterialSurfaceNode surface, Action onClick, string name) =>
        Wrap(surface, onClick, name, isSelected: null, onSelected: null, SemanticRole.Button);

    /// <summary>Makes a configured surface selectable: a check box in semantics that shows the shared press indication and
    /// keeps a selected state the caller owns.</summary>
    /// <param name="surface">The surface, configured before it is handed over.</param>
    /// <param name="isSelected">Reads the selected state; tracked.</param>
    /// <param name="onSelected">Called with the next state when the surface is activated.</param>
    /// <param name="name">The accessible name.</param>
    /// <param name="role">The role assistive technologies see; a check box by default.</param>
    public static Node Selectable(MaterialSurfaceNode surface, Func<bool> isSelected, Action<bool> onSelected,
        string name, SemanticRole role = SemanticRole.CheckBox)
    {
        ArgumentNullException.ThrowIfNull(isSelected);
        ArgumentNullException.ThrowIfNull(onSelected);
        return Wrap(surface, onClick: null, name, isSelected, onSelected, role);
    }

    /// <summary>
    /// The content role paired with a background role, as Compose's <c>contentColorFor</c>: a container's content on the
    /// container, the on-surface role for every surface role, and the pairing each of the fixed roles carries.
    /// </summary>
    /// <param name="fill">The background role.</param>
    public static ColorToken ContentColorFor(ColorToken fill) =>
        fill == MaterialColors.Primary ? MaterialColors.OnPrimary
        : fill == MaterialColors.PrimaryContainer ? MaterialColors.OnPrimaryContainer
        : fill == MaterialColors.PrimaryFixed ? MaterialColors.OnPrimaryFixed
        : fill == MaterialColors.PrimaryFixedDim ? MaterialColors.OnPrimaryFixed
        : fill == MaterialColors.Secondary ? MaterialColors.OnSecondary
        : fill == MaterialColors.SecondaryContainer ? MaterialColors.OnSecondaryContainer
        : fill == MaterialColors.SecondaryFixed ? MaterialColors.OnSecondaryFixed
        : fill == MaterialColors.SecondaryFixedDim ? MaterialColors.OnSecondaryFixed
        : fill == MaterialColors.Tertiary ? MaterialColors.OnTertiary
        : fill == MaterialColors.TertiaryContainer ? MaterialColors.OnTertiaryContainer
        : fill == MaterialColors.Error ? MaterialColors.OnError
        : fill == MaterialColors.ErrorContainer ? MaterialColors.OnErrorContainer
        : fill == MaterialColors.InverseSurface ? MaterialColors.InverseOnSurface
        : fill == MaterialColors.InversePrimary ? MaterialColors.OnPrimary
        : fill == MaterialColors.SurfaceVariant ? MaterialColors.OnSurfaceVariant
        : fill == MaterialColors.Background ? MaterialColors.OnBackground
        : MaterialColors.OnSurface;

    private static Node Wrap(MaterialSurfaceNode surface, Action? onClick, string name,
        Func<bool>? isSelected, Action<bool>? onSelected, SemanticRole role)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        MetricToken shape = surface.CornerRadius;
        var ripple = new MaterialRipple(surface.ContentColor, shape)
        {
            ContentColorSource = () => surface.ContentColor,
            /* A shaped surface's indication follows the shape's outline rather than the surface's box. */
            Polygon = surface.Polygon is null ? null : () => surface.Polygon,
        };
        Node visual = ripple.Wrap(surface).Style(MaterialSurfaceStyles.Frame)
            .Role(role).AccessibleName(name);
        if (isSelected is not null)
        {
            visual.Checkable(isSelected, onSelected!).ClicksOnEnter();
            return visual;
        }

        ArgumentNullException.ThrowIfNull(onClick);
        return visual.Clickable(onClick).ClicksOnEnter();
    }
}

/// <summary>The styles a surface's shell carries: the focus ring every state shares.</summary>
public static class MaterialSurfaceStyles
{
    private static Style? s_frame;

    /// <summary>The inset focus ring a focused surface shows.</summary>
    public static Style Frame => s_frame ??= CreateFrame();

    private static Style CreateFrame()
    {
        Style frame = new Style().FocusVisible(static style => style.FocusVisual());
        frame.Freeze();
        return frame;
    }
}

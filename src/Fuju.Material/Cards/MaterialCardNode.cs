// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A card container: the variant's background, its outlined border and the composites it uses when disabled, with the
/// app's content inside. A clickable card takes the package's shared ripple around this node for its feedback.
/// </summary>
internal sealed class MaterialCardNode : Layout
{
    private readonly MaterialCardVariant _variant;
    private readonly Node _content;
    private readonly PathBuilder _path = new();
    private MaterialPolygon? _shape;
    private MaterialShapeShadow? _shadow;
    private Node? _source;

    public MaterialCardNode(MaterialCardVariant variant, Node content)
    {
        _variant = variant;
        _content = Column(content).Style(MaterialCardStyles.Content);
        AddChild(_content);
    }

    /// <summary>
    /// Casts the shadow of a shaped card itself, at the variant's elevation in each state, since its style casts a
    /// rounded rectangle's (<see cref="MaterialCardStyles.ElevationsFor"/>).
    /// </summary>
    internal void CastShadow(bool clickable) =>
        _shadow = new MaterialShapeShadow(MaterialCardStyles.ElevationsFor(_variant, clickable));

    /// <summary>Follows the clickable card's interaction state: its style's, and its shadow's elevation.</summary>
    internal void FollowState(Node source)
    {
        _source = source;
        this.InteractionStateFrom(source);
    }

    /// <inheritdoc/>
    protected override void OnStateSourceChanged()
    {
        base.OnStateSourceChanged();
        if (_shadow is { } shadow && _source is { } source)
            shadow.Update(IsEffectivelyEnabled, source.IsHovered, source.IsFocusVisible, source.IsPressed);
    }

    /// <inheritdoc/>
    protected override void OnMount() => _shadow?.Mount(this);

    /// <inheritdoc/>
    protected override void OnUnmount() => _shadow?.Unmount();

    /// <summary>The polygon the card is drawn as, or <see langword="null"/> for a rounded rectangle.</summary>
    public MaterialPolygon? PolygonShape => _shape;

    /// <summary>
    /// Draws the card as a polygon from the shape family instead of a rounded rectangle. Its content is clipped to the
    /// polygon, drawing and hit testing alike, and its indication and shadow follow it.
    /// </summary>
    public MaterialCardNode Shape(MaterialPolygon? shape)
    {
        _shape = shape;
        _content.ClipShape = shape?.ToShape();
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
        Color surface = context.Theme.Get(ContainerRole(_variant));
        Color fill = surface;
        Color border = _variant == MaterialCardVariant.Outlined
            ? context.Theme.Get(MaterialColors.OutlineVariant)
            : Color.Transparent;
        float borderWidth = _variant == MaterialCardVariant.Outlined ? 1 : 0; // Source: OutlinedCardTokens.OutlineWidth.

        if (!IsEffectivelyEnabled)
        {
            if (_variant == MaterialCardVariant.Elevated)
            {
                // Source: ElevatedCardTokens disabledContainerColor = surface at opacity 0.38 over surface: surface.
                Color disabled = context.Theme.Get(MaterialColors.Surface);
                fill = Composite(MaterialStateLayer.Over(disabled, 0.38f), disabled);
            }
            else if (_variant == MaterialCardVariant.Filled)
            {
                // Source: CardDefaults.defaultCardColors composites surfaceVariant at FilledCardTokens.DisabledContainerOpacity over the enabled container.
                fill = Composite(
                    MaterialStateLayer.Over(context.Theme.Get(MaterialColors.SurfaceVariant), 0.38f),
                    surface);
            }
            else
            {
                // Source: CardDefaults.outlinedCardBorder composites DisabledOutlineColor at DisabledOutlineOpacity over ElevatedCardTokens.ContainerColor.
                border = Composite(
                    MaterialStateLayer.Over(context.Theme.Get(MaterialColors.Outline), 0.12f),
                    context.Theme.Get(MaterialColors.SurfaceContainerLow));
            }
        }

        var bounds = new Rect(0, 0, size.Width, size.Height);
        if (_shape is { } shape)
        {
            // A shaped card is its outline: the container and the variant's border follow the polygon.
            _shadow?.Paint(context, shape, size);
            _path.Clear();
            shape.AddTo(_path, bounds);
            context.FillPath(_path, default, 1, fill);
            if (borderWidth > 0)
                context.StrokePath(_path, default, 1, border, borderWidth);
            return;
        }

        float radius = context.Theme.Get(MaterialCorners.Medium);
        var radii = new CornerRadii(radius);
        context.FillQuad(bounds, fill, border, new Edges(borderWidth), radii);
    }

    private static ColorToken ContainerRole(MaterialCardVariant variant) => variant switch
    {
        MaterialCardVariant.Elevated => MaterialColors.SurfaceContainerLow,
        MaterialCardVariant.Filled => MaterialColors.SurfaceContainerHighest,
        _ => MaterialColors.Surface,
    };

    private static Color Composite(Color top, Color bottom) =>
        new(
            (top.R * top.A) + (bottom.R * (1 - top.A)),
            (top.G * top.A) + (bottom.G * (1 - top.A)),
            (top.B * top.A) + (bottom.B * (1 - top.A)),
            1);
}

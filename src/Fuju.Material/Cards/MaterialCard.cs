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

/// <summary>The Material 3 Expressive elevated, filled and outlined card containers.</summary>
/// <remarks>
/// <para>Cards hold app supplied content. Passive cards have no input behavior; clickable cards expose a named button.</para>
/// <para>
/// The normative component sources are <see href="https://m3.material.io/components/cards/specs">card specs</see>,
/// <see href="https://m3.material.io/components/cards/guidelines">card guidelines</see> and
/// <see href="https://m3.material.io/components/cards/accessibility">card accessibility</see>. Values follow the
/// pinned <see href="https://github.com/androidx/androidx/blob/919e948eaa351c590e7e6fc89d4014fad7a6e78c/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/Card.kt">Compose Card.kt</see>
/// and the Material card tokens. Clickable cards paint their ripple and state layers after their app content, preserving
/// input to nested controls.
/// </para>
/// </remarks>
public static class MaterialCard
{
    /// <summary>Creates a passive elevated card with app supplied content.</summary>
    internal static Node Elevated(Node content) => Create(MaterialCardVariant.Elevated, content, null, null, true);

    /// <summary>Creates a passive elevated card drawn as a polygon from the shape family.</summary>
    /// <param name="content">The app supplied content.</param>
    /// <param name="shape">The polygon the card is drawn as.</param>
    internal static Node Elevated(Node content, MaterialPolygon shape) =>
        Create(MaterialCardVariant.Elevated, content, null, null, true, shape);

    /// <summary>Creates a clickable elevated card.</summary>
    /// <param name="content">The app supplied content.</param>
    /// <param name="onClick">The action invoked by pointer, keyboard or assistive technology.</param>
    /// <param name="accessibleName">The card's accessible name.</param>
    /// <param name="enabled">Whether the card responds to activation.</param>
    /// <param name="shape">The polygon the card is drawn as, or <see langword="null"/> for the medium corner radius.</param>
    internal static Node Elevated(Node content, Action onClick, string accessibleName, bool enabled = true,
        MaterialPolygon? shape = null) =>
        Create(MaterialCardVariant.Elevated, content, onClick, accessibleName, enabled, shape);

    /// <summary>Creates a passive filled card with app supplied content.</summary>
    internal static Node Filled(Node content) => Create(MaterialCardVariant.Filled, content, null, null, true);

    /// <summary>Creates a passive filled card drawn as a polygon from the shape family.</summary>
    /// <param name="content">The app supplied content.</param>
    /// <param name="shape">The polygon the card is drawn as.</param>
    internal static Node Filled(Node content, MaterialPolygon shape) =>
        Create(MaterialCardVariant.Filled, content, null, null, true, shape);

    /// <summary>Creates a clickable filled card.</summary>
    /// <param name="content">The app supplied content.</param>
    /// <param name="onClick">The action invoked by pointer, keyboard or assistive technology.</param>
    /// <param name="accessibleName">The card's accessible name.</param>
    /// <param name="enabled">Whether the card responds to activation.</param>
    /// <param name="shape">The polygon the card is drawn as, or <see langword="null"/> for the medium corner radius.</param>
    internal static Node Filled(Node content, Action onClick, string accessibleName, bool enabled = true,
        MaterialPolygon? shape = null) =>
        Create(MaterialCardVariant.Filled, content, onClick, accessibleName, enabled, shape);

    /// <summary>Creates a passive outlined card with app supplied content.</summary>
    internal static Node Outlined(Node content) => Create(MaterialCardVariant.Outlined, content, null, null, true);

    /// <summary>Creates a passive outlined card drawn as a polygon from the shape family.</summary>
    /// <param name="content">The app supplied content.</param>
    /// <param name="shape">The polygon the card is drawn as.</param>
    internal static Node Outlined(Node content, MaterialPolygon shape) =>
        Create(MaterialCardVariant.Outlined, content, null, null, true, shape);

    /// <summary>Creates a clickable outlined card.</summary>
    /// <param name="content">The app supplied content.</param>
    /// <param name="onClick">The action invoked by pointer, keyboard or assistive technology.</param>
    /// <param name="accessibleName">The card's accessible name.</param>
    /// <param name="enabled">Whether the card responds to activation.</param>
    /// <param name="shape">The polygon the card is drawn as, or <see langword="null"/> for the medium corner radius.</param>
    internal static Node Outlined(Node content, Action onClick, string accessibleName, bool enabled = true,
        MaterialPolygon? shape = null) =>
        Create(MaterialCardVariant.Outlined, content, onClick, accessibleName, enabled, shape);

    private static Node Create(MaterialCardVariant variant, Node content, Action? onClick, string? accessibleName,
        bool enabled, MaterialPolygon? shape = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        bool clickable = onClick is not null;
        if (clickable)
        {
            ArgumentNullException.ThrowIfNull(accessibleName);
            if (accessibleName.Length == 0)
                throw new ArgumentException("The accessible name must not be empty.", nameof(accessibleName));
        }

        var card = new MaterialCardNode(variant, content).Shape(shape);
        Node visual = card.Style(MaterialCardStyles.Get(variant, clickable));
        if (!clickable)
            return visual;

        // A clickable card takes the package's shared ripple for its press, hover and focus feedback instead of painting
        // its own: the ripple's layers draw over the content without joining hit testing, so a nested control inside the
        // card keeps its clicks. The container, its disabled composites and the elevation transitions stay with the card,
        // and the card follows the drawn surface's interaction so hover and press reach its style.
        var ripple = new MaterialRipple(MaterialColors.OnSurface, MaterialCorners.Medium)
        {
            ContentColorSource = static () => MaterialColors.OnSurface,
            /* A shaped card's indication follows the card's outline rather than its box. */
            Polygon = shape is null ? null : () => card.PolygonShape,
        };
        Node surface = ripple.Wrap(visual);
        card.InteractionStateFrom(surface);
        return surface.Clickable(onClick!).AccessibleName(accessibleName!).Enabled(enabled);
    }
}

internal enum MaterialCardVariant : byte
{
    Elevated,
    Filled,
    Outlined,
}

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

    public MaterialCardNode(MaterialCardVariant variant, Node content)
    {
        _variant = variant;
        _content = Column(content).Style(MaterialCardStyles.Content);
        AddChild(_content);
    }

    /// <summary>The polygon the card is drawn as, or <see langword="null"/> for a rounded rectangle.</summary>
    public MaterialPolygon? PolygonShape => _shape;

    /// <summary>
    /// Draws the card as a polygon from the shape family instead of a rounded rectangle. Its indication follows the polygon;
    /// see <see cref="MaterialSurfaceNode.Shape"/> for what waits on Fuju (eimsound/Fuju#2).
    /// </summary>
    public MaterialCardNode Shape(MaterialPolygon? shape)
    {
        _shape = shape;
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

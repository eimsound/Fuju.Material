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
        if (shape is not null)
            card.CastShadow(clickable);
        Node visual = card.Style(MaterialCardStyles.Get(variant, clickable, shaped: shape is not null));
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
        card.FollowState(surface);
        return surface.Clickable(onClick!).AccessibleName(accessibleName!).Enabled(enabled);
    }
}


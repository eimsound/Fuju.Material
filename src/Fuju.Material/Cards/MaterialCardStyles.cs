// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Animation;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.Material.MaterialStyle;

namespace Fuju.Material;

/// <summary>The shared Material 3 Expressive card styles.</summary>
internal static class MaterialCardStyles
{
    // Source: androidx/compose/material3/tokens/{ElevatedCardTokens,FilledCardTokens,OutlinedCardTokens}.kt at
    // https://github.com/androidx/androidx/tree/919e948eaa351c590e7e6fc89d4014fad7a6e78c/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens
    // ShapeKeyTokens.CornerMedium is 12 dp.
    private static readonly Style?[] s_passive = new Style?[3];
    private static readonly Style?[] s_clickable = new Style?[3];
    private static readonly Style?[] s_shaped = new Style?[2];
    private static Style? s_content;

    // Source: the levels are ElevatedCardTokens Level1 and Level2 at the pinned revision above. Ours: Fuju's shadow
    // primitive uses two soft layers to approximate the platform shadow at those sourced elevations.
    private static readonly Elevation Level1 = new(
        new Shadow(0, 2, new Color(0, 0, 0, 0.30f)), // Ours: the shadow's ambient opacity.
        new Shadow(1, 3, new Color(0, 0, 0, 0.15f))); // Ours: the shadow's directional opacity.
    private static readonly Elevation Level2 = new(
        new Shadow(0, 2, new Color(0, 0, 0, 0.30f)), // Ours: the shadow's ambient opacity.
        new Shadow(2, 6, new Color(0, 0, 0, 0.15f))); // Ours: the shadow's directional opacity.
    private static readonly Elevation NoElevation = default;

    // Source: androidx.compose.material3 1.5.0, internal/Elevation.kt: 120 ms incoming FastOutSlowIn, 150 ms outgoing.
    // Ours: leaving hover runs on the 150 ms too, where HoveredOutgoingSpec is 120 ms: a Fuju style picks its transition
    // by the state entered, and the resting state is entered from hover and from press alike.
    private static readonly Motion ElevationIn = Motion.Milliseconds(120, MaterialMotion.Legacy); // Source: internal/Elevation.kt, DefaultIncomingSpec.
    private static readonly Motion ElevationOut = Motion.Milliseconds(150, Easing.CubicBezier(0.40f, 0, 0.60f, 1)); // Source: internal/Elevation.kt, DefaultOutgoingSpec.

    private static readonly Motion ElevationSnap = Motion.Milliseconds(0, Easing.Linear); // Source: Card.kt, animatable.snapTo(target) for a disabled card.

    /// <summary>Applies the disabled content alpha within the card while leaving its container fully opaque.</summary>
    internal static Style Content => s_content ??= Freeze(new Style()
        .Disabled(static s => s.Opacity(0.38f))); // Source: CardDefaults.cardColors, disabledContentColor.

    /// <summary>The card's style: its corner and, for a card drawn as a rounded rectangle, its shadow in each state.</summary>
    /// <param name="variant">The card treatment.</param>
    /// <param name="clickable">Whether the card answers hover and press.</param>
    /// <param name="shaped">
    /// Whether the card is drawn as a polygon, whose shadow the card casts itself (<see cref="ElevationsFor"/>), so the
    /// style casts none.
    /// </param>
    internal static Style Get(MaterialCardVariant variant, bool clickable, bool shaped = false)
    {
        if (shaped)
            return s_shaped[clickable ? 1 : 0] ??= Freeze(BaseStyle());
        int index = (int)variant;
        Style?[] styles = clickable ? s_clickable : s_passive;
        return styles[index] ??= Build(variant, clickable);
    }

    /// <summary>
    /// The elevation of a card in each state: CardDefaults.cardElevation, elevatedCardElevation and outlinedCardElevation,
    /// whose hovered, focused and pressed levels default to the resting one for an outlined card. A card that is not
    /// clickable keeps its resting level, as Card.kt's non-interactive overload does.
    /// </summary>
    internal static MaterialShapeElevations ElevationsFor(MaterialCardVariant variant, bool clickable)
    {
        Elevation rest = variant == MaterialCardVariant.Elevated ? Level1 : NoElevation;
        if (!clickable)
            return MaterialShapeElevations.Fixed(rest);
        Elevation hover = variant switch
        {
            MaterialCardVariant.Elevated => Level2, // Source: ElevatedCardTokens.HoverContainerElevation.
            MaterialCardVariant.Filled => Level1, // Source: FilledCardTokens.HoverContainerElevation.
            _ => NoElevation, // Source: outlinedCardElevation's hoveredElevation defaults to defaultElevation.
        };
        // Source: the tokens' FocusContainerElevation, PressedContainerElevation and DisabledContainerElevation are the
        // resting level for each variant: Level1 for an elevated card, Level0 for the others.
        return new MaterialShapeElevations(rest, hover, rest, rest, rest);
    }

    private static Style BaseStyle() => new Style()
        .Background(Color.Transparent)
        .Foreground(MaterialColors.OnSurface)
        .CornerRadius(MaterialCorners.Medium);

    private static Style Build(MaterialCardVariant variant, bool clickable)
    {
        MaterialShapeElevations levels = ElevationsFor(variant, clickable);
        var style = BaseStyle().Shadow(levels.Rest);

        if (clickable)
        {
            // Source: Card.kt CardElevation.animateElevation: "No transition when moving to a disabled state", snapTo.
            style.Disabled(s => s.Shadow(levels.Disabled).Transition(StyleProperties.Shadow, ElevationSnap))
                .Transition(StyleProperties.Shadow, ElevationOut)
                .Hover(s => s.Shadow(levels.Hovered).Transition(StyleProperties.Shadow, ElevationIn))
                .Pressed(s => s.Shadow(levels.Pressed).Transition(StyleProperties.Shadow, ElevationIn));
        }

        return style;
    }

}

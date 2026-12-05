// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Animation;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The shared Material 3 Expressive card styles.</summary>
internal static class MaterialCardStyles
{
    // Source: androidx/compose/material3/tokens/{ElevatedCardTokens,FilledCardTokens,OutlinedCardTokens}.kt at
    // https://github.com/androidx/androidx/tree/919e948eaa351c590e7e6fc89d4014fad7a6e78c/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens
    // ShapeKeyTokens.CornerMedium is 12 dp.
    private static readonly Style?[] s_passive = new Style?[3];
    private static readonly Style?[] s_clickable = new Style?[3];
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
    private static readonly Motion ElevationIn = Motion.Milliseconds(120, MaterialMotion.Legacy); // Source: internal/Elevation.kt, DefaultIncomingSpec.
    private static readonly Motion ElevationOut = Motion.Milliseconds(150, Easing.CubicBezier(0.40f, 0, 0.60f, 1)); // Source: internal/Elevation.kt, DefaultOutgoingSpec.

    /// <summary>Applies the disabled content alpha within the card while leaving its container fully opaque.</summary>
    public static Style Content => s_content ??= Freeze(new Style()
        .Disabled(static s => s.Opacity(0.38f))); // Source: CardDefaults.cardColors, disabledContentColor.

    public static Style Get(MaterialCardVariant variant, bool clickable)
    {
        int index = (int)variant;
        Style?[] styles = clickable ? s_clickable : s_passive;
        return styles[index] ??= Build(variant, clickable);
    }

    private static Style Build(MaterialCardVariant variant, bool clickable)
    {
        float elevation = variant == MaterialCardVariant.Elevated ? 1 : 0;
        var style = new Style()
            .Background(Color.Transparent)
            .Foreground(MaterialColors.OnSurface)
            .CornerRadius(MaterialCorners.Medium)
            .Shadow(elevation > 0 ? Level1 : NoElevation);

        if (clickable)
        {
            Elevation hover = variant == MaterialCardVariant.Elevated ? Level2 : Level1;
            style.Disabled(s => s.Shadow(NoElevation))
                .Transition(StyleProperties.Shadow, ElevationOut)
                .Hover(s => s.Shadow(hover).Transition(StyleProperties.Shadow, ElevationIn))
                .Pressed(s => s.Shadow(elevation > 0 ? Level1 : NoElevation).Transition(StyleProperties.Shadow, ElevationIn));
        }

        return style;
    }

    private static Style Freeze(Style style)
    {
        style.Freeze();
        return style;
    }
}

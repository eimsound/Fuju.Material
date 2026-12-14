// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// The Material 3 elevation levels as theme tokens, in logical pixels (0, 1, 3, 6, 8 and 12), and the shadow each level
/// casts.
/// </summary>
/// <remarks>
/// <para>
/// The values are androidx.compose.material3 1.5.0's <c>ElevationTokens.kt</c>. In Compose a level is a length that a
/// component hands to the platform's shadow; here it is a <see cref="MetricToken"/>, so it is themeable and can be read
/// where a tonal elevation is decided.
/// </para>
/// <para>
/// Fuju has no platform shadow to hand a length to, so <see cref="ShadowFor"/> is the one place where a length becomes
/// the two blurred shadows Fuju draws, and <see cref="Level1Shadow"/> to <see cref="Level5Shadow"/> are its values at
/// the five levels. Every control of the package that casts a shadow takes it from here, at the level Compose's source
/// gives the control in each state, so two controls at one level cast the same shadow. The shadows are the same in a
/// light and a dark theme, as the length Compose passes is.
/// </para>
/// </remarks>
public static class MaterialElevation
{
    // Source: androidx.compose.material3 1.5.0, tokens/ElevationTokens.kt (MaterialTokens.md, "Elevation").

    /// <summary>Level 0: 0. Filled and outlined buttons at rest.</summary>
    public static readonly MetricToken Level0 = MetricToken.Define(0);

    /// <summary>Level 1: 1.</summary>
    public static readonly MetricToken Level1 = MetricToken.Define(1);

    /// <summary>Level 2: 3.</summary>
    public static readonly MetricToken Level2 = MetricToken.Define(3);

    /// <summary>Level 3: 6.</summary>
    public static readonly MetricToken Level3 = MetricToken.Define(6);

    /// <summary>Level 4: 8.</summary>
    public static readonly MetricToken Level4 = MetricToken.Define(8);

    /// <summary>Level 5: 12.</summary>
    public static readonly MetricToken Level5 = MetricToken.Define(12);

    // Ours: Compose hands the elevation to the platform's shadow (Surface.kt, graphicsLayer(shadowElevation)); Fuju draws
    // two blurred copies of the shape. The pair below stands for an elevation of `e` logical
    // pixels: an ambient shadow of 30 % black that is not moved and is blurred by max(2, 1 + e / 3), and a directional
    // one of 15 % black moved down by (e + 1) / 2 and blurred by 1.5 (e + 1). Both grow with the elevation, so a higher
    // level is always the deeper shadow; at 1 and 3 they are the shadows the package's elevated buttons and cards have
    // always cast. Raster parity with a capture of Android's shadow is not claimed.
    private const float AmbientOpacity = 0.30f;
    private const float DirectionalOpacity = 0.15f;

    /// <summary>The shadow that stands for an elevation of <paramref name="elevation"/> logical pixels; none at zero or below.</summary>
    /// <param name="elevation">The elevation, as Compose's <c>shadowElevation</c> gives it in dp.</param>
    public static Elevation ShadowFor(float elevation)
    {
        if (!(elevation > 0))
            return default;
        return new Elevation(
            new Shadow(0, MathF.Max(2, 1 + (elevation / 3)), new Color(0, 0, 0, AmbientOpacity)),
            new Shadow((elevation + 1) / 2, 1.5f * (elevation + 1), new Color(0, 0, 0, DirectionalOpacity)));
    }

    /// <summary>The shadow of level 1 (1).</summary>
    public static readonly Elevation Level1Shadow = ShadowFor(1); // Source: ElevationTokens.Level1.

    /// <summary>The shadow of level 2 (3).</summary>
    public static readonly Elevation Level2Shadow = ShadowFor(3); // Source: ElevationTokens.Level2.

    /// <summary>The shadow of level 3 (6).</summary>
    public static readonly Elevation Level3Shadow = ShadowFor(6); // Source: ElevationTokens.Level3.

    /// <summary>The shadow of level 4 (8).</summary>
    public static readonly Elevation Level4Shadow = ShadowFor(8); // Source: ElevationTokens.Level4.

    /// <summary>The shadow of level 5 (12).</summary>
    public static readonly Elevation Level5Shadow = ShadowFor(12); // Source: ElevationTokens.Level5.

    // Ours: a surface in a window of its own (a menu, a dialog, a rich tooltip, a standard sheet's panel) takes its
    // shadow as a theme token, so that a high-contrast theme, which draws outlines and no shadows, casts none.
    internal static readonly ElevationToken Level1Popup = ElevationToken.Define(Level1Shadow, Level1Shadow, default);
    internal static readonly ElevationToken Level2Popup = ElevationToken.Define(Level2Shadow, Level2Shadow, default);
    internal static readonly ElevationToken Level3Popup = ElevationToken.Define(Level3Shadow, Level3Shadow, default);
}

// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Animation;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// The six springs of a Material motion scheme: MotionScheme.kt's <c>standard()</c> and <c>expressive()</c>. A theme takes
/// one with <see cref="ApplyTo(Theme)"/>, and the controls under it move on its springs.
/// </summary>
/// <remarks>
/// Source: MotionScheme.kt, StandardMotionSchemeImpl and ExpressiveMotionSchemeImpl, from tokens/StandardMotionTokens.kt
/// and tokens/ExpressiveMotionTokens.kt. Spatial springs move a shape or bounds; effects springs change a colour or an
/// alpha. The controls move on <see cref="Expressive"/> unless their theme sets another scheme, as under
/// MaterialExpressiveTheme; <c>MaterialTheme(motionScheme = MotionScheme.standard())</c> is
/// <c>MaterialMotionScheme.Standard.ApplyTo(theme)</c>.
/// </remarks>
public sealed class MaterialMotionScheme
{
    /// <summary>The standard scheme, MaterialTheme's default: springs that barely overshoot.</summary>
    public static readonly MaterialMotionScheme Standard = new(
        new Spring(700, 0.9f), new Spring(1400, 0.9f), new Spring(300, 0.9f),
        new Spring(1600, 1), new Spring(3800, 1), new Spring(800, 1));

    /// <summary>The expressive scheme, MaterialExpressiveTheme's and the controls': <see cref="MaterialMotion"/>'s springs.</summary>
    public static readonly MaterialMotionScheme Expressive = new(
        MaterialMotion.SpatialDefault, MaterialMotion.SpatialFast, MaterialMotion.SpatialSlow,
        MaterialMotion.EffectsDefault, MaterialMotion.EffectsFast, MaterialMotion.EffectsSlow);

    private MaterialMotionScheme(Spring defaultSpatial, Spring fastSpatial, Spring slowSpatial, Spring defaultEffects,
        Spring fastEffects, Spring slowEffects)
    {
        DefaultSpatial = defaultSpatial;
        FastSpatial = fastSpatial;
        SlowSpatial = slowSpatial;
        DefaultEffects = defaultEffects;
        FastEffects = fastEffects;
        SlowEffects = slowEffects;
    }

    /// <summary>Sets the six <see cref="MaterialMotionTokens"/> to this scheme's springs.</summary>
    /// <param name="builder">The theme being built.</param>
    public ThemeBuilder Set(ThemeBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder
            .Set(MaterialMotionTokens.SpatialDefault, DefaultSpatial)
            .Set(MaterialMotionTokens.SpatialFast, FastSpatial)
            .Set(MaterialMotionTokens.SpatialSlow, SlowSpatial)
            .Set(MaterialMotionTokens.EffectsDefault, DefaultEffects)
            .Set(MaterialMotionTokens.EffectsFast, FastEffects)
            .Set(MaterialMotionTokens.EffectsSlow, SlowEffects);
    }

    /// <summary>A copy of <paramref name="theme"/> whose controls move on this scheme.</summary>
    /// <param name="theme">The theme to change, such as <see cref="MaterialTheme.Light"/>.</param>
    public Theme ApplyTo(Theme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return theme.With(b => Set(b));
    }

    /// <summary>The default spatial spring: <c>defaultSpatialSpec()</c>.</summary>
    public Spring DefaultSpatial { get; }

    /// <summary>The fast spatial spring: <c>fastSpatialSpec()</c>.</summary>
    public Spring FastSpatial { get; }

    /// <summary>The slow spatial spring: <c>slowSpatialSpec()</c>.</summary>
    public Spring SlowSpatial { get; }

    /// <summary>The default effects spring: <c>defaultEffectsSpec()</c>.</summary>
    public Spring DefaultEffects { get; }

    /// <summary>The fast effects spring: <c>fastEffectsSpec()</c>.</summary>
    public Spring FastEffects { get; }

    /// <summary>The slow effects spring: <c>slowEffectsSpec()</c>.</summary>
    public Spring SlowEffects { get; }
}

// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Animation;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// The six springs of the motion scheme in effect, as theme tokens: what the controls move on, and what
/// <c>.Transition</c>, <c>.Enter</c> and <c>.Exit</c> read from the theme.
/// </summary>
/// <remarks>
/// Source: MotionScheme.kt and MotionSchemeKeyTokens.kt: a control asks <c>MaterialTheme.motionScheme</c> for one of these
/// six. Each defaults to the Expressive scheme, MaterialExpressiveTheme's. A theme or a subtree takes another scheme with
/// <see cref="MaterialMotionScheme.ApplyTo(Theme)"/>, or replaces one spring with <c>ThemeBuilder.Set</c>.
/// </remarks>
public static class MaterialMotionTokens
{
    /// <summary>The default spatial spring: <c>MotionSchemeKeyTokens.DefaultSpatial</c>.</summary>
    public static readonly ThemeToken<Spring> SpatialDefault = new(MaterialMotion.SpatialDefault);

    /// <summary>The fast spatial spring: <c>MotionSchemeKeyTokens.FastSpatial</c>.</summary>
    public static readonly ThemeToken<Spring> SpatialFast = new(MaterialMotion.SpatialFast);

    /// <summary>The slow spatial spring: <c>MotionSchemeKeyTokens.SlowSpatial</c>.</summary>
    public static readonly ThemeToken<Spring> SpatialSlow = new(MaterialMotion.SpatialSlow);

    /// <summary>The default effects spring: <c>MotionSchemeKeyTokens.DefaultEffects</c>.</summary>
    public static readonly ThemeToken<Spring> EffectsDefault = new(MaterialMotion.EffectsDefault);

    /// <summary>The fast effects spring: <c>MotionSchemeKeyTokens.FastEffects</c>.</summary>
    public static readonly ThemeToken<Spring> EffectsFast = new(MaterialMotion.EffectsFast);

    /// <summary>The slow effects spring: <c>MotionSchemeKeyTokens.SlowEffects</c>.</summary>
    public static readonly ThemeToken<Spring> EffectsSlow = new(MaterialMotion.EffectsSlow);

    /// <summary>
    /// The spring a token has where a node is: in its subtree's theme, or for an overlay its origin's. Without a node, the
    /// application's light theme's, as a node outside a window has.
    /// </summary>
    internal static Spring At(this ThemeToken<Spring> token, Node? node) =>
        (node?.EffectiveTheme ?? AppTheme.Light).Get(token);
}

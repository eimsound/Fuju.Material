// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Animation;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// The Material 3 Expressive motion values: the spatial and effects springs, the duration tokens and the easing
/// curves, ready for <c>Animated&lt;T&gt;.AnimateTo</c>, <c>Transition</c> and a control's own motion. The controls read
/// the springs through <see cref="MaterialMotionTokens"/>, so that a theme's motion scheme reaches them.
/// </summary>
/// <remarks>
/// <para>
/// The springs are androidx.compose.material3 1.5.0's <c>ExpressiveMotionTokens.kt</c> and map directly to
/// <see cref="Spring"/>, which has the same stiffness and damping ratio over a unit mass. Spatial springs move a
/// shape; effects springs change a colour, an alpha or a scale. The durations are <c>MotionTokens.kt</c>'s short,
/// medium, long and extra-long steps; the curves are its standard, emphasized and legacy cubic Béziers.
/// </para>
/// <para>
/// There is no one-to-one pairing of a duration with a curve in the design, so they are values rather than theme
/// tokens: a control writes <c>Motion.Milliseconds(300, MaterialMotion.Emphasized)</c> when it needs a timed change and
/// takes a spring when the change should be interruptible. A theme cannot restyle these today; a control's own
/// <see cref="MotionToken"/> can.
/// </para>
/// </remarks>
public static class MaterialMotion
{
    // Source: androidx.compose.material3 1.5.0, tokens/MotionTokens.kt and tokens/ExpressiveMotionTokens.kt
    // (MaterialTokens.md, "Motion"). The helpers keep the source next to the values.
    private static TimeSpan Ms(double milliseconds) => TimeSpan.FromMilliseconds(milliseconds);
    private static Easing Bezier(float x1, float y1, float x2, float y2) => Easing.CubicBezier(x1, y1, x2, y2);

    // Source: androidx.compose.material3 1.5.0, tokens/ExpressiveMotionTokens.kt, which is what MotionScheme.expressive()
    // returns and MaterialExpressiveTheme defaults to, and tokens/MotionTokens.kt (MaterialTokens.md, "Motion"). None of
    // these is a tokens/StandardMotionTokens.kt value: MotionScheme.standard(), MaterialTheme's default, is
    // MaterialMotionScheme.Standard.

    /// <summary>The default spatial spring: stiffness 380, damping ratio 0.8. It may overshoot slightly.</summary>
    public static readonly Spring SpatialDefault = new(380, 0.8f);

    /// <summary>The fast spatial spring: stiffness 800, damping ratio 0.6.</summary>
    public static readonly Spring SpatialFast = new(800, 0.6f);

    /// <summary>The slow spatial spring: stiffness 200, damping ratio 0.8.</summary>
    public static readonly Spring SpatialSlow = new(200, 0.8f);

    /// <summary>The default effects spring: stiffness 1600, damping ratio 1.</summary>
    public static readonly Spring EffectsDefault = new(1600, 1);

    /// <summary>The fast effects spring: stiffness 3800, damping ratio 1.</summary>
    public static readonly Spring EffectsFast = new(3800, 1);

    /// <summary>The slow effects spring: stiffness 800, damping ratio 1.</summary>
    public static readonly Spring EffectsSlow = new(800, 1);

    /// <summary>Short 1: 50 ms.</summary>
    public static readonly TimeSpan Short1 = Ms(50);

    /// <summary>Short 2: 100 ms.</summary>
    public static readonly TimeSpan Short2 = Ms(100);

    /// <summary>Short 3: 150 ms.</summary>
    public static readonly TimeSpan Short3 = Ms(150);

    /// <summary>Short 4: 200 ms.</summary>
    public static readonly TimeSpan Short4 = Ms(200);

    /// <summary>Medium 1: 250 ms.</summary>
    public static readonly TimeSpan Medium1 = Ms(250);

    /// <summary>Medium 2: 300 ms.</summary>
    public static readonly TimeSpan Medium2 = Ms(300);

    /// <summary>Medium 3: 350 ms.</summary>
    public static readonly TimeSpan Medium3 = Ms(350);

    /// <summary>Medium 4: 400 ms.</summary>
    public static readonly TimeSpan Medium4 = Ms(400);

    /// <summary>Long 1: 450 ms.</summary>
    public static readonly TimeSpan Long1 = Ms(450);

    /// <summary>Long 2: 500 ms.</summary>
    public static readonly TimeSpan Long2 = Ms(500);

    /// <summary>Long 3: 550 ms.</summary>
    public static readonly TimeSpan Long3 = Ms(550);

    /// <summary>Long 4: 600 ms.</summary>
    public static readonly TimeSpan Long4 = Ms(600);

    /// <summary>Extra long 1: 700 ms.</summary>
    public static readonly TimeSpan ExtraLong1 = Ms(700);

    /// <summary>Extra long 2: 800 ms.</summary>
    public static readonly TimeSpan ExtraLong2 = Ms(800);

    /// <summary>Extra long 3: 900 ms.</summary>
    public static readonly TimeSpan ExtraLong3 = Ms(900);

    /// <summary>Extra long 4: 1000 ms.</summary>
    public static readonly TimeSpan ExtraLong4 = Ms(1000);

    /// <summary>The standard curve, <c>cubic-bezier(0.2, 0, 0, 1)</c>: changes that stay in place.</summary>
    public static readonly Easing Standard = Bezier(0.2f, 0f, 0f, 1f);

    /// <summary>The standard accelerate curve, <c>cubic-bezier(0.3, 0, 1, 1)</c>: leaving the screen.</summary>
    public static readonly Easing StandardAccelerate = Bezier(0.3f, 0f, 1f, 1f);

    /// <summary>The standard decelerate curve, <c>cubic-bezier(0, 0, 0, 1)</c>: entering the screen.</summary>
    public static readonly Easing StandardDecelerate = Bezier(0f, 0f, 0f, 1f);

    /// <summary>The emphasized curve, <c>cubic-bezier(0.2, 0, 0, 1)</c>: a change that should be noticed.</summary>
    public static readonly Easing Emphasized = Bezier(0.2f, 0f, 0f, 1f);

    /// <summary>The emphasized accelerate curve, <c>cubic-bezier(0.3, 0, 0.8, 0.15)</c>.</summary>
    public static readonly Easing EmphasizedAccelerate = Bezier(0.3f, 0f, 0.8f, 0.15f);

    /// <summary>The emphasized decelerate curve, <c>cubic-bezier(0.05, 0.7, 0.1, 1)</c>.</summary>
    public static readonly Easing EmphasizedDecelerate = Bezier(0.05f, 0.7f, 0.1f, 1f);

    /// <summary>The legacy curve, <c>cubic-bezier(0.4, 0, 0.2, 1)</c>: Compose's <c>FastOutSlowInEasing</c>, which the ripple radius uses.</summary>
    public static readonly Easing Legacy = Bezier(0.4f, 0f, 0.2f, 1f);

    /// <summary>The legacy accelerate curve, <c>cubic-bezier(0.4, 0, 1, 1)</c>.</summary>
    public static readonly Easing LegacyAccelerate = Bezier(0.4f, 0f, 1f, 1f);

    /// <summary>The legacy decelerate curve, <c>cubic-bezier(0, 0, 0.2, 1)</c>.</summary>
    public static readonly Easing LegacyDecelerate = Bezier(0f, 0f, 0.2f, 1f);

    /// <summary>The linear curve, <c>cubic-bezier(0, 0, 1, 1)</c>.</summary>
    public static readonly Easing Linear = Bezier(0f, 0f, 1f, 1f);
}

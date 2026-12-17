// Adapted from FlingCalculator.kt and SplineBasedDecay.kt, Copyright 2020 The Android Open Source Project,
// licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).
using System.Numerics;
using Fuju.Animation;

namespace Fuju.Material;

internal static class MaterialFling
{
    // Source: SplineBasedDecay.kt, computeSplineInfo. Ours: evaluate the same cubic directly
    // with Fuju's easing instead of interpolating between a hundred tabulated samples.
    private const float Inflection = .35f;
    // Source: SplineBasedDecay.kt, P1, StartTension, P2 and EndTension.
    private static readonly Easing Spline = Easing.CubicBezier(.5f * Inflection, .5f, Inflection, 1);
    private static readonly double DecelerationRate = Math.Log(.78) / Math.Log(.9);

    // Source: SnapFlingBehavior.kt, MinFlingVelocityDp. PagerSnapLayoutInfoProvider.kt
    // uses it to distinguish a positional snap from a directional one.
    internal const float PagerVelocity = 400;

    // Source: AnchoredDraggable.kt, AnchoredDraggableMinFlingVelocity, also used by
    // SheetDefaults.kt, BottomSheetDefaults.VelocityThreshold.
    internal const float AnchorVelocity = 125;

    /// <summary>Starts a spline in logical pixels, returning the distance it would travel unobstructed.</summary>
    internal static float Start(ref Track track, float from, float velocity)
    {
        // Source: FlingCalculator.kt, flingInfo and computeDeceleration. Android's
        // SplineBasedFloatDecayAnimationSpec uses ViewConfiguration.java's SCROLL_FRICTION.
        // Both speed and distance here are in logical pixels, so density cancels out.
        const float friction = 9.80665f * 39.37f * 160 * .84f * .015f;
        double seconds = Math.Pow(Inflection * Math.Abs(velocity) / friction, 1 / (DecelerationRate - 1));
        if (!(seconds > 0 && seconds < TimeSpan.MaxValue.TotalSeconds))
            return 0;
        float distance = (float)(Inflection * velocity * seconds);
        var duration = TimeSpan.FromMilliseconds((long)(seconds * 1000));
        track.StartTween(new Vector4(from, 0, 0, 0), new Vector4(from + distance, 0, 0, 0),
            new Motion(duration, Spline));
        return distance;
    }
}

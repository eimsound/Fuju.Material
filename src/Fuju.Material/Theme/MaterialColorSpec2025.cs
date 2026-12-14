// A C# port of material-color-utilities (https://github.com/material-foundation/material-color-utilities) at commit
// dd62982dfdefdfc9232ce8d76e122fb1c6d188ae: java/dynamiccolor/ColorSpec2025.java. Copyright 2025 Google LLC, licensed
// under the Apache License, Version 2.0 (http://www.apache.org/licenses/LICENSE-2.0). This file is a modified
// translation of that source, not the original: only the Platform.PHONE branches of the EXPRESSIVE and TONAL_SPOT
// variants are kept, and the builder calls are constructor arguments.

namespace Fuju.Material;

/// <summary>The SPEC_2025 role definitions for the phone platform, as the Expressive and TonalSpot variants take them.</summary>
internal sealed class MaterialColorSpec2025
{
    // Source: java/dynamiccolor/ColorSpec2025.java, ColorSpec2025: each role function below is the method of the same
    // name there (background, onBackground, surface, ... onTertiaryFixedVariant) with Platform.PHONE taken and the
    // variant read from the scheme; tMaxC, tMinC, findBestToneForChroma and getContrastCurve are its helpers.
    private static readonly MaterialColorSpec2025 Spec = new();

    private static MaterialContrastCurve Curve(double defaultContrast) => defaultContrast switch
    {
        1.5 => new(1.5, 1.5, 3, 5.5),
        3 => new(3, 3, 4.5, 7),
        4.5 => new(4.5, 4.5, 7, 11),
        6 => new(6, 6, 7, 11),
        7 => new(7, 7, 11, 21),
        9 => new(9, 9, 11, 21),
        11 => new(11, 11, 21, 21),
        21 => new(21, 21, 21, 21),
        _ => new(defaultContrast, defaultContrast, 7, 21),
    };

    /// <summary>The chroma multiplier a TonalSpot scheme uses, where an Expressive one branches on the hue.</summary>
    private static double Tonal(MaterialDynamicScheme scheme, double tonalSpot, double expressive) =>
        scheme.Variant == MaterialDynamicVariant.TonalSpot ? tonalSpot : expressive;

    internal MaterialDynamicColor Background() => Surface().WithName("background");

    internal MaterialDynamicColor OnBackground() => OnSurface().WithName("on_background");

    internal MaterialDynamicColor Surface() =>
        new("surface", s => s.Neutral, s => s.IsDark ? 4 : MaterialHct.IsYellow(s.Neutral.Hue) ? 99 : 98, true);

    internal MaterialDynamicColor SurfaceDim() =>
        new("surface_dim", s => s.Neutral, s => s.IsDark ? 4 : MaterialHct.IsYellow(s.Neutral.Hue) ? 90 : 87, true,
            s => s.IsDark ? 1 : Tonal(s, 1.7, MaterialHct.IsYellow(s.Neutral.Hue) ? 2.7 : 1.75));

    internal MaterialDynamicColor SurfaceBright() =>
        new("surface_bright", s => s.Neutral, s => s.IsDark ? 18 : MaterialHct.IsYellow(s.Neutral.Hue) ? 99 : 98, true,
            s => s.IsDark ? Tonal(s, 1.7, MaterialHct.IsYellow(s.Neutral.Hue) ? 2.7 : 1.75) : 1);

    internal MaterialDynamicColor SurfaceContainerLowest() =>
        new("surface_container_lowest", s => s.Neutral, s => s.IsDark ? 0 : 100, true);

    internal MaterialDynamicColor SurfaceContainerLow() =>
        new("surface_container_low", s => s.Neutral, s => s.IsDark ? 6 : MaterialHct.IsYellow(s.Neutral.Hue) ? 98 : 96, true,
            s => Tonal(s, 1.25, MaterialHct.IsYellow(s.Neutral.Hue) ? 1.3 : 1.15));

    internal MaterialDynamicColor SurfaceContainer() =>
        new("surface_container", s => s.Neutral, s => s.IsDark ? 9 : MaterialHct.IsYellow(s.Neutral.Hue) ? 96 : 94, true,
            s => Tonal(s, 1.4, MaterialHct.IsYellow(s.Neutral.Hue) ? 1.6 : 1.3));

    internal MaterialDynamicColor SurfaceContainerHigh() =>
        new("surface_container_high", s => s.Neutral, s => s.IsDark ? 12 : MaterialHct.IsYellow(s.Neutral.Hue) ? 94 : 92, true,
            s => Tonal(s, 1.5, MaterialHct.IsYellow(s.Neutral.Hue) ? 1.95 : 1.45));

    internal MaterialDynamicColor SurfaceContainerHighest() =>
        new("surface_container_highest", s => s.Neutral, s => s.IsDark ? 15 : MaterialHct.IsYellow(s.Neutral.Hue) ? 92 : 90, true,
            s => Tonal(s, 1.7, MaterialHct.IsYellow(s.Neutral.Hue) ? 2.3 : 1.6));

    internal MaterialDynamicColor OnSurface() =>
        new("on_surface", s => s.Neutral, null, false,
            s => Tonal(s, 1.7, MaterialHct.IsYellow(s.Neutral.Hue) ? (s.IsDark ? 3 : 2.3) : 1.6),
            s => s.IsDark ? SurfaceBright() : SurfaceDim(),
            null, s => s.IsDark ? Curve(11) : Curve(9));

    internal MaterialDynamicColor SurfaceVariant() => SurfaceContainerHighest().WithName("surface_variant");

    internal MaterialDynamicColor OnSurfaceVariant() =>
        new("on_surface_variant", s => s.Neutral, null, false,
            s => Tonal(s, 1.7, MaterialHct.IsYellow(s.Neutral.Hue) ? (s.IsDark ? 3 : 2.3) : 1.6),
            s => s.IsDark ? SurfaceBright() : SurfaceDim(),
            null, s => s.IsDark ? Curve(6) : Curve(4.5));

    internal MaterialDynamicColor InverseSurface() =>
        new("inverse_surface", s => s.Neutral, s => s.IsDark ? 98 : 4, true);

    internal MaterialDynamicColor InverseOnSurface() =>
        new("inverse_on_surface", s => s.Neutral, null, false, null,
            _ => InverseSurface(), null, _ => Curve(7));

    internal MaterialDynamicColor Outline() =>
        new("outline", s => s.Neutral, null, false,
            s => Tonal(s, 1.7, MaterialHct.IsYellow(s.Neutral.Hue) ? (s.IsDark ? 3 : 2.3) : 1.6),
            s => s.IsDark ? SurfaceBright() : SurfaceDim(), null, _ => Curve(3));

    internal MaterialDynamicColor OutlineVariant() =>
        new("outline_variant", s => s.Neutral, null, false,
            s => Tonal(s, 1.7, MaterialHct.IsYellow(s.Neutral.Hue) ? (s.IsDark ? 3 : 2.3) : 1.6),
            s => s.IsDark ? SurfaceBright() : SurfaceDim(), null, _ => Curve(1.5));

    internal MaterialDynamicColor SurfaceTint() => Primary().WithName("surface_tint");

    internal MaterialDynamicColor Scrim() => new("scrim", s => s.Neutral, _ => 0.0);

    internal MaterialDynamicColor Primary() =>
        new("primary", s => s.Primary,
            s => s.Variant == MaterialDynamicVariant.TonalSpot
                ? s.IsDark ? 80 : TMaxC(s.Primary)
                : TMaxC(s.Primary, 0, s.IsDark
                ? MaterialHct.IsCyan(s.Primary.Hue) ? 88 : 98
                : MaterialHct.IsYellow(s.Primary.Hue) ? 25 : 98),
            true, null,
            s => s.IsDark ? SurfaceBright() : SurfaceDim(),
            null, _ => Curve(4.5),
            _ => new MaterialToneDeltaPair(
                Spec.PrimaryContainer(), Spec.Primary(), 5, MaterialTonePolarity.RelativeLighter, MaterialDeltaConstraint.Farther));

    internal MaterialDynamicColor OnPrimary() =>
        new("on_primary", s => s.Primary, null, false, null, _ => Primary(), null, _ => Curve(6));

    internal MaterialDynamicColor PrimaryContainer() =>
        new("primary_container", s => s.Primary,
            s => s.Variant == MaterialDynamicVariant.TonalSpot
                ? s.IsDark ? TMinC(s.Primary, 35, 93) : TMaxC(s.Primary, 0, 90)
                : s.IsDark
                    ? TMinC(s.Primary, 30, 93)
                    : TMaxC(s.Primary, 78, MaterialHct.IsCyan(s.Primary.Hue) ? 88 : 90),
            true, null,
            s => s.IsDark ? SurfaceBright() : SurfaceDim(),
            null,
            s => s.ContrastLevel > 0 ? Curve(1.5) : null);

    internal MaterialDynamicColor OnPrimaryContainer() =>
        new("on_primary_container", s => s.Primary, null, false, null, _ => PrimaryContainer(), null, _ => Curve(6));

    internal MaterialDynamicColor InversePrimary() =>
        new("inverse_primary", s => s.Primary, s => TMaxC(s.Primary), false, null,
            _ => InverseSurface(), null, _ => Curve(6));

    internal MaterialDynamicColor PrimaryFixed() =>
        new("primary_fixed", s => s.Primary,
            s => PrimaryContainer().GetTone(s.With(false, 0)), true, null,
            s => s.IsDark ? SurfaceBright() : SurfaceDim(), null,
            s => s.ContrastLevel > 0 ? Curve(1.5) : null);

    internal MaterialDynamicColor PrimaryFixedDim() =>
        new("primary_fixed_dim", s => s.Primary, s => PrimaryFixed().GetTone(s), true, null, null, null, null,
            _ => new MaterialToneDeltaPair(
                Spec.PrimaryFixedDim(), Spec.PrimaryFixed(), 5, MaterialTonePolarity.Darker, MaterialDeltaConstraint.Exact));

    internal MaterialDynamicColor OnPrimaryFixed() =>
        new("on_primary_fixed", s => s.Primary, null, false, null, _ => PrimaryFixedDim(), null, _ => Curve(7));

    internal MaterialDynamicColor OnPrimaryFixedVariant() =>
        new("on_primary_fixed_variant", s => s.Primary, null, false, null, _ => PrimaryFixedDim(), null, _ => Curve(4.5));

    internal MaterialDynamicColor Secondary() =>
        new("secondary", s => s.Secondary,
            s => s.IsDark ? 80 : TMaxC(s.Secondary), true, null,
            s => s.IsDark ? SurfaceBright() : SurfaceDim(), null, _ => Curve(4.5),
            _ => new MaterialToneDeltaPair(
                Spec.SecondaryContainer(), Spec.Secondary(), 5, MaterialTonePolarity.RelativeLighter, MaterialDeltaConstraint.Farther));

    internal MaterialDynamicColor OnSecondary() =>
        new("on_secondary", s => s.Secondary, null, false, null, _ => Secondary(), null, _ => Curve(6));

    internal MaterialDynamicColor SecondaryContainer() =>
        new("secondary_container", s => s.Secondary,
            s => s.Variant == MaterialDynamicVariant.TonalSpot
                ? s.IsDark ? 25 : 90
                : s.IsDark ? 15 : TMaxC(s.Secondary, 90, 95), true, null,
            s => s.IsDark ? SurfaceBright() : SurfaceDim(), null,
            s => s.ContrastLevel > 0 ? Curve(1.5) : null);

    internal MaterialDynamicColor OnSecondaryContainer() =>
        new("on_secondary_container", s => s.Secondary, null, false, null, _ => SecondaryContainer(), null, _ => Curve(6));

    internal MaterialDynamicColor Tertiary() =>
        new("tertiary", s => s.Tertiary,
            s => s.Variant == MaterialDynamicVariant.TonalSpot
                ? s.IsDark ? TMaxC(s.Tertiary, 0, 98) : TMaxC(s.Tertiary)
                : TMaxC(s.Tertiary, 0, MaterialHct.IsCyan(s.Tertiary.Hue) ? 88 : s.IsDark ? 98 : 100),
            true, null, s => s.IsDark ? SurfaceBright() : SurfaceDim(), null, _ => Curve(4.5),
            _ => new MaterialToneDeltaPair(
                Spec.TertiaryContainer(), Spec.Tertiary(), 5, MaterialTonePolarity.RelativeLighter, MaterialDeltaConstraint.Farther));

    internal MaterialDynamicColor OnTertiary() =>
        new("on_tertiary", s => s.Tertiary, null, false, null, _ => Tertiary(), null, _ => Curve(6));

    internal MaterialDynamicColor TertiaryContainer() =>
        new("tertiary_container", s => s.Tertiary,
            s => s.Variant == MaterialDynamicVariant.TonalSpot
                ? TMaxC(s.Tertiary, 0, s.IsDark ? 93 : 100)
                : TMaxC(s.Tertiary, 75, MaterialHct.IsCyan(s.Tertiary.Hue) ? 88 : s.IsDark ? 93 : 100),
            true, null, s => s.IsDark ? SurfaceBright() : SurfaceDim(), null,
            s => s.ContrastLevel > 0 ? Curve(1.5) : null);

    internal MaterialDynamicColor OnTertiaryContainer() =>
        new("on_tertiary_container", s => s.Tertiary, null, false, null, _ => TertiaryContainer(), null, _ => Curve(6));

    internal MaterialDynamicColor Error() =>
        new("error", s => s.Error,
            s => s.IsDark ? TMinC(s.Error, 0, 98) : TMaxC(s.Error), true, null,
            s => s.IsDark ? SurfaceBright() : SurfaceDim(), null, _ => Curve(4.5),
            _ => new MaterialToneDeltaPair(
                Spec.ErrorContainer(), Spec.Error(), 5, MaterialTonePolarity.RelativeLighter, MaterialDeltaConstraint.Farther));

    internal MaterialDynamicColor OnError() =>
        new("on_error", s => s.Error, null, false, null, _ => Error(), null, _ => Curve(6));

    internal MaterialDynamicColor ErrorContainer() =>
        new("error_container", s => s.Error,
            s => s.IsDark ? TMinC(s.Error, 30, 93) : TMaxC(s.Error, 0, 90), true, null,
            s => s.IsDark ? SurfaceBright() : SurfaceDim(), null,
            s => s.ContrastLevel > 0 ? Curve(1.5) : null);

    internal MaterialDynamicColor OnErrorContainer() =>
        new("on_error_container", s => s.Error, null, false, null, _ => ErrorContainer(), null, _ => Curve(4.5));

    internal MaterialDynamicColor SecondaryFixed() =>
        new("secondary_fixed", s => s.Secondary,
            s => SecondaryContainer().GetTone(s.With(false, 0)), true, null,
            s => s.IsDark ? SurfaceBright() : SurfaceDim(), null,
            s => s.ContrastLevel > 0 ? Curve(1.5) : null);

    internal MaterialDynamicColor SecondaryFixedDim() =>
        new("secondary_fixed_dim", s => s.Secondary, s => SecondaryFixed().GetTone(s), true, null, null, null, null,
            _ => new MaterialToneDeltaPair(
                Spec.SecondaryFixedDim(), Spec.SecondaryFixed(), 5, MaterialTonePolarity.Darker, MaterialDeltaConstraint.Exact));

    internal MaterialDynamicColor OnSecondaryFixed() =>
        new("on_secondary_fixed", s => s.Secondary, null, false, null, _ => SecondaryFixedDim(), null, _ => Curve(7));

    internal MaterialDynamicColor OnSecondaryFixedVariant() =>
        new("on_secondary_fixed_variant", s => s.Secondary, null, false, null, _ => SecondaryFixedDim(), null, _ => Curve(4.5));

    internal MaterialDynamicColor TertiaryFixed() =>
        new("tertiary_fixed", s => s.Tertiary,
            s => TertiaryContainer().GetTone(s.With(false, 0)), true, null,
            s => s.IsDark ? SurfaceBright() : SurfaceDim(), null,
            s => s.ContrastLevel > 0 ? Curve(1.5) : null);

    internal MaterialDynamicColor TertiaryFixedDim() =>
        new("tertiary_fixed_dim", s => s.Tertiary, s => TertiaryFixed().GetTone(s), true, null, null, null, null,
            _ => new MaterialToneDeltaPair(
                Spec.TertiaryFixedDim(), Spec.TertiaryFixed(), 5, MaterialTonePolarity.Darker, MaterialDeltaConstraint.Exact));

    internal MaterialDynamicColor OnTertiaryFixed() =>
        new("on_tertiary_fixed", s => s.Tertiary, null, false, null, _ => TertiaryFixedDim(), null, _ => Curve(7));

    internal MaterialDynamicColor OnTertiaryFixedVariant() =>
        new("on_tertiary_fixed_variant", s => s.Tertiary, null, false, null, _ => TertiaryFixedDim(), null, _ => Curve(4.5));

    private static double TMaxC(MaterialTonalPalette palette) => TMaxC(palette, 0, 100);

    private static double TMaxC(MaterialTonalPalette palette, double lowerBound, double upperBound) =>
        TMaxC(palette, lowerBound, upperBound, 1);

    private static double TMaxC(MaterialTonalPalette palette, double lowerBound, double upperBound, double chromaMultiplier) =>
        MaterialColorMath.Clamp(lowerBound, upperBound, FindBestToneForChroma(palette.Hue, palette.Chroma * chromaMultiplier, 100, true));

    private static double TMinC(MaterialTonalPalette palette, double lowerBound, double upperBound) =>
        MaterialColorMath.Clamp(lowerBound, upperBound, FindBestToneForChroma(palette.Hue, palette.Chroma, 0, false));

    private static double FindBestToneForChroma(double hue, double chroma, double tone, bool byDecreasingTone)
    {
        double answer = tone;
        MaterialHct bestCandidate = MaterialHct.From(hue, chroma, answer);
        while (bestCandidate.Chroma < chroma)
        {
            if (tone < 0 || tone > 100)
                break;
            tone += byDecreasingTone ? -1.0 : 1.0;
            MaterialHct newCandidate = MaterialHct.From(hue, chroma, tone);
            if (bestCandidate.Chroma < newCandidate.Chroma)
            {
                bestCandidate = newCandidate;
                answer = tone;
            }
        }
        return answer;
    }
}

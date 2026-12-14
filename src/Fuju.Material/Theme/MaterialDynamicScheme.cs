// A C# port of material-color-utilities (https://github.com/material-foundation/material-color-utilities) at commit
// dd62982dfdefdfc9232ce8d76e122fb1c6d188ae: java/dynamiccolor/DynamicScheme.java,
// java/dynamiccolor/ColorSpec2025.java, java/scheme/SchemeExpressive.java and java/scheme/SchemeTonalSpot.java.
// Copyright 2022 and 2025 Google LLC, licensed under the Apache License, Version 2.0
// (http://www.apache.org/licenses/LICENSE-2.0). This file is a modified translation of that source, not the original:
// the scheme holds the Platform.PHONE palettes of the EXPRESSIVE and TONAL_SPOT variants only, and clamps the
// contrast level.

namespace Fuju.Material;

/// <summary>
/// The settings one generated scheme resolves against: material-color-utilities' SPEC_2025 colour spec with the phone
/// platform's palette and tone rules, for the variant the scheme was generated as.
/// </summary>
internal sealed class MaterialDynamicScheme
{
    // Source: java/dynamiccolor/DynamicScheme.java, DynamicScheme (getPiecewiseValue, getRotatedHue);
    // java/dynamiccolor/ColorSpec2025.java, ColorSpec2025.getPrimaryPalette, getSecondaryPalette, getTertiaryPalette,
    // getNeutralPalette, getNeutralVariantPalette and getErrorPalette.
    private MaterialDynamicScheme(
        MaterialDynamicVariant variant,
        MaterialHct source,
        bool isDark,
        double contrastLevel,
        MaterialTonalPalette primary,
        MaterialTonalPalette secondary,
        MaterialTonalPalette tertiary,
        MaterialTonalPalette neutral,
        MaterialTonalPalette neutralVariant,
        MaterialTonalPalette error)
    {
        Variant = variant;
        Source = source;
        IsDark = isDark;
        ContrastLevel = contrastLevel;
        Primary = primary;
        Secondary = secondary;
        Tertiary = tertiary;
        Neutral = neutral;
        NeutralVariant = neutralVariant;
        Error = error;
    }

    internal MaterialDynamicVariant Variant { get; }

    internal MaterialHct Source { get; }

    internal bool IsDark { get; }

    internal double ContrastLevel { get; }

    internal MaterialTonalPalette Primary { get; }

    internal MaterialTonalPalette Secondary { get; }

    internal MaterialTonalPalette Tertiary { get; }

    internal MaterialTonalPalette Neutral { get; }

    internal MaterialTonalPalette NeutralVariant { get; }

    internal MaterialTonalPalette Error { get; }

    internal static MaterialDynamicScheme Expressive(int seedArgb, bool isDark, double contrastLevel)
    {
        // Source: material-color-utilities dd62982, SchemeExpressive with SpecVersion.SPEC_2025 and
        // DynamicScheme.Platform.PHONE. The phone branches of ColorSpec2025's palette functions are inlined here.
        MaterialHct source = MaterialHct.FromInt(seedArgb);
        double primaryChroma = isDark ? 36.0 : 48.0;
        double secondaryChroma = isDark ? 16.0 : 24.0;
        double secondaryHue = RotatedHue(
            source,
            [0, 105, 140, 204, 253, 278, 300, 333, 360],
            [-160, 155, -100, 96, -96, -156, -165, -160]);
        double tertiaryHue = RotatedHue(
            source,
            [0, 105, 140, 204, 253, 278, 300, 333, 360],
            [-165, 160, -105, 101, -101, -160, -170, -165]);
        double neutralHue = RotatedHue(source, [0, 71, 124, 253, 278, 300, 360], [10, 0, 10, 0, 10, 0]);
        double neutralChroma = isDark ? (MaterialHct.IsYellow(neutralHue) ? 6.0 : 14.0) : 18.0;
        double neutralVariantChroma = neutralChroma * (neutralHue >= 105 && neutralHue < 125 ? 1.6 : 2.3);
        double errorHue = Piecewise(
            source,
            [0, 3, 13, 23, 33, 43, 153, 273, 360],
            [12, 22, 32, 12, 22, 32, 22, 12]);
        return new MaterialDynamicScheme(
            MaterialDynamicVariant.Expressive,
            source,
            isDark,
            // Ours: the contrast level is clamped to the range the contrast curves are defined on; the Java
            // DynamicScheme takes it as given.
            MaterialColorMath.Clamp(-1, 1, contrastLevel),
            MaterialTonalPalette.FromHueAndChroma(source.Hue, primaryChroma),
            MaterialTonalPalette.FromHueAndChroma(secondaryHue, secondaryChroma),
            MaterialTonalPalette.FromHueAndChroma(tertiaryHue, 48.0),
            MaterialTonalPalette.FromHueAndChroma(neutralHue, neutralChroma),
            MaterialTonalPalette.FromHueAndChroma(neutralHue, neutralVariantChroma),
            MaterialTonalPalette.FromHueAndChroma(errorHue, 64.0));
    }

    /// <summary>
    /// The SPEC_2025, phone-platform TonalSpot scheme — Material You's own — whose seed keeps its hue in the primary and
    /// secondary palettes and turns only a little for the tertiary.
    /// </summary>
    /// <param name="seedArgb">The seed colour, whose alpha is ignored.</param>
    /// <param name="isDark">Whether to generate the dark or the light scheme.</param>
    /// <param name="contrastLevel">The design contrast level from -1 to 1.</param>
    internal static MaterialDynamicScheme TonalSpot(int seedArgb, bool isDark, double contrastLevel)
    {
        // Source: material-color-utilities dd62982, ColorSpec2025's TONAL_SPOT palette functions, Platform.PHONE.
        MaterialHct source = MaterialHct.FromInt(seedArgb);
        double tertiaryHue = RotatedHue(source, [0, 20, 71, 161, 333, 360], [-40, 48, -32, 40, -32]);
        double errorHue = Piecewise(source, [0, 3, 13, 23, 33, 43, 153, 273, 360], [12, 22, 32, 12, 22, 32, 22, 12]);
        return new MaterialDynamicScheme(
            MaterialDynamicVariant.TonalSpot,
            source,
            isDark,
            // Ours: the contrast level is clamped to the range the contrast curves are defined on; the Java
            // DynamicScheme takes it as given.
            MaterialColorMath.Clamp(-1, 1, contrastLevel),
            MaterialTonalPalette.FromHueAndChroma(source.Hue, isDark ? 26.0 : 32.0),
            MaterialTonalPalette.FromHueAndChroma(source.Hue, 16.0),
            MaterialTonalPalette.FromHueAndChroma(tertiaryHue, 28.0),
            MaterialTonalPalette.FromHueAndChroma(source.Hue, 5.0),
            MaterialTonalPalette.FromHueAndChroma(source.Hue, 5.0 * 1.7),
            MaterialTonalPalette.FromHueAndChroma(errorHue, 60.0));
    }

    internal MaterialDynamicScheme With(bool isDark, double contrastLevel) =>
        new(Variant, Source, isDark, contrastLevel, Primary, Secondary, Tertiary, Neutral, NeutralVariant, Error);

    internal static double Piecewise(MaterialHct source, double[] breakpoints, double[] values)
    {
        int size = Math.Min(breakpoints.Length - 1, values.Length);
        double sourceHue = source.Hue;
        for (int i = 0; i < size; i++)
        {
            if (sourceHue >= breakpoints[i] && sourceHue < breakpoints[i + 1])
                return MaterialColorMath.SanitizeDegrees(values[i]);
        }
        return sourceHue;
    }

    internal static double RotatedHue(MaterialHct source, double[] breakpoints, double[] rotations)
    {
        double rotation = Piecewise(source, breakpoints, rotations);
        if (Math.Min(breakpoints.Length - 1, rotations.Length) <= 0)
            rotation = 0;
        return MaterialColorMath.SanitizeDegrees(source.Hue + rotation);
    }
}

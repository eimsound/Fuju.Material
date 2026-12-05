// The values transcribed here are from material-color-utilities, Copyright 2025 Google LLC, and the
// androidx.compose.material3 colour scheme, Copyright (C) 2021 The Android Open Source Project, both
// licensed under the Apache License 2.0.

namespace Fuju.Material;

/// <summary>A tonal palette: one hue and chroma at every tone.</summary>
internal sealed class MaterialTonalPalette
{
    private MaterialTonalPalette(double hue, double chroma)
    {
        Hue = hue;
        Chroma = chroma;
    }

    internal double Hue { get; }

    internal double Chroma { get; }

    internal static MaterialTonalPalette FromHueAndChroma(double hue, double chroma) => new(hue, chroma);

    internal int Tone(double tone)
    {
        if (tone == 99.0 && MaterialHct.IsYellow(Hue))
            return AverageArgb(Tone(98.0), Tone(100.0));
        return MaterialHct.From(Hue, Chroma, tone).ToInt();
    }

    internal MaterialHct GetHct(double tone) =>
        tone == 99.0 && MaterialHct.IsYellow(Hue)
            ? MaterialHct.FromInt(Tone(99.0))
            : MaterialHct.From(Hue, Chroma, tone);

    private static int AverageArgb(int argb1, int argb2)
    {
        // Source: mcu TonalPalette.averageArgb rounds each channel with Math.round((a + b) / 2f), which rounds halves up;
        // integer division here truncated them, and the yellow hue's tone 99 — the light surfaces' — came out a shade dark.
        int red = Half(((argb1 >> 16) & 0xff) + ((argb2 >> 16) & 0xff));
        int green = Half(((argb1 >> 8) & 0xff) + ((argb2 >> 8) & 0xff));
        int blue = Half((argb1 & 0xff) + (argb2 & 0xff));
        return MaterialColorMath.ArgbFromRgb(red, green, blue);
    }

    /// <summary>Half of a sum of two channels, rounded as Java's <c>Math.round</c> rounds it: halves go up.</summary>
    private static int Half(int sum) => (int)MathF.Floor((sum / 2f) + 0.5f);
}

/// <summary>A contrast requirement at the four contrast-level stops.</summary>
internal readonly struct MaterialContrastCurve
{
    private readonly double _low;
    private readonly double _normal;
    private readonly double _medium;
    private readonly double _high;

    internal MaterialContrastCurve(double low, double normal, double medium, double high)
    {
        _low = low;
        _normal = normal;
        _medium = medium;
        _high = high;
    }

    internal double Get(double contrastLevel)
    {
        if (contrastLevel <= -1.0)
            return _low;
        if (contrastLevel < 0.0)
            return MaterialColorMath.Lerp(_low, _normal, (contrastLevel + 1) / 1);
        if (contrastLevel < 0.5)
            return MaterialColorMath.Lerp(_normal, _medium, contrastLevel / 0.5);
        if (contrastLevel < 1.0)
            return MaterialColorMath.Lerp(_medium, _high, (contrastLevel - 0.5) / 0.5);
        return _high;
    }
}

internal enum MaterialTonePolarity : byte
{
    Darker,
    Lighter,
    RelativeDarker,
    RelativeLighter,
}

internal enum MaterialDeltaConstraint : byte
{
    Exact,
    Nearer,
    Farther,
}

internal sealed class MaterialToneDeltaPair
{
    internal MaterialToneDeltaPair(
        MaterialDynamicColor roleA, MaterialDynamicColor roleB, double delta, MaterialTonePolarity polarity, MaterialDeltaConstraint constraint)
    {
        RoleA = roleA;
        RoleB = roleB;
        Delta = delta;
        Polarity = polarity;
        Constraint = constraint;
    }

    internal MaterialDynamicColor RoleA { get; }

    internal MaterialDynamicColor RoleB { get; }

    internal double Delta { get; }

    internal MaterialTonePolarity Polarity { get; }

    internal MaterialDeltaConstraint Constraint { get; }
}

/// <summary>Contrast ratios and the tones that reach them.</summary>
internal static class MaterialContrast
{
    private const double RatioEpsilon = 0.04;
    private const double GamutMapTolerance = 0.4;

    internal static double RatioOfYs(double y1, double y2)
    {
        double lighter = Math.Max(y1, y2);
        double darker = lighter == y2 ? y1 : y2;
        return (lighter + 5.0) / (darker + 5.0);
    }

    internal static double RatioOfTones(double t1, double t2) =>
        RatioOfYs(MaterialColorMath.YFromLstar(t1), MaterialColorMath.YFromLstar(t2));

    internal static double Lighter(double tone, double ratio)
    {
        if (tone < 0.0 || tone > 100.0)
            return -1.0;
        double darkY = MaterialColorMath.YFromLstar(tone);
        double lightY = (ratio * (darkY + 5.0)) - 5.0;
        if (lightY < 0.0 || lightY > 100.0)
            return -1.0;
        double realContrast = RatioOfYs(lightY, darkY);
        double delta = Math.Abs(realContrast - ratio);
        if (realContrast < ratio && delta > RatioEpsilon)
            return -1.0;
        double returnValue = MaterialColorMath.LstarFromY(lightY) + GamutMapTolerance;
        return returnValue is < 0 or > 100 ? -1.0 : returnValue;
    }

    internal static double LighterUnsafe(double tone, double ratio)
    {
        double lighterSafe = Lighter(tone, ratio);
        return lighterSafe < 0.0 ? 100.0 : lighterSafe;
    }

    internal static double Darker(double tone, double ratio)
    {
        if (tone < 0.0 || tone > 100.0)
            return -1.0;
        double lightY = MaterialColorMath.YFromLstar(tone);
        double darkY = ((lightY + 5.0) / ratio) - 5.0;
        if (darkY < 0.0 || darkY > 100.0)
            return -1.0;
        double realContrast = RatioOfYs(lightY, darkY);
        double delta = Math.Abs(realContrast - ratio);
        if (realContrast < ratio && delta > RatioEpsilon)
            return -1.0;
        double returnValue = MaterialColorMath.LstarFromY(darkY) - GamutMapTolerance;
        return returnValue is < 0 or > 100 ? -1.0 : returnValue;
    }

    internal static double DarkerUnsafe(double tone, double ratio)
    {
        double darkerSafe = Darker(tone, ratio);
        return darkerSafe < 0.0 ? 0.0 : darkerSafe;
    }
}

/// <summary>Which material-color-utilities variant a scheme was generated as; the spec's role tones branch on it.</summary>
internal enum MaterialDynamicVariant
{
    /// <summary>The Expressive variant, whose tones keep a theme vivid.</summary>
    Expressive,

    /// <summary>The TonalSpot variant, Material You's own, whose tones keep the seed's hue and a calm neutral.</summary>
    TonalSpot,
}

/// <summary>
/// The settings one generated scheme resolves against: material-color-utilities' SPEC_2025 colour spec with the phone
/// platform's palette and tone rules, for the variant the scheme was generated as.
/// </summary>
internal sealed class MaterialDynamicScheme
{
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

/// <summary>A Material role whose tone adjusts to contrast, a background and a delta pair.</summary>
internal sealed class MaterialDynamicColor
{
    private readonly Func<MaterialDynamicScheme, double> _tone;

    internal MaterialDynamicColor(
        string name,
        Func<MaterialDynamicScheme, MaterialTonalPalette> palette,
        Func<MaterialDynamicScheme, double>? tone = null,
        bool isBackground = false,
        Func<MaterialDynamicScheme, double>? chromaMultiplier = null,
        Func<MaterialDynamicScheme, MaterialDynamicColor?>? background = null,
        Func<MaterialDynamicScheme, MaterialDynamicColor?>? secondBackground = null,
        Func<MaterialDynamicScheme, MaterialContrastCurve?>? contrastCurve = null,
        Func<MaterialDynamicScheme, MaterialToneDeltaPair?>? toneDeltaPair = null)
    {
        Name = name;
        Palette = palette;
        IsBackground = isBackground;
        ChromaMultiplier = chromaMultiplier;
        Background = background;
        SecondBackground = secondBackground;
        ContrastCurve = contrastCurve;
        ToneDeltaPair = toneDeltaPair;
        _tone = tone ?? GetInitialToneFromBackground(background);
    }

    internal string Name { get; }

    internal MaterialDynamicColor WithName(string name) =>
        new(name, Palette, _tone, IsBackground, ChromaMultiplier, Background, SecondBackground, ContrastCurve, ToneDeltaPair);

    internal Func<MaterialDynamicScheme, MaterialTonalPalette> Palette { get; }

    internal bool IsBackground { get; }

    internal Func<MaterialDynamicScheme, double>? ChromaMultiplier { get; }

    internal Func<MaterialDynamicScheme, MaterialDynamicColor?>? Background { get; }

    internal Func<MaterialDynamicScheme, MaterialDynamicColor?>? SecondBackground { get; }

    internal Func<MaterialDynamicScheme, MaterialContrastCurve?>? ContrastCurve { get; }

    internal Func<MaterialDynamicScheme, MaterialToneDeltaPair?>? ToneDeltaPair { get; }

    internal int GetArgb(MaterialDynamicScheme scheme) => GetHct(scheme).ToInt();

    internal MaterialHct GetHct(MaterialDynamicScheme scheme)
    {
        MaterialTonalPalette palette = Palette(scheme);
        double tone = GetTone(scheme);
        double chromaMultiplier = ChromaMultiplier?.Invoke(scheme) ?? 1.0;
        if (chromaMultiplier == 1.0)
            return palette.GetHct(tone);
        double chroma = palette.Chroma * chromaMultiplier;
        if (tone == 99.0 && MaterialHct.IsYellow(palette.Hue))
            return MaterialTonalPalette.FromHueAndChroma(palette.Hue, chroma).GetHct(tone);
        return MaterialHct.From(palette.Hue, chroma, tone);
    }

    internal double GetTone(MaterialDynamicScheme scheme)
    {
        MaterialToneDeltaPair? pair = ToneDeltaPair?.Invoke(scheme);
        if (pair is not null)
        {
            MaterialDynamicColor roleA = pair.RoleA;
            MaterialDynamicColor roleB = pair.RoleB;
            MaterialTonePolarity polarity = pair.Polarity;
            MaterialDeltaConstraint constraint = pair.Constraint;
            double absoluteDelta = polarity == MaterialTonePolarity.Darker
                || (polarity == MaterialTonePolarity.RelativeLighter && scheme.IsDark)
                || (polarity == MaterialTonePolarity.RelativeDarker && !scheme.IsDark)
                    ? -pair.Delta
                    : pair.Delta;
            bool amRoleA = string.Equals(Name, roleA.Name, StringComparison.Ordinal);
            MaterialDynamicColor selfRole = amRoleA ? roleA : roleB;
            MaterialDynamicColor referenceRole = amRoleA ? roleB : roleA;
            double selfTone = selfRole._tone(scheme);
            double referenceTone = referenceRole.GetTone(scheme);
            double relativeDelta = absoluteDelta * (amRoleA ? 1 : -1);
            switch (constraint)
            {
                case MaterialDeltaConstraint.Exact:
                    selfTone = MaterialColorMath.Clamp(0, 100, referenceTone + relativeDelta);
                    break;
                case MaterialDeltaConstraint.Nearer:
                    selfTone = relativeDelta > 0
                        ? MaterialColorMath.Clamp(0, 100, MaterialColorMath.Clamp(referenceTone, referenceTone + relativeDelta, selfTone))
                        : MaterialColorMath.Clamp(0, 100, MaterialColorMath.Clamp(referenceTone + relativeDelta, referenceTone, selfTone));
                    break;
                default:
                    selfTone = relativeDelta > 0
                        ? MaterialColorMath.Clamp(referenceTone + relativeDelta, 100, selfTone)
                        : MaterialColorMath.Clamp(0, referenceTone + relativeDelta, selfTone);
                    break;
            }

            if (Background is not null && ContrastCurve is not null)
            {
                MaterialDynamicColor? background = Background(scheme);
                MaterialContrastCurve? curve = ContrastCurve(scheme);
                if (background is not null && curve is not null)
                {
                    double bgTone = background.GetTone(scheme);
                    double selfContrast = curve.Value.Get(scheme.ContrastLevel);
                    selfTone = MaterialContrast.RatioOfTones(bgTone, selfTone) >= selfContrast && scheme.ContrastLevel >= 0
                        ? selfTone
                        : ForegroundTone(bgTone, selfContrast);
                }
            }

            if (IsBackground && !Name.EndsWith("_fixed_dim", StringComparison.Ordinal))
                selfTone = selfTone >= 57
                    ? MaterialColorMath.Clamp(65, 100, selfTone)
                    : MaterialColorMath.Clamp(0, 49, selfTone);
            return selfTone;
        }

        double answer = _tone(scheme);
        if (Background is null || ContrastCurve is null)
            return answer;
        MaterialDynamicColor? backgroundColor = Background(scheme);
        MaterialContrastCurve? contrastCurve = ContrastCurve(scheme);
        if (backgroundColor is null || contrastCurve is null)
            return answer;
        double backgroundTone = backgroundColor.GetTone(scheme);
        double desiredRatio = contrastCurve.Value.Get(scheme.ContrastLevel);
        answer = MaterialContrast.RatioOfTones(backgroundTone, answer) >= desiredRatio && scheme.ContrastLevel >= 0
            ? answer
            : ForegroundTone(backgroundTone, desiredRatio);

        if (IsBackground && !Name.EndsWith("_fixed_dim", StringComparison.Ordinal))
            answer = answer >= 57
                ? MaterialColorMath.Clamp(65, 100, answer)
                : MaterialColorMath.Clamp(0, 49, answer);

        if (SecondBackground is null)
            return answer;
        MaterialDynamicColor? secondBackground = SecondBackground(scheme);
        if (secondBackground is null)
            return answer;
        double bgTone1 = Background(scheme)!.GetTone(scheme);
        double bgTone2 = secondBackground.GetTone(scheme);
        double upper = Math.Max(bgTone1, bgTone2);
        double lower = Math.Min(bgTone1, bgTone2);
        if (MaterialContrast.RatioOfTones(upper, answer) >= desiredRatio
            && MaterialContrast.RatioOfTones(lower, answer) >= desiredRatio)
            return answer;

        double lightOption = MaterialContrast.Lighter(upper, desiredRatio);
        double darkOption = MaterialContrast.Darker(lower, desiredRatio);
        bool prefersLight = TonePrefersLightForeground(bgTone1) || TonePrefersLightForeground(bgTone2);
        if (prefersLight)
            return lightOption < 0 ? 100 : lightOption;
        if (lightOption >= 0 && darkOption < 0)
            return lightOption;
        return darkOption < 0 ? 0 : darkOption;
    }

    internal static Func<MaterialDynamicScheme, double> GetInitialToneFromBackground(
        Func<MaterialDynamicScheme, MaterialDynamicColor?>? background) =>
        background is null
            ? _ => 50.0
            : scheme => background(scheme)?.GetTone(scheme) ?? 50.0;

    internal static double ForegroundTone(double bgTone, double ratio)
    {
        double lighterTone = MaterialContrast.LighterUnsafe(bgTone, ratio);
        double darkerTone = MaterialContrast.DarkerUnsafe(bgTone, ratio);
        double lighterRatio = MaterialContrast.RatioOfTones(lighterTone, bgTone);
        double darkerRatio = MaterialContrast.RatioOfTones(darkerTone, bgTone);
        bool preferLighter = TonePrefersLightForeground(bgTone);
        if (preferLighter)
        {
            bool negligibleDifference =
                Math.Abs(lighterRatio - darkerRatio) < 0.1 && lighterRatio < ratio && darkerRatio < ratio;
            if (lighterRatio >= ratio || lighterRatio >= darkerRatio || negligibleDifference)
                return lighterTone;
            return darkerTone;
        }
        return darkerRatio >= ratio || darkerRatio >= lighterRatio ? darkerTone : lighterTone;
    }

    internal static bool TonePrefersLightForeground(double tone) =>
        Math.Floor(tone + 0.5) < 60;

    internal static bool ToneAllowsLightForeground(double tone) =>
        Math.Floor(tone + 0.5) <= 49;
}

/// <summary>The SPEC_2025 Expressive role definitions for the phone platform.</summary>
internal sealed class MaterialColorSpec2025
{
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

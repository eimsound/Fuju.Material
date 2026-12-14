// A C# port of material-color-utilities (https://github.com/material-foundation/material-color-utilities) at commit
// dd62982dfdefdfc9232ce8d76e122fb1c6d188ae: java/dynamiccolor/DynamicColor.java and
// java/dynamiccolor/ColorSpec2025.java. Copyright 2022 and 2025 Google LLC, licensed under the Apache License,
// Version 2.0 (http://www.apache.org/licenses/LICENSE-2.0). This file is a modified translation of that source, not
// the original: the colour computes its own tone and HCT with ColorSpec2025.getTone and getHct rather than through a
// ColorSpec, and the builder is a constructor.

namespace Fuju.Material;

/// <summary>A Material role whose tone adjusts to contrast, a background and a delta pair.</summary>
internal sealed class MaterialDynamicColor
{
    // Source: java/dynamiccolor/DynamicColor.java, DynamicColor (getArgb, foregroundTone, tonePrefersLightForeground,
    // getInitialToneFromBackground); java/dynamiccolor/ColorSpec2025.java, ColorSpec2025.getHct and ColorSpec2025.getTone.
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

}


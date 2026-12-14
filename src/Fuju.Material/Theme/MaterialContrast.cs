// A C# port of material-color-utilities (https://github.com/material-foundation/material-color-utilities) at commit
// dd62982dfdefdfc9232ce8d76e122fb1c6d188ae: java/contrast/Contrast.java. Copyright 2022 Google LLC, licensed under
// the Apache License, Version 2.0 (http://www.apache.org/licenses/LICENSE-2.0). This file is a modified translation
// of that source, not the original: the code is translated to C#.

namespace Fuju.Material;

/// <summary>Contrast ratios and the tones that reach them.</summary>
internal static class MaterialContrast
{
    // Source: java/contrast/Contrast.java, Contrast (ratioOfYs, ratioOfTones, lighter, lighterUnsafe, darker, darkerUnsafe).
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

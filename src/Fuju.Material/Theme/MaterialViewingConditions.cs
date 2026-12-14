// A C# port of material-color-utilities (https://github.com/material-foundation/material-color-utilities) at commit
// dd62982dfdefdfc9232ce8d76e122fb1c6d188ae: java/hct/ViewingConditions.java. Copyright 2021 Google LLC, licensed
// under the Apache License, Version 2.0 (http://www.apache.org/licenses/LICENSE-2.0). This file is a modified
// translation of that source, not the original: the code is translated to C#.

namespace Fuju.Material;

/// <summary>The viewing conditions CAM16 and HCT use.</summary>
internal sealed class MaterialViewingConditions
{
    // Source: java/hct/ViewingConditions.java, ViewingConditions (make, defaultWithBackgroundLstar, DEFAULT).
    private MaterialViewingConditions(
        double n, double aw, double nbb, double ncb, double c, double nc, double[] rgbD, double fl, double flRoot, double z)
    {
        N = n;
        Aw = aw;
        Nbb = nbb;
        Ncb = ncb;
        C = c;
        Nc = nc;
        RgbD = rgbD;
        Fl = fl;
        FlRoot = flRoot;
        Z = z;
    }

    internal static readonly MaterialViewingConditions Default = DefaultWithBackgroundLstar(50.0);

    internal double N { get; }

    internal double Aw { get; }

    internal double Nbb { get; }

    internal double Ncb { get; }

    internal double C { get; }

    internal double Nc { get; }

    internal double[] RgbD { get; }

    internal double Fl { get; }

    internal double FlRoot { get; }

    internal double Z { get; }

    internal static MaterialViewingConditions Make(
        double[] whitePoint, double adaptingLuminance, double backgroundLstar, double surround, bool discountingIlluminant)
    {
        backgroundLstar = Math.Max(0.1, backgroundLstar);
        double[][] matrix = MaterialCam16.XyzToCam16Rgb;
        double xW = whitePoint[0], yW = whitePoint[1], zW = whitePoint[2];
        double rW = (xW * matrix[0][0]) + (yW * matrix[0][1]) + (zW * matrix[0][2]);
        double gW = (xW * matrix[1][0]) + (yW * matrix[1][1]) + (zW * matrix[1][2]);
        double bW = (xW * matrix[2][0]) + (yW * matrix[2][1]) + (zW * matrix[2][2]);
        double f = 0.8 + (surround / 10.0);
        double c = f >= 0.9
            ? MaterialColorMath.Lerp(0.59, 0.69, (f - 0.9) * 10.0)
            : MaterialColorMath.Lerp(0.525, 0.59, (f - 0.8) * 10.0);
        double d = discountingIlluminant
            ? 1.0
            : f * (1.0 - ((1.0 / 3.6) * Math.Exp((-adaptingLuminance - 42.0) / 92.0)));
        d = MaterialColorMath.Clamp(0.0, 1.0, d);
        double nc = f;
        double[] rgbD =
        [
            (d * (100.0 / rW)) + 1.0 - d,
            (d * (100.0 / gW)) + 1.0 - d,
            (d * (100.0 / bW)) + 1.0 - d,
        ];
        double k = 1.0 / ((5.0 * adaptingLuminance) + 1.0);
        double k4 = k * k * k * k;
        double k4F = 1.0 - k4;
        double fl = (k4 * adaptingLuminance) + (0.1 * k4F * k4F * Math.Cbrt(5.0 * adaptingLuminance));
        double n = MaterialColorMath.YFromLstar(backgroundLstar) / whitePoint[1];
        double z = 1.48 + Math.Sqrt(n);
        double nbb = 0.725 / Math.Pow(n, 0.2);
        double ncb = nbb;
        double[] rgbAFactors =
        [
            Math.Pow(fl * rgbD[0] * rW / 100.0, 0.42),
            Math.Pow(fl * rgbD[1] * gW / 100.0, 0.42),
            Math.Pow(fl * rgbD[2] * bW / 100.0, 0.42),
        ];
        double[] rgbA =
        [
            400.0 * rgbAFactors[0] / (rgbAFactors[0] + 27.13),
            400.0 * rgbAFactors[1] / (rgbAFactors[1] + 27.13),
            400.0 * rgbAFactors[2] / (rgbAFactors[2] + 27.13),
        ];
        double aw = ((2.0 * rgbA[0]) + rgbA[1] + (0.05 * rgbA[2])) * nbb;
        return new MaterialViewingConditions(n, aw, nbb, ncb, c, nc, rgbD, fl, Math.Pow(fl, 0.25), z);
    }

    internal static MaterialViewingConditions DefaultWithBackgroundLstar(double lstar) =>
        Make(
            MaterialColorMath.WhitePointD65(),
            200.0 / Math.PI * MaterialColorMath.YFromLstar(50.0) / 100.0,
            lstar,
            2.0,
            false);
}

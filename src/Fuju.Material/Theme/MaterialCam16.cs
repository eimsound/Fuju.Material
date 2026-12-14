// A C# port of material-color-utilities (https://github.com/material-foundation/material-color-utilities) at commit
// dd62982dfdefdfc9232ce8d76e122fb1c6d188ae: java/hct/Cam16.java. Copyright 2021 Google LLC, licensed under the Apache
// License, Version 2.0 (http://www.apache.org/licenses/LICENSE-2.0). This file is a modified translation of that
// source, not the original: it keeps the hue and chroma of Cam16.fromIntInViewingConditions and leaves the other
// correlates out.

namespace Fuju.Material;

/// <summary>The hue and chroma CAM16 finds in a colour.</summary>
internal sealed class MaterialCam16
{
    // Source: java/hct/Cam16.java, Cam16.fromInt and Cam16.fromIntInViewingConditions.
    internal static readonly double[][] XyzToCam16Rgb = MaterialColorData.XyzToCam16Rgb;

    private MaterialCam16(double hue, double chroma)
    {
        Hue = hue;
        Chroma = chroma;
    }

    internal double Hue { get; }

    internal double Chroma { get; }

    internal static MaterialCam16 FromInt(int argb) => FromIntInViewingConditions(argb, MaterialViewingConditions.Default);

    private static MaterialCam16 FromIntInViewingConditions(int argb, MaterialViewingConditions viewingConditions)
    {
        double redL = MaterialColorMath.Linearized((argb >> 16) & 255);
        double greenL = MaterialColorMath.Linearized((argb >> 8) & 255);
        double blueL = MaterialColorMath.Linearized(argb & 255);
        double x = (0.41233895 * redL) + (0.35762064 * greenL) + (0.18051042 * blueL);
        double y = (0.2126 * redL) + (0.7152 * greenL) + (0.0722 * blueL);
        double z = (0.01932141 * redL) + (0.11916382 * greenL) + (0.95034478 * blueL);
        return FromXyzInViewingConditions(x, y, z, viewingConditions);
    }

    private static MaterialCam16 FromXyzInViewingConditions(
        double x, double y, double z, MaterialViewingConditions viewingConditions)
    {
        double[][] matrix = XyzToCam16Rgb;
        double rT = (x * matrix[0][0]) + (y * matrix[0][1]) + (z * matrix[0][2]);
        double gT = (x * matrix[1][0]) + (y * matrix[1][1]) + (z * matrix[1][2]);
        double bT = (x * matrix[2][0]) + (y * matrix[2][1]) + (z * matrix[2][2]);
        double rD = viewingConditions.RgbD[0] * rT;
        double gD = viewingConditions.RgbD[1] * gT;
        double bD = viewingConditions.RgbD[2] * bT;
        double rAF = Math.Pow(viewingConditions.Fl * Math.Abs(rD) / 100.0, 0.42);
        double gAF = Math.Pow(viewingConditions.Fl * Math.Abs(gD) / 100.0, 0.42);
        double bAF = Math.Pow(viewingConditions.Fl * Math.Abs(bD) / 100.0, 0.42);
        double rA = MaterialColorMath.Signum(rD) * 400.0 * rAF / (rAF + 27.13);
        double gA = MaterialColorMath.Signum(gD) * 400.0 * gAF / (gAF + 27.13);
        double bA = MaterialColorMath.Signum(bD) * 400.0 * bAF / (bAF + 27.13);
        double a = ((11.0 * rA) + (-12.0 * gA) + bA) / 11.0;
        double b = (rA + gA - (2.0 * bA)) / 9.0;
        double u = ((20.0 * rA) + (20.0 * gA) + (21.0 * bA)) / 20.0;
        double p2 = ((40.0 * rA) + (20.0 * gA) + bA) / 20.0;
        double hue = MaterialColorMath.SanitizeDegrees(Math.Atan2(b, a) * (180.0 / Math.PI));
        double ac = p2 * viewingConditions.Nbb;
        double j = 100.0 * Math.Pow(ac / viewingConditions.Aw, viewingConditions.C * viewingConditions.Z);
        double huePrime = hue < 20.14 ? hue + 360 : hue;
        double eHue = 0.25 * (Math.Cos((huePrime * (Math.PI / 180.0)) + 2.0) + 3.8);
        double p1 = (50000.0 / 13.0) * eHue * viewingConditions.Nc * viewingConditions.Ncb;
        double t = p1 * Math.Sqrt((a * a) + (b * b)) / (u + 0.305);
        double alpha = Math.Pow(1.64 - Math.Pow(0.29, viewingConditions.N), 0.73) * Math.Pow(t, 0.9);
        double c = alpha * Math.Sqrt(j / 100.0);
        return new MaterialCam16(hue, c);
    }

}

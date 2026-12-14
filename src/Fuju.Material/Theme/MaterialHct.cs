// A C# port of material-color-utilities (https://github.com/material-foundation/material-color-utilities) at commit
// dd62982dfdefdfc9232ce8d76e122fb1c6d188ae: java/hct/Hct.java. Copyright 2021 Google LLC, licensed under the Apache
// License, Version 2.0 (http://www.apache.org/licenses/LICENSE-2.0). This file is a modified translation of that
// source, not the original: the colour is immutable and the setters are left out.

namespace Fuju.Material;

/// <summary>HCT: CAM16 hue and chroma with L* as tone.</summary>
internal sealed class MaterialHct
{
    // Source: java/hct/Hct.java, Hct (from, fromInt, toInt, isYellow, isCyan).
    private MaterialHct(int argb)
    {
        Argb = argb;
        MaterialCam16 cam = MaterialCam16.FromInt(argb);
        Hue = cam.Hue;
        Chroma = cam.Chroma;
        Tone = MaterialColorMath.LstarFromArgb(argb);
    }

    internal int Argb { get; }

    internal double Hue { get; }

    internal double Chroma { get; }

    internal double Tone { get; }

    internal static MaterialHct From(double hue, double chroma, double tone) =>
        new(MaterialHctSolver.SolveToInt(hue, chroma, tone));

    internal static MaterialHct FromInt(int argb) => new(argb);

    internal int ToInt() => Argb;

    internal static bool IsYellow(double hue) => hue >= 105 && hue < 125;

    internal static bool IsCyan(double hue) => hue >= 170 && hue < 207;
}

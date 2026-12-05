// The values transcribed here are from material-color-utilities, Copyright 2021 Google LLC,
// licensed under the Apache License 2.0.

namespace Fuju.Material;

/// <summary>HCT: CAM16 hue and chroma with L* as tone.</summary>
internal sealed class MaterialHct
{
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

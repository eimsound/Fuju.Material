// A C# port of material-color-utilities (https://github.com/material-foundation/material-color-utilities) at commit
// dd62982dfdefdfc9232ce8d76e122fb1c6d188ae: java/palettes/TonalPalette.java. Copyright 2021 Google LLC, licensed
// under the Apache License, Version 2.0 (http://www.apache.org/licenses/LICENSE-2.0). This file is a modified
// translation of that source, not the original: the palette has no cache and no key colour.

namespace Fuju.Material;

/// <summary>A tonal palette: one hue and chroma at every tone.</summary>
internal sealed class MaterialTonalPalette
{
    // Source: java/palettes/TonalPalette.java, TonalPalette (fromHueAndChroma, tone, getHct, averageArgb).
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

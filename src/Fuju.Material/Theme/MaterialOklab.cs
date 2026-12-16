// The values and steps transcribed here are from androidx.compose.ui:ui-graphics 1.12.0, Copyright (C) 2021 The Android
// Open Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

namespace Fuju.Material;

/// <summary>
/// Mixes two colours as Compose's <c>lerp(Color, Color, Float)</c> does: in the Oklab colour space, with the alpha mixed
/// on its own and the fraction held between 0 and 1.
/// </summary>
internal static class MaterialOklab
{
    // Source: ui-graphics, colorspace/ColorSpaces.kt, SrgbPrimaries and Illuminant.D65 (colorspace/Illuminant.kt): the
    // chromaticities of sRGB's primaries and white point, which colorspace/Rgb.kt's computeXYZMatrix turns into the
    // matrix from linear sRGB to XYZ.
    private static readonly double[] s_rgbToXyz = XyzMatrix(0.640, 0.330, 0.300, 0.600, 0.150, 0.060, 0.31271, 0.32902);

    // Source: ui-graphics, colorspace/Oklab.kt, M1 before its chromatic adaptation and M2, written here by rows.
    // Ours: Compose reaches Oklab through XYZ at D50 and so multiplies M1 by the Bradford adaptation from D50 to D65,
    // having adapted sRGB's D65 to D50 first; the two adaptations undo each other and are left out.
    private static readonly double[] s_xyzToLms =
    [
        0.8189330101, 0.3618667424, -0.1288597137,
        0.0329845436, 0.9293118715, 0.0361456387,
        0.0482003018, 0.2643662691, 0.6338517070,
    ];

    private static readonly double[] s_lmsToLab =
    [
        0.2104542553, 0.7936177850, -0.0040720468,
        1.9779984951, -2.4285922050, 0.4505937099,
        0.0259040371, 0.7827717662, -0.8086757660,
    ];

    private static readonly double[] s_rgbToLms = Multiply(s_xyzToLms, s_rgbToXyz);
    private static readonly double[] s_lmsToRgb = Invert(s_rgbToLms);
    private static readonly double[] s_labToLms = Invert(s_lmsToLab);

    /// <summary>The colour <paramref name="fraction"/> of the way from <paramref name="start"/> to <paramref name="stop"/>.</summary>
    // Source: ui-graphics, Color.kt, lerp(start, stop, fraction): both colours are converted to ColorSpaces.Oklab, the
    // fraction is coerced into 0..1, L, a, b and alpha are each mixed linearly, and the result is converted back.
    public static Color Lerp(Color start, Color stop, float fraction)
    {
        double t = Math.Clamp(fraction, 0f, 1f);
        if (t <= 0)
            return start;
        if (t >= 1)
            return stop;
        Span<double> from = stackalloc double[3];
        Span<double> to = stackalloc double[3];
        ToLab(start, from);
        ToLab(stop, to);
        Span<double> lab = [from[0] + ((to[0] - from[0]) * t), from[1] + ((to[1] - from[1]) * t), from[2] + ((to[2] - from[2]) * t)];

        // Source: colorspace/Oklab.kt, toXyz: InverseM2, the cube of each component, InverseM1.
        Span<double> lms = stackalloc double[3];
        Apply(s_labToLms, lab, lms);
        for (int i = 0; i < 3; i++)
            lms[i] = lms[i] * lms[i] * lms[i];
        Span<double> rgb = stackalloc double[3];
        Apply(s_lmsToRgb, lms, rgb);
        return new Color(Encode(rgb[0]), Encode(rgb[1]), Encode(rgb[2]), (float)(start.A + ((stop.A - start.A) * t)));
    }

    private static void ToLab(Color color, Span<double> lab)
    {
        // Source: colorspace/Oklab.kt, fromXyz: M1, the cube root of each component, M2.
        Span<double> rgb = [Decode(color.R), Decode(color.G), Decode(color.B)];
        Span<double> lms = stackalloc double[3];
        Apply(s_rgbToLms, rgb, lms);
        for (int i = 0; i < 3; i++)
            lms[i] = Math.Cbrt(lms[i]);
        Apply(s_lmsToLab, lms, lab);
    }

    // Source: colorspace/ColorSpaces.kt, SrgbTransferParameters (gamma 2.4, a = 1 / 1.055, b = 0.055 / 1.055,
    // c = 1 / 12.92, d = 0.04045) and colorspace/ColorSpace.kt, response and rcpResponse.
    private static double Decode(float encoded)
    {
        double x = encoded;
        return x >= 0.04045 ? Math.Pow((x / 1.055) + (0.055 / 1.055), 2.4) : x / 12.92;
    }

    private static float Encode(double linear)
    {
        double x = linear >= 0.04045 / 12.92 ? (Math.Pow(linear, 1 / 2.4) - (0.055 / 1.055)) * 1.055 : linear * 12.92;
        // The mix of two colours of the sRGB gamut can leave it by a little; a Fuju colour's components are in 0..1.
        return (float)Math.Clamp(x, 0, 1);
    }

    // Source: colorspace/Rgb.kt, computeXYZMatrix, written here by rows.
    private static double[] XyzMatrix(double rx, double ry, double gx, double gy, double bx, double by, double wx, double wy)
    {
        double oneRxRy = (1 - rx) / ry, oneGxGy = (1 - gx) / gy, oneBxBy = (1 - bx) / by, oneWxWy = (1 - wx) / wy;
        double rxRy = rx / ry, gxGy = gx / gy, bxBy = bx / by, wxWy = wx / wy;
        double byNumerator = ((oneWxWy - oneRxRy) * (gxGy - rxRy)) - ((wxWy - rxRy) * (oneGxGy - oneRxRy));
        double byDenominator = ((oneBxBy - oneRxRy) * (gxGy - rxRy)) - ((bxBy - rxRy) * (oneGxGy - oneRxRy));
        double bY = byNumerator / byDenominator;
        double gY = (wxWy - rxRy - (bY * (bxBy - rxRy))) / (gxGy - rxRy);
        double rY = 1 - gY - bY;
        double rYRy = rY / ry, gYGy = gY / gy, bYBy = bY / by;
        return
        [
            rYRy * rx, gYGy * gx, bYBy * bx,
            rY, gY, bY,
            rYRy * (1 - rx - ry), gYGy * (1 - gx - gy), bYBy * (1 - bx - by),
        ];
    }

    private static void Apply(double[] m, ReadOnlySpan<double> v, Span<double> result)
    {
        for (int row = 0; row < 3; row++)
            result[row] = (m[row * 3] * v[0]) + (m[(row * 3) + 1] * v[1]) + (m[(row * 3) + 2] * v[2]);
    }

    private static double[] Multiply(double[] a, double[] b)
    {
        var result = new double[9];
        for (int row = 0; row < 3; row++)
            for (int column = 0; column < 3; column++)
                result[(row * 3) + column] = (a[row * 3] * b[column]) + (a[(row * 3) + 1] * b[3 + column]) + (a[(row * 3) + 2] * b[6 + column]);
        return result;
    }

    private static double[] Invert(double[] m)
    {
        double a = m[0], b = m[1], c = m[2], d = m[3], e = m[4], f = m[5], g = m[6], h = m[7], i = m[8];
        double co0 = (e * i) - (f * h), co1 = (f * g) - (d * i), co2 = (d * h) - (e * g);
        double determinant = (a * co0) + (b * co1) + (c * co2);
        return
        [
            co0 / determinant, ((c * h) - (b * i)) / determinant, ((b * f) - (c * e)) / determinant,
            co1 / determinant, ((a * i) - (c * g)) / determinant, ((c * d) - (a * f)) / determinant,
            co2 / determinant, ((b * g) - (a * h)) / determinant, ((a * e) - (b * d)) / determinant,
        ];
    }
}

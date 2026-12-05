// The values transcribed here are from material-color-utilities, Copyright 2021 Google LLC,
// licensed under the Apache License 2.0.

namespace Fuju.Material;

/// <summary>The math and sRGB conversions of Material Color Utilities' HCT and contrast code.</summary>
internal static class MaterialColorMath
{
    internal static int Signum(double value) => value < 0 ? -1 : value == 0 ? 0 : 1;

    internal static double Lerp(double start, double stop, double amount) =>
        ((1.0 - amount) * start) + (amount * stop);

    internal static double Clamp(double min, double max, double value) =>
        value < min ? min : value > max ? max : value;

    internal static double SanitizeDegrees(double degrees)
    {
        degrees %= 360.0;
        return degrees < 0 ? degrees + 360.0 : degrees;
    }

    internal static double[] MatrixMultiply(double[] row, double[][] matrix) =>
    [
        (row[0] * matrix[0][0]) + (row[1] * matrix[0][1]) + (row[2] * matrix[0][2]),
        (row[0] * matrix[1][0]) + (row[1] * matrix[1][1]) + (row[2] * matrix[1][2]),
        (row[0] * matrix[2][0]) + (row[1] * matrix[2][1]) + (row[2] * matrix[2][2]),
    ];

    internal static int ArgbFromRgb(int red, int green, int blue) =>
        unchecked((int)(0xFF000000u | ((uint)(red & 255) << 16) | ((uint)(green & 255) << 8) | (uint)(blue & 255)));

    internal static int ArgbFromLinrgb(double[] linrgb) =>
        ArgbFromRgb(Delinearized(linrgb[0]), Delinearized(linrgb[1]), Delinearized(linrgb[2]));

    internal static int ArgbFromXyz(double x, double y, double z)
    {
        double[][] matrix = MaterialColorData.XyzToSrgb;
        double r = (matrix[0][0] * x) + (matrix[0][1] * y) + (matrix[0][2] * z);
        double g = (matrix[1][0] * x) + (matrix[1][1] * y) + (matrix[1][2] * z);
        double b = (matrix[2][0] * x) + (matrix[2][1] * y) + (matrix[2][2] * z);
        return ArgbFromRgb(Delinearized(r), Delinearized(g), Delinearized(b));
    }

    internal static int ArgbFromLstar(double lstar)
    {
        int component = Delinearized(YFromLstar(lstar));
        return ArgbFromRgb(component, component, component);
    }

    internal static double[] XyzFromArgb(int argb)
    {
        double r = Linearized((argb >> 16) & 255);
        double g = Linearized((argb >> 8) & 255);
        double b = Linearized(argb & 255);
        double[][] matrix = MaterialColorData.SrgbToXyz;
        return
        [
            (matrix[0][0] * r) + (matrix[0][1] * g) + (matrix[0][2] * b),
            (matrix[1][0] * r) + (matrix[1][1] * g) + (matrix[1][2] * b),
            (matrix[2][0] * r) + (matrix[2][1] * g) + (matrix[2][2] * b),
        ];
    }

    internal static double LstarFromArgb(int argb) => (116.0 * LabF(XyzFromArgb(argb)[1] / 100.0)) - 16.0;

    internal static double YFromLstar(double lstar) => 100.0 * LabInvf((lstar + 16.0) / 116.0);

    internal static double LstarFromY(double y) => (LabF(y / 100.0) * 116.0) - 16.0;

    internal static double Linearized(int rgbComponent)
    {
        double normalized = rgbComponent / 255.0;
        return normalized <= 0.040449936
            ? normalized / 12.92 * 100.0
            : Math.Pow((normalized + 0.055) / 1.055, 2.4) * 100.0;
    }

    internal static int Delinearized(double rgbComponent)
    {
        double normalized = rgbComponent / 100.0;
        double delinearized = normalized <= 0.0031308
            ? normalized * 12.92
            : (1.055 * Math.Pow(normalized, 1.0 / 2.4)) - 0.055;
        return Math.Clamp((int)Math.Floor((delinearized * 255.0) + 0.5), 0, 255);
    }

    internal static double[] WhitePointD65() => MaterialColorData.WhitePointD65;

    private static double LabF(double t)
    {
        const double e = 216.0 / 24389.0;
        const double kappa = 24389.0 / 27.0;
        return t > e ? Math.Pow(t, 1.0 / 3.0) : ((kappa * t) + 16) / 116;
    }

    private static double LabInvf(double ft)
    {
        const double e = 216.0 / 24389.0;
        const double kappa = 24389.0 / 27.0;
        double ft3 = ft * ft * ft;
        return ft3 > e ? ft3 : ((116 * ft) - 16) / kappa;
    }
}

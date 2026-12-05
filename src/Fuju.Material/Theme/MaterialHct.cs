// The values transcribed here are from material-color-utilities, Copyright 2021 Google LLC,
// licensed under the Apache License 2.0.

namespace Fuju.Material;

/// <summary>The viewing conditions CAM16 and HCT use.</summary>
internal sealed class MaterialViewingConditions
{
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

/// <summary>The hue and chroma CAM16 finds in a colour.</summary>
internal sealed class MaterialCam16
{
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

/// <summary>Solves the HCT equation for a tone, hue and chroma.</summary>
internal static class MaterialHctSolver
{
    private static readonly double[] CriticalPlanes = MaterialColorData.CriticalPlanes;

    private static double SanitizeRadians(double angle) => (angle + (Math.PI * 8)) % (Math.PI * 2);

    private static double TrueDelinearized(double rgbComponent)
    {
        double normalized = rgbComponent / 100.0;
        double delinearized = normalized <= 0.0031308
            ? normalized * 12.92
            : (1.055 * Math.Pow(normalized, 1.0 / 2.4)) - 0.055;
        return delinearized * 255.0;
    }

    private static double ChromaticAdaptation(double component)
    {
        double af = Math.Pow(Math.Abs(component), 0.42);
        return MaterialColorMath.Signum(component) * 400.0 * af / (af + 27.13);
    }

    private static double HueOf(double[] linrgb)
    {
        double[] scaledDiscount = MaterialColorMath.MatrixMultiply(linrgb, MaterialColorData.ScaledDiscountFromLinrgb);
        double rA = ChromaticAdaptation(scaledDiscount[0]);
        double gA = ChromaticAdaptation(scaledDiscount[1]);
        double bA = ChromaticAdaptation(scaledDiscount[2]);
        double a = ((11.0 * rA) + (-12.0 * gA) + bA) / 11.0;
        double b = (rA + gA - (2.0 * bA)) / 9.0;
        return Math.Atan2(b, a);
    }

    private static bool AreInCyclicOrder(double a, double b, double c) =>
        SanitizeRadians(b - a) < SanitizeRadians(c - a);

    private static double Intercept(double source, double mid, double target) => (mid - source) / (target - source);

    private static double[] LerpPoint(double[] source, double t, double[] target) =>
    [
        source[0] + ((target[0] - source[0]) * t),
        source[1] + ((target[1] - source[1]) * t),
        source[2] + ((target[2] - source[2]) * t),
    ];

    private static double[] SetCoordinate(double[] source, double coordinate, double[] target, int axis)
    {
        double t = Intercept(source[axis], coordinate, target[axis]);
        return LerpPoint(source, t, target);
    }

    private static bool IsBounded(double x) => x >= 0.0 && x <= 100.0;

    private static double[] NthVertex(double y, int n)
    {
        double kR = MaterialColorData.YFromLinrgb[0];
        double kG = MaterialColorData.YFromLinrgb[1];
        double kB = MaterialColorData.YFromLinrgb[2];
        double coordA = n % 4 <= 1 ? 0.0 : 100.0;
        double coordB = n % 2 == 0 ? 0.0 : 100.0;
        if (n < 4)
        {
            double g = coordA, b = coordB;
            double r = (y - (g * kG) - (b * kB)) / kR;
            return IsBounded(r) ? [r, g, b] : [-1.0, -1.0, -1.0];
        }
        if (n < 8)
        {
            double b = coordA, r = coordB;
            double g = (y - (r * kR) - (b * kB)) / kG;
            return IsBounded(g) ? [r, g, b] : [-1.0, -1.0, -1.0];
        }
        double rr = coordA, gg = coordB;
        double bb = (y - (rr * kR) - (gg * kG)) / kB;
        return IsBounded(bb) ? [rr, gg, bb] : [-1.0, -1.0, -1.0];
    }

    private static double[][] BisectToSegment(double y, double targetHue)
    {
        double[] left = [-1.0, -1.0, -1.0];
        double[] right = left;
        double leftHue = 0.0, rightHue = 0.0;
        bool initialized = false;
        bool uncut = true;
        for (int n = 0; n < 12; n++)
        {
            double[] mid = NthVertex(y, n);
            if (mid[0] < 0)
                continue;
            double midHue = HueOf(mid);
            if (!initialized)
            {
                left = mid;
                right = mid;
                leftHue = midHue;
                rightHue = midHue;
                initialized = true;
                continue;
            }
            if (uncut || AreInCyclicOrder(leftHue, midHue, rightHue))
            {
                uncut = false;
                if (AreInCyclicOrder(leftHue, targetHue, midHue))
                {
                    right = mid;
                    rightHue = midHue;
                }
                else
                {
                    left = mid;
                    leftHue = midHue;
                }
            }
        }
        return [left, right];
    }

    private static double[] Midpoint(double[] a, double[] b) =>
        [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2, (a[2] + b[2]) / 2];

    private static int CriticalPlaneBelow(double x) => (int)Math.Floor(x - 0.5);

    private static int CriticalPlaneAbove(double x) => (int)Math.Ceiling(x - 0.5);

    private static double[] BisectToLimit(double y, double targetHue)
    {
        double[][] segment = BisectToSegment(y, targetHue);
        double[] left = segment[0];
        double leftHue = HueOf(left);
        double[] right = segment[1];
        for (int axis = 0; axis < 3; axis++)
        {
            if (left[axis] == right[axis])
                continue;
            int lPlane, rPlane;
            if (left[axis] < right[axis])
            {
                lPlane = CriticalPlaneBelow(TrueDelinearized(left[axis]));
                rPlane = CriticalPlaneAbove(TrueDelinearized(right[axis]));
            }
            else
            {
                lPlane = CriticalPlaneAbove(TrueDelinearized(left[axis]));
                rPlane = CriticalPlaneBelow(TrueDelinearized(right[axis]));
            }
            for (int i = 0; i < 8; i++)
            {
                if (Math.Abs(rPlane - lPlane) <= 1)
                    break;
                int mPlane = (int)Math.Floor((lPlane + rPlane) / 2.0);
                double midPlaneCoordinate = CriticalPlanes[mPlane];
                double[] mid = SetCoordinate(left, midPlaneCoordinate, right, axis);
                double midHue = HueOf(mid);
                if (AreInCyclicOrder(leftHue, targetHue, midHue))
                {
                    right = mid;
                    rPlane = mPlane;
                }
                else
                {
                    left = mid;
                    leftHue = midHue;
                    lPlane = mPlane;
                }
            }
        }
        return Midpoint(left, right);
    }

    private static double InverseChromaticAdaptation(double adapted)
    {
        double adaptedAbs = Math.Abs(adapted);
        double baseValue = Math.Max(0, 27.13 * adaptedAbs / (400.0 - adaptedAbs));
        return MaterialColorMath.Signum(adapted) * Math.Pow(baseValue, 1.0 / 0.42);
    }

    private static int FindResultByJ(double hueRadians, double chroma, double y)
    {
        double j = Math.Sqrt(y) * 11.0;
        MaterialViewingConditions viewingConditions = MaterialViewingConditions.Default;
        double tInnerCoeff = 1 / Math.Pow(1.64 - Math.Pow(0.29, viewingConditions.N), 0.73);
        double eHue = 0.25 * (Math.Cos(hueRadians + 2.0) + 3.8);
        double p1 = eHue * (50000.0 / 13.0) * viewingConditions.Nc * viewingConditions.Ncb;
        double hSin = Math.Sin(hueRadians);
        double hCos = Math.Cos(hueRadians);
        for (int iterationRound = 0; iterationRound < 5; iterationRound++)
        {
            double jNormalized = j / 100.0;
            double alpha = chroma == 0.0 || j == 0.0 ? 0.0 : chroma / Math.Sqrt(jNormalized);
            double t = Math.Pow(alpha * tInnerCoeff, 1.0 / 0.9);
            double ac = viewingConditions.Aw * Math.Pow(jNormalized, 1.0 / viewingConditions.C / viewingConditions.Z);
            double p2 = ac / viewingConditions.Nbb;
            double gamma = 23.0 * (p2 + 0.305) * t / ((23.0 * p1) + (11.0 * t * hCos) + (108.0 * t * hSin));
            double a = gamma * hCos;
            double b = gamma * hSin;
            double rA = ((460.0 * p2) + (451.0 * a) + (288.0 * b)) / 1403.0;
            double gA = ((460.0 * p2) - (891.0 * a) - (261.0 * b)) / 1403.0;
            double bA = ((460.0 * p2) - (220.0 * a) - (6300.0 * b)) / 1403.0;
            double rCScaled = InverseChromaticAdaptation(rA);
            double gCScaled = InverseChromaticAdaptation(gA);
            double bCScaled = InverseChromaticAdaptation(bA);
            double[] linrgb = MaterialColorMath.MatrixMultiply(
                [rCScaled, gCScaled, bCScaled], MaterialColorData.LinrgbFromScaledDiscount);
            if (linrgb[0] < 0 || linrgb[1] < 0 || linrgb[2] < 0)
                return 0;
            double kR = MaterialColorData.YFromLinrgb[0];
            double kG = MaterialColorData.YFromLinrgb[1];
            double kB = MaterialColorData.YFromLinrgb[2];
            double fnj = (kR * linrgb[0]) + (kG * linrgb[1]) + (kB * linrgb[2]);
            if (fnj <= 0)
                return 0;
            if (iterationRound == 4 || Math.Abs(fnj - y) < 0.002)
            {
                if (linrgb[0] > 100.01 || linrgb[1] > 100.01 || linrgb[2] > 100.01)
                    return 0;
                return MaterialColorMath.ArgbFromLinrgb(linrgb);
            }
            j -= (fnj - y) * j / (2 * fnj);
        }
        return 0;
    }

    internal static int SolveToInt(double hueDegrees, double chroma, double lstar)
    {
        if (chroma < 0.0001 || lstar < 0.0001 || lstar > 99.9999)
            return MaterialColorMath.ArgbFromLstar(lstar);
        hueDegrees = MaterialColorMath.SanitizeDegrees(hueDegrees);
        double hueRadians = hueDegrees / 180 * Math.PI;
        double y = MaterialColorMath.YFromLstar(lstar);
        int exactAnswer = FindResultByJ(hueRadians, chroma, y);
        if (exactAnswer != 0)
            return exactAnswer;
        double[] linrgb = BisectToLimit(y, hueRadians);
        return MaterialColorMath.ArgbFromLinrgb(linrgb);
    }
}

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

    internal static bool IsBlue(double hue) => hue >= 250 && hue < 270;

    internal static bool IsYellow(double hue) => hue >= 105 && hue < 125;

    internal static bool IsCyan(double hue) => hue >= 170 && hue < 207;
}

// A C# port of material-color-utilities (https://github.com/material-foundation/material-color-utilities) at commit
// dd62982dfdefdfc9232ce8d76e122fb1c6d188ae: java/hct/HctSolver.java. Copyright 2021 Google LLC, licensed under the
// Apache License, Version 2.0 (http://www.apache.org/licenses/LICENSE-2.0). This file is a modified translation of
// that source, not the original: the code is translated to C# ; its constant tables are in MaterialColorData.

namespace Fuju.Material;

/// <summary>Solves the HCT equation for a tone, hue and chroma.</summary>
internal static class MaterialHctSolver
{
    // Source: java/hct/HctSolver.java, HctSolver: every function below is the function of the same name there.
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

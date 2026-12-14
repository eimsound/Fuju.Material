// A C# port of material-color-utilities (https://github.com/material-foundation/material-color-utilities) at commit
// dd62982dfdefdfc9232ce8d76e122fb1c6d188ae: java/dynamiccolor/ContrastCurve.java. Copyright 2023 Google LLC, licensed
// under the Apache License, Version 2.0 (http://www.apache.org/licenses/LICENSE-2.0). This file is a modified
// translation of that source, not the original: the class is a struct here.

namespace Fuju.Material;

/// <summary>A contrast requirement at the four contrast-level stops.</summary>
internal readonly struct MaterialContrastCurve
{
    // Source: java/dynamiccolor/ContrastCurve.java, ContrastCurve and ContrastCurve.get.
    private readonly double _low;
    private readonly double _normal;
    private readonly double _medium;
    private readonly double _high;

    internal MaterialContrastCurve(double low, double normal, double medium, double high)
    {
        _low = low;
        _normal = normal;
        _medium = medium;
        _high = high;
    }

    internal double Get(double contrastLevel)
    {
        if (contrastLevel <= -1.0)
            return _low;
        if (contrastLevel < 0.0)
            return MaterialColorMath.Lerp(_low, _normal, (contrastLevel + 1) / 1);
        if (contrastLevel < 0.5)
            return MaterialColorMath.Lerp(_normal, _medium, contrastLevel / 0.5);
        if (contrastLevel < 1.0)
            return MaterialColorMath.Lerp(_medium, _high, (contrastLevel - 0.5) / 0.5);
        return _high;
    }
}

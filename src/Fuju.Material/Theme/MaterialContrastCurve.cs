// The values transcribed here are from material-color-utilities, Copyright 2025 Google LLC, and the
// androidx.compose.material3 colour scheme, Copyright (C) 2021 The Android Open Source Project, both
// licensed under the Apache License 2.0.



namespace Fuju.Material;

/// <summary>A contrast requirement at the four contrast-level stops.</summary>
internal readonly struct MaterialContrastCurve
{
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

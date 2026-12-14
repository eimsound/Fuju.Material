// A C# port of material-color-utilities (https://github.com/material-foundation/material-color-utilities) at commit
// dd62982dfdefdfc9232ce8d76e122fb1c6d188ae: java/dynamiccolor/Variant.java. Copyright 2022 Google LLC, licensed under
// the Apache License, Version 2.0 (http://www.apache.org/licenses/LICENSE-2.0). This file is a modified translation
// of that source, not the original: only the two variants this package generates are listed.

namespace Fuju.Material;

/// <summary>Which material-color-utilities variant a scheme was generated as; the spec's role tones branch on it.</summary>
internal enum MaterialDynamicVariant
{
    // Source: java/dynamiccolor/Variant.java, Variant.EXPRESSIVE and Variant.TONAL_SPOT.
    /// <summary>The Expressive variant, whose tones keep a theme vivid.</summary>
    Expressive,

    /// <summary>The TonalSpot variant, Material You's own, whose tones keep the seed's hue and a calm neutral.</summary>
    TonalSpot,
}



namespace Fuju.Material;

/// <summary>Which material-color-utilities variant a scheme was generated as; the spec's role tones branch on it.</summary>
internal enum MaterialDynamicVariant
{
    /// <summary>The Expressive variant, whose tones keep a theme vivid.</summary>
    Expressive,

    /// <summary>The TonalSpot variant, Material You's own, whose tones keep the seed's hue and a calm neutral.</summary>
    TonalSpot,
}

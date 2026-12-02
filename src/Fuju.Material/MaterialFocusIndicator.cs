namespace Fuju.Material;

/// <summary>How a Material component shows keyboard focus.</summary>
public enum MaterialFocusIndicator : byte
{
    /// <summary>
    /// A focus state layer: the content colour at <see cref="MaterialStateLayer.Focus"/> (0.10) over the whole shape.
    /// This is androidx.compose.material3 1.5.0's default (<c>RippleDefaults.OpacityFocusThemeConfiguration</c>).
    /// </summary>
    Opacity = 0,

    /// <summary>
    /// The Expressive inset ring: a two-tone ring drawn inside the shape, a 2 px band of
    /// <see cref="MaterialColors.Secondary"/> at the edge over a 3 px band of <see cref="MaterialColors.OnSecondary"/>
    /// starting 1 px in. This is <c>RippleThemeConfiguration.Focus.InsetRing</c> of material3 1.5.0.
    /// </summary>
    InsetRing = 1,
}

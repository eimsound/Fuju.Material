using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The elevation a shaped control casts in each of its states, as Compose's <c>CardElevation</c> lists them.</summary>
internal readonly struct MaterialShapeElevations
{
    /// <summary>Creates the elevations of the five states.</summary>
    public MaterialShapeElevations(Elevation rest, Elevation hovered, Elevation focused, Elevation pressed, Elevation disabled)
    {
        Rest = rest;
        Hovered = hovered;
        Focused = focused;
        Pressed = pressed;
        Disabled = disabled;
    }

    /// <summary>At rest.</summary>
    public Elevation Rest { get; }

    /// <summary>While the pointer is over it.</summary>
    public Elevation Hovered { get; }

    /// <summary>While it shows keyboard focus.</summary>
    public Elevation Focused { get; }

    /// <summary>While it is pressed.</summary>
    public Elevation Pressed { get; }

    /// <summary>While it is disabled.</summary>
    public Elevation Disabled { get; }

    /// <summary>One elevation in every state, for a control whose shadow does not answer interaction.</summary>
    public static MaterialShapeElevations Fixed(Elevation elevation) =>
        new(elevation, elevation, elevation, elevation, elevation);
}

using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;


/// <summary>
/// The geometry Compose Material 3 lays a slider out with, in the drawing order of one axis: a discrete value sits on
/// the grid inset by the track's corner size, and the stop marks sit <c>corner</c> inside the ends.
/// </summary>
internal static class MaterialSliderGeometry
{
    /// <summary>The position of a fraction along the axis, between 0 and <paramref name="length"/>.</summary>
    internal static float Along(float fraction, int steps, float length, float corner)
    {
        // Slider.kt: a discrete value between the first and the last step travels the track inside its corners.
        bool inset = steps > 0 && fraction > 0 && fraction < 1;
        return inset ? corner + (fraction * MathF.Max(0, length - (2 * corner))) : fraction * length;
    }

    /// <summary>
    /// The position of a tick along the axis. Compose spreads the ticks over the track inside its corners for every
    /// step, the first and last included, where a handle at the first or last step sits on the track's own end.
    /// </summary>
    internal static float Tick(float fraction, float length, float corner) =>
        corner + (fraction * MathF.Max(0, length - (2 * corner)));

    /// <summary>Measures a child tightly and places it, the way both sliders lay their parts out.</summary>
    internal static void Place(LayoutChild child, float x, float y, float width, float height)
    {
        child.Measure(Constraints.Tight(new Size(MathF.Max(0, width), MathF.Max(0, height))));
        child.Place(x, y);
    }

    /// <summary>The radii of a segment: the track corner at an end of the track, the inside corner towards a handle.</summary>
    internal static CornerRadii Radii(bool startIsTrackEnd, bool endIsTrackEnd, float alongLength, float thickness,
        bool vertical, float corner, float insideCorner)
    {
        float limit = MathF.Min(alongLength, thickness) / 2;
        float start = MathF.Min(startIsTrackEnd ? corner : insideCorner, limit);
        float end = MathF.Min(endIsTrackEnd ? corner : insideCorner, limit);
        return vertical ? new CornerRadii(start, start, end, end) : new CornerRadii(start, end, end, start);
    }
}

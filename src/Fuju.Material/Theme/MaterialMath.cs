using Fuju.Graphics;

namespace Fuju.Material;

/// <summary>The numeric helpers the package's drawing shares, so one interpolation means the same thing everywhere.</summary>
internal static class MaterialMath
{
    /// <summary>The value a fraction of the way from one number to another.</summary>
    internal static float Lerp(float from, float to, float amount) => from + ((to - from) * amount);

    /// <summary>The point a fraction of the way from one point to another.</summary>
    internal static Point Lerp(Point from, Point to, float amount) =>
        new(Lerp(from.X, to.X, amount), Lerp(from.Y, to.Y, amount));
}

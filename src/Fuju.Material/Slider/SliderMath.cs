using System.Numerics;
using Fuju.Animation;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;


internal static class SliderMath
{
    public static double Snap(double value, double minimum, double maximum, int steps)
    {
        value = Math.Clamp(value, minimum, maximum);
        if (steps <= 0)
            return value;
        double interval = (maximum - minimum) / (steps + 1);
        return Math.Clamp(
            minimum + (Math.Round((value - minimum) / interval, MidpointRounding.AwayFromZero) * interval),
            minimum, maximum);
    }
}

using System.Numerics;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Platform;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The bar's row of destinations, which is also where the destinations' springs are resolved.</summary>
/// <remarks>
/// A destination's indicator owns its own motion and ticks it, so this only lays the bar out; it stays a node of its own
/// so the bar has one root to hand back.
/// </remarks>
internal sealed class MaterialNavigationBarMotionHost : Layout
{
    public MaterialNavigationBarMotionHost(Node content)
    {
        ArgumentNullException.ThrowIfNull(content);
        AddChild(content);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size measured = children[0].Measure(constraints);
        Size size = constraints.Constrain(measured);
        children[0].Measure(Constraints.Tight(size));
        children[0].Place(0, 0);
        return size;
    }
}

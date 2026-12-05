using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;

namespace Fuju.Material;

/// <summary>
/// Drives a destination's ripple from the destination's own press and keyboard state: a pointer press ripples from
/// where it landed, a key press from the middle, and a destination that becomes disabled cancels it.
/// </summary>
/// <remarks>
/// The bar, the rail and the drawer each wrap their indicator in a <see cref="MaterialRipple"/> clipped to the pill while
/// the whole destination stays the click target, so all three need the same bridging and share this one.
/// </remarks>
internal sealed class MaterialNavigationItemPress(Node item, Node surface, MaterialRipple ripple) : Node
{
    private Point? _origin;
    private bool _pressed;

    internal void PointerPressed(PointerEventArgs e)
    {
        if (e.Handled || e.Button != PointerButton.Primary)
            return;
        Point origin = e.Position;
        for (Node? current = surface; current is not null && current != item; current = current.Parent)
            origin = new Point(origin.X - current.Bounds.X, origin.Y - current.Bounds.Y);
        _origin = origin;
    }

    protected override void OnStateSourceChanged()
    {
        NodeInteraction state = item.GetInteraction();
        bool pressed = item.IsEffectivelyEnabled && state.IsPressed;
        if (pressed == _pressed)
            return;
        _pressed = pressed;
        if (pressed)
        {
            Point centre = new(surface.Bounds.Width / 2, surface.Bounds.Height / 2);
            ripple.Press(state.IsKeyPressed ? centre : _origin ?? centre);
        }
        else if (item.IsEffectivelyEnabled)
        {
            ripple.Release();
        }
        else
        {
            ripple.Cancel();
        }

        _origin = null;
    }
}

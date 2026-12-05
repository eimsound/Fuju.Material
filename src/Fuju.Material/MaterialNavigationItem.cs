using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;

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

/// <summary>The parts a navigation destination's family supplies to <see cref="MaterialNavigationItem.Destination"/>.</summary>
internal readonly struct MaterialNavigationItemLook
{
    /// <summary>
    /// The family's destination style, or <see langword="null"/> when the family styles its own root another way.
    /// </summary>
    public Style? Item { get; init; }

    /// <summary>
    /// The family's disabled style, applied over <see cref="Item"/>, or <see langword="null"/> when its item style already
    /// carries the disabled treatment.
    /// </summary>
    public Style? Disabled { get; init; }

    /// <summary>
    /// The ripple clipped to the destination's indicator, or <see langword="null"/> for a family that shows its press
    /// through the item style alone.
    /// </summary>
    public MaterialRipple? Ripple { get; init; }

    /// <summary>The node the ripple is drawn on, which a press is measured against; required with <see cref="Ripple"/>.</summary>
    public Node? Surface { get; init; }
}

internal static class MaterialNavigationItem
{
    /// <summary>
    /// Finishes a destination the way all three navigation families do it: it is one tab of the group, it becomes a
    /// selectable with the family's disabled treatment, it carries the destination's name, and its press drives the
    /// indicator's ripple.
    /// </summary>
    /// <param name="item">The destination's root, which becomes the tab.</param>
    /// <param name="look">The family's style, ripple and the surface the ripple is drawn on.</param>
    /// <param name="selected">Whether it is the chosen destination; tracked.</param>
    /// <param name="onSelected">Runs when the reader chooses it.</param>
    /// <param name="isEnabled">Whether it can be chosen; tracked.</param>
    /// <param name="name">The destination's name for assistive technology.</param>
    /// <returns>The destination, for the family's own layout to place.</returns>
    public static Node Destination(Node item, MaterialNavigationItemLook look, Func<bool> selected, Action onSelected,
        Func<bool> isEnabled, string name)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(onSelected);
        ArgumentNullException.ThrowIfNull(isEnabled);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (look.Item is { } style)
            item.Style(style);
        if (look.Disabled is { } disabled)
            item.Style(disabled);
        item.Selectable(selected, onSelected, enterSelects: true)
            .Enabled(isEnabled)
            .Role(SemanticRole.Tab)
            .Semantics(s => s.Name(name));
        if (look.Ripple is { } ripple && look.Surface is { } surface)
        {
            var press = new MaterialNavigationItemPress(item, surface, ripple);
            item.OnPointerPressed(press.PointerPressed);
            item.AddInteractionFollower(press);
        }

        return item;
    }
}

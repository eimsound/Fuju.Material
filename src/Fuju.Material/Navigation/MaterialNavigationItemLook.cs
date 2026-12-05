using Fuju.Styling;

namespace Fuju.Material;

/// <summary>The parts a navigation destination's family supplies to <see cref="MaterialNavigationItem.Destination"/>.</summary>
internal readonly struct MaterialNavigationItemLook
{
    /// <summary>
    /// The family's destination style as a factory, so a row whose look follows the selection keeps following it, or
    /// <see langword="null"/> when the family styles its own root another way.
    /// </summary>
    public Func<Style>? Item { get; init; }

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

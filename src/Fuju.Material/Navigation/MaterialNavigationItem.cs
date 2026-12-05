using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Styling;

namespace Fuju.Material;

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

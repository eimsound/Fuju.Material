using System.Runtime.CompilerServices;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 factories for the core's anchored menu flyout and its MaterialMenuPresenter rendering.</summary>
/// <remarks>
/// A menu attached without a variant is Menu.kt's <c>DropdownMenu</c> of <c>DropdownMenuItem(text, onClick, …)</c>, as
/// every menu the core opens is while <see cref="MaterialDesign"/> is installed. A menu attached with a
/// <see cref="Variant"/> is the expressive <c>DropdownMenuPopup</c>, as GroupedMenuSample builds it: each separator starts
/// another <c>DropdownMenuGroup</c>, shaped by <c>MenuDefaults.groupShape(index, count)</c> and
/// <c>MenuDefaults.GroupSpacing</c> from the next; the items of a group take the shapes of
/// <c>MenuDefaults.itemShape(index, count)</c>, and a toggle or radio entry is a <c>CheckableDropdownMenuItem</c> or
/// <c>SelectableDropdownMenuItem</c>.
/// </remarks>
public static class MaterialMenus
{
    /// <summary>The colours of an expressive menu: MenuDefaults' standard or vibrant group and item colours.</summary>
    public enum Variant
    {
        /// <summary>Surface-container-low with on-surface content.</summary>
        Standard,
        /// <summary>Tertiary-container with on-tertiary-container content.</summary>
        Vibrant
    }
    /// <summary>Attaches a menu to an anchor. Fresh entries are requested each time it opens.</summary>
    public static T Attach<T>(T anchor, Func<MenuEntry[]> entries) where T : Node
    {
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(entries);
        return anchor.MenuFlyout(entries);
    }

    /// <summary>Alias for <see cref="Attach{T}(T,Func{MenuEntry[]})"/>.</summary>
    public static T Create<T>(T anchor, Func<MenuEntry[]> entries) where T : Node => Attach(anchor, entries);

    /// <summary>Attaches an expressive menu in the colours named; its submenus are expressive menus of the same colours.</summary>
    public static T Attach<T>(T anchor, Func<MenuEntry[]> entries, Variant variant) where T : Node
    {
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(entries);
        MaterialMenuKind kind = Kind(variant);
        return anchor.MenuFlyout(() => MaterialMenuItemText.Tag(entries(), kind));
    }

    internal static MaterialMenuKind Kind(Variant variant) => variant switch
    {
        Variant.Standard => MaterialMenuKind.Standard,
        Variant.Vibrant => MaterialMenuKind.Vibrant,
        _ => throw new ArgumentOutOfRangeException(nameof(variant), "Unknown Material menu variant."),
    };

    /// <summary>Creates an action item with an optional leading icon and a tracked enabled state.</summary>
    /// <param name="label">The item's label.</param>
    /// <param name="onClick">What invoking it does; the menu then closes.</param>
    /// <param name="icon">A leading icon, or <see langword="null"/>.</param>
    /// <param name="isEnabled">Whether it is enabled; tracked. <see langword="null"/> for always.</param>
    /// <param name="supporting">
    /// A second line under the label, from Menu.kt's <c>supportingText</c>: bodyMedium under a labelLarge label, in the
    /// label's colour, which makes the row taller than an item without one.
    /// </param>
    /// <param name="trailing">
    /// Text at the item's end, from Menu.kt's <c>trailingContent</c> — a shortcut hint or a count that continues the row.
    /// </param>
    internal static MenuEntry Item(string label, Action onClick, VectorPath? icon = null, Func<bool>? isEnabled = null,
        string? supporting = null, string? trailing = null)
    {
        MenuFlyoutItemEntry entry = MenuFlyoutItem(label, onClick, icon, isEnabled: isEnabled);
        MaterialMenuItemText.Register(entry, supporting, trailing);
        return entry;
    }

    /// <summary>Creates a tracked toggle row.</summary>
    internal static MenuEntry Toggle(string label, Func<bool> isChecked, Action<bool> onChanged, VectorPath? icon = null,
        string? accelerator = null, Func<bool>? isEnabled = null) =>
        ToggleMenuFlyoutItem(label, isChecked, onChanged, icon, accelerator, isEnabled);

    /// <summary>Creates a tracked radio row for a selected value.</summary>
    internal static MenuEntry Radio(string label, Func<bool> isSelected, Action onSelected, VectorPath? icon = null,
        string? accelerator = null, Func<bool>? isEnabled = null) =>
        RadioMenuFlyoutItem(label, isSelected, onSelected, icon, accelerator, isEnabled);

    /// <summary>Creates a separator between menu groups.</summary>
    internal static MenuEntry Separator() => MenuFlyoutSeparator();
}

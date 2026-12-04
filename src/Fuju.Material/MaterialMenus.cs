using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 factories for the core's anchored menu flyout and its MaterialMenuPresenter rendering.</summary>
public static class MaterialMenus
{
    /// <summary>Attaches a menu to an anchor. Fresh entries are requested each time it opens.</summary>
    public static T Attach<T>(T anchor, Func<MenuEntry[]> entries) where T : Node
    {
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(entries);
        return anchor.MenuFlyout(entries);
    }

    /// <summary>Alias for <see cref="Attach{T}(T,Func{MenuEntry[]})"/>.</summary>
    public static T Create<T>(T anchor, Func<MenuEntry[]> entries) where T : Node => Attach(anchor, entries);

    /// <summary>Creates an action item with an optional leading icon and a tracked enabled state.</summary>
    public static MenuEntry Item(string label, Action onClick, VectorPath? icon = null, Func<bool>? isEnabled = null) =>
        MenuFlyoutItem(label, onClick, icon, isEnabled: isEnabled);

    /// <summary>Creates a separator between menu groups.</summary>
    public static MenuEntry Separator() => MenuFlyoutSeparator();
}

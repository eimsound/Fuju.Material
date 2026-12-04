using static Fuju.UI;
using System.Runtime.CompilerServices;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3 factories for the core's anchored menu flyout and its MaterialMenuPresenter rendering.</summary>
public static class MaterialMenus
{
    /// <summary>The container treatment for an expressive menu.</summary>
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

    /// <summary>Attaches a single-level expressive menu. The default keeps Attach's standard core behavior.</summary>
    public static T Attach<T>(T anchor, Func<MenuEntry[]> entries, Variant variant) where T : Node
    {
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(entries);
        if ((int)variant != (int)Variant.Standard && (int)variant != (int)Variant.Vibrant)
            throw new ArgumentOutOfRangeException(nameof(variant), "Unknown Material menu variant.");
        anchor.MenuFlyout(entries);
        if (MenuBehaviour.Of(anchor)?.Popup is { } popup)
            MaterialMenuStyles.Register(popup, variant);
        return anchor;
    }

    /// <summary>Creates an action item with an optional leading icon and a tracked enabled state.</summary>
    /// <param name="label">The item's label.</param>
    /// <param name="onClick">What invoking it does; the menu then closes.</param>
    /// <param name="icon">A leading icon, or <see langword="null"/>.</param>
    /// <param name="isEnabled">Whether it is enabled; tracked. <see langword="null"/> for always.</param>
    /// <param name="supporting">
    /// A second line under the label, from Menu.kt's <c>supportingText</c>: bodyMedium under a labelLarge label, which
    /// makes the row taller than an item without one.
    /// </param>
    /// <param name="trailing">
    /// Text at the item's end, from Menu.kt's <c>trailingContent</c> — a shortcut hint or a count that continues the row.
    /// </param>
    public static MenuEntry Item(string label, Action onClick, VectorPath? icon = null, Func<bool>? isEnabled = null,
        string? supporting = null, string? trailing = null)
    {
        MenuFlyoutItemEntry entry = MenuFlyoutItem(label, onClick, icon, isEnabled: isEnabled);
        MaterialMenuItemText.Register(entry, supporting, trailing);
        return entry;
    }

    /// <summary>Creates a tracked toggle row.</summary>
    public static MenuEntry Toggle(string label, Func<bool> isChecked, Action<bool> onChanged, VectorPath? icon = null,
        string? accelerator = null, Func<bool>? isEnabled = null) =>
        ToggleMenuFlyoutItem(label, isChecked, onChanged, icon, accelerator, isEnabled);

    /// <summary>Creates a tracked radio row for a selected value.</summary>
    public static MenuEntry Radio(string label, Func<bool> isSelected, Action onSelected, VectorPath? icon = null,
        string? accelerator = null, Func<bool>? isEnabled = null) =>
        RadioMenuFlyoutItem(label, isSelected, onSelected, icon, accelerator, isEnabled);

    /// <summary>Creates a separator between menu groups.</summary>
    public static MenuEntry Separator() => MenuFlyoutSeparator();
}

/// <summary>
/// The second line and the trailing text a Material menu item may carry. The core entry holds a label, an icon and an
/// accelerator, so the extra lines are kept beside it, keyed by the entry the Material factory created.
/// </summary>
internal static class MaterialMenuItemText
{
    private static readonly ConditionalWeakTable<MenuEntry, Extras> s_extras = new();

    internal sealed class Extras(string? supporting, string? trailing)
    {
        internal string? Supporting { get; } = supporting;
        internal string? Trailing { get; } = trailing;
    }

    internal static void Register(MenuEntry entry, string? supporting, string? trailing)
    {
        if (supporting is null && trailing is null)
            return;
        s_extras.Remove(entry);
        s_extras.Add(entry, new Extras(supporting, trailing));
    }

    internal static bool TryGet(MenuEntry entry, out string? supporting, out string? trailing)
    {
        if (s_extras.TryGetValue(entry, out Extras? extras))
        {
            supporting = extras.Supporting;
            trailing = extras.Trailing;
            return true;
        }

        supporting = null;
        trailing = null;
        return false;
    }
}

internal static class MaterialMenuStyles
{
    private static readonly ConditionalWeakTable<PopupNode, VariantBox> s_variants = new();
    internal sealed class VariantBox(MaterialMenus.Variant value) { internal MaterialMenus.Variant Value { get; } = value; }
    internal static void Register(PopupNode popup, MaterialMenus.Variant variant)
    {
        s_variants.Remove(popup);
        s_variants.Add(popup, new VariantBox(variant));
    }
    internal static bool TryGet(PopupNode popup, out MaterialMenus.Variant variant)
    {
        if (s_variants.TryGetValue(popup, out var box)) { variant = box.Value; return true; }
        variant = default; return false;
    }
    private static Style? s_standard, s_vibrant;
    internal static Style Standard => s_standard ??= Make(MaterialColors.SurfaceContainerLow, MaterialColors.OnSurface);
    internal static Style Vibrant => s_vibrant ??= Make(MaterialColors.TertiaryContainer, MaterialColors.OnTertiaryContainer);
    private static Style Make(ColorToken background, ColorToken foreground)
    {
        var style = new Style().Background(background).Foreground(foreground).CornerRadius(MaterialShapes.Medium).Elevation(ThemeElevation.Popup);
        style.Freeze();
        return style;
    }
}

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
    public static MenuEntry Item(string label, Action onClick, VectorPath? icon = null, Func<bool>? isEnabled = null) =>
        MenuFlyoutItem(label, onClick, icon, isEnabled: isEnabled);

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

using System.Runtime.CompilerServices;

namespace Fuju.Material;

/// <summary>
/// What a Material menu item carries beyond the core's entry: its second line and trailing text, and the menu it is drawn
/// for. The core entry holds a label, an icon and an accelerator, so the rest is kept beside the entry.
/// </summary>
internal static class MaterialMenuItemText
{
    private static readonly ConditionalWeakTable<MenuEntry, MaterialMenuItemContent> s_content = new();

    internal static void Register(MenuEntry entry, string? supporting, string? trailing)
    {
        if (supporting is null && trailing is null)
            return;
        MaterialMenuItemContent content = s_content.GetOrCreateValue(entry);
        content.Supporting = supporting;
        content.Trailing = trailing;
    }

    /// <summary>
    /// Marks the entries of one menu, and of its submenus, with the menu they are drawn for and each item's place in it,
    /// as <c>MenuDefaults.itemShape(index, count)</c> takes them.
    /// </summary>
    internal static MenuEntry[] Tag(MenuEntry[] entries, MaterialMenuKind kind, bool exposedDropdown = false)
    {
        ArgumentNullException.ThrowIfNull(entries);
        int count = 0;
        foreach (MenuEntry entry in entries)
        {
            if (IsItem(entry))
                count++;
        }

        int index = 0;
        foreach (MenuEntry entry in entries)
        {
            if (!IsItem(entry))
                continue;
            MaterialMenuItemContent content = s_content.GetOrCreateValue(entry);
            content.Kind = kind;
            content.ExposedDropdown = exposedDropdown;
            content.Index = index++;
            content.Count = count;
            if (entry is MenuFlyoutSubItemEntry sub)
                Tag(sub.Items, kind);
        }

        return entries;
    }

    internal static MaterialMenuItemContent? TryGet(MenuEntry entry) =>
        s_content.TryGetValue(entry, out MaterialMenuItemContent? content) ? content : null;

    private static bool IsItem(MenuEntry entry) => entry is not (MenuFlyoutSeparatorEntry or MenuFlyoutHeaderEntry);
}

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
    /// Marks the entries of one menu, and of its submenus, with the menu they are drawn for and each item's place, as
    /// <c>MenuDefaults.itemShape(index, count)</c> takes them: in an expressive menu its place in its group (the items
    /// between two separators), as GroupedMenuSample shapes them; in an exposed dropdown its place in the whole list.
    /// </summary>
    /// <returns>
    /// The entries, or a copy in which a submenu whose entries a function makes is replaced by one that marks them when
    /// it opens. The function is not called before then: such submenus may nest without end.
    /// </returns>
    internal static MenuEntry[] Tag(MenuEntry[] entries, MaterialMenuKind kind, bool exposedDropdown = false)
    {
        ArgumentNullException.ThrowIfNull(entries);
        MenuEntry[] tagged = entries;
        int start = 0;
        while (start < entries.Length)
        {
            int end = start;
            int count = 0;
            for (; end < entries.Length; end++)
            {
                if (!exposedDropdown && entries[end] is MenuFlyoutSeparatorEntry)
                    break;
                if (IsItem(entries[end]))
                    count++;
            }

            int index = 0;
            for (int i = start; i < end; i++)
            {
                MenuEntry entry = entries[i];
                if (!IsItem(entry))
                    continue;
                if (entry is MenuFlyoutSubItemEntry sub && TagSubMenu(sub, kind) is var marked && marked != sub)
                {
                    if (tagged == entries)
                        tagged = [.. entries];
                    tagged[i] = entry = marked;
                }

                MaterialMenuItemContent content = s_content.GetOrCreateValue(entry);
                content.Kind = kind;
                content.ExposedDropdown = exposedDropdown;
                content.Index = index++;
                content.Count = count;
            }

            start = end + 1;
        }

        return tagged;
    }

    private static MenuFlyoutSubItemEntry TagSubMenu(MenuFlyoutSubItemEntry sub, MaterialMenuKind kind)
    {
        MenuFlyoutSubItemEntry marked;
        if (sub.ItemsSource is { } source)
        {
            marked = UI.MenuFlyoutSubItem(sub.TextContent, () => Tag(source(), kind), sub.IconContent, sub.IsEnabled);
        }
        else
        {
            MenuEntry[] items = sub.Items;
            MenuEntry[] tagged = Tag(items, kind);
            if (tagged == items)
                return sub;
            marked = UI.MenuFlyoutSubItem(sub.TextContent, sub.IconContent, sub.IsEnabled, tagged);
        }

        marked.ConfigureContainer = sub.ConfigureContainer;
        return sub.Shortcut is { } chord ? marked.WithShortcut(chord) : marked;
    }

    internal static MaterialMenuItemContent? TryGet(MenuEntry entry) =>
        s_content.TryGetValue(entry, out MaterialMenuItemContent? content) ? content : null;

    private static bool IsItem(MenuEntry entry) => entry is not (MenuFlyoutSeparatorEntry or MenuFlyoutHeaderEntry);
}

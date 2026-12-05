using System.Runtime.CompilerServices;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The second line and the trailing text a Material menu item carries. The core entry holds a label, an icon and an
/// accelerator, so the extra lines are kept beside the entry the factory made.
/// </summary>
internal static class MaterialMenuItemText
{
    private static readonly ConditionalWeakTable<MenuEntry, MaterialMenuItemContent> s_content = new();

    internal static void Register(MenuEntry entry, string? supporting, string? trailing)
    {
        if (supporting is null && trailing is null)
            return;
        s_content.Remove(entry);
        s_content.Add(entry, new MaterialMenuItemContent(supporting, trailing));
    }

    internal static MaterialMenuItemContent? TryGet(MenuEntry entry) =>
        s_content.TryGetValue(entry, out MaterialMenuItemContent? content) ? content : null;
}

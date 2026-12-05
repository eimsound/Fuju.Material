using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Creates primary and secondary Material 3 tab rows.</summary>
public static class MaterialTabRow
{
    /// <summary>Builds a labeled tab row. Selection is externally owned and updates through <paramref name="onSelected"/>.</summary>
    internal static Node Create(Func<int> selectedIndex, Action<int> onSelected, MaterialTab[] tabs,
        MaterialTabKind kind = MaterialTabKind.Primary, MaterialTabLayout layout = MaterialTabLayout.Fixed,
        string accessibleName = "Tabs")
    {
        ArgumentNullException.ThrowIfNull(selectedIndex);
        ArgumentNullException.ThrowIfNull(onSelected);
        ArgumentNullException.ThrowIfNull(tabs);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        if (tabs.Length == 0)
            throw new ArgumentException("At least one tab is required.", nameof(tabs));

        Node[] items = new Node[tabs.Length];
        MaterialTabRowLayoutNode? row = null;
        for (int i = 0; i < tabs.Length; i++)
        {
            MaterialTab tab = tabs[i] ?? throw new ArgumentException("Tab entries cannot be null.", nameof(tabs));
            ArgumentException.ThrowIfNullOrWhiteSpace(tab.Label);
            int index = i;
            Node label = tab.Icon is null ? Text(tab.Label) : Row(tab.Icon, Text(tab.Label)).AlignItems(Align.Center).Gap(8);
            Node? item = null;
            item = Column(Stack(label).Grow().AlignItems(Align.Center).Padding(start: 12, end: 12))
                .MinHeight(48).AlignItems(Align.Stretch)
                .Foreground(() => selectedIndex() == index
                    ? kind == MaterialTabKind.Primary ? MaterialColors.Primary : MaterialColors.OnSurface
                    : MaterialColors.OnSurfaceVariant)
                .Style(() => MaterialTabRowStyles.Tab(selectedIndex() == index, kind))
                .Selectable(() => selectedIndex() == index, () =>
                {
                    onSelected(index);
                    row?.RefreshSelection();
                    Scroller.BringIntoView(item!);
                })
                .Role(SemanticRole.Tab).AccessibleName(tab.Label).Enabled(tab.IsEnabled)
                .OnControlKeyDown(e =>
                {
                    if (e.Kind != KeyEventKind.Down || e.Handled || !tab.IsEnabled)
                        return;
                    int step = e.Key.Named switch
                    {
                        NamedKey.ArrowRight => item!.IsRightToLeft ? -1 : 1,
                        NamedKey.ArrowLeft => item!.IsRightToLeft ? 1 : -1,
                        _ => 0,
                    };
                    if (step == 0)
                        return;
                    int next = index;
                    for (int n = 0; n < tabs.Length; n++)
                    {
                        next = (next + step + tabs.Length) % tabs.Length;
                        if (!tabs[next].IsEnabled)
                            continue;
                        onSelected(next);
                        row?.RefreshSelection();
                        items[next].Focus();
                        Scroller.BringIntoView(items[next]);
                        break;
                    }
                    e.Handled = true;
                }, first: true);
            items[i] = item;
        }

        MaterialTabRowLayoutNode content = new(selectedIndex, items, kind, layout);
        row = content;
        content.Role(SemanticRole.TabList).AccessibleName(accessibleName).Background(MaterialColors.Surface);
        return layout == MaterialTabLayout.Fixed
            ? content
            : ScrollView(content, ScrollAxes.Horizontal).ScrollBars(false).Clip();
    }
}

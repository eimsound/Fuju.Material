using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Creates standard and short Material 3 navigation bars.</summary>
public static class MaterialNavigationBar
{
    // The reference's measurements for this control: fixed values, so they sit here rather than in the styles,
    // which draw with them. Each names the token it comes from.
    /// <summary>
    /// The bar's container height, from NavigationBarTokens.ContainerHeight: the short bar's own, and the baseline the
    /// other measurements are taken against.
    /// </summary>
    public const float ContainerHeight = 64;

    /// <summary>The expressive bar's taller container, from NavigationBarTokens.TallContainerHeight.</summary>
    public const float TallContainerHeight = 80;

    /// <summary>Creates the standard bar: vertically stacked icon and label, with selected indicator and single selection.</summary>
    internal static Node Create(Func<int> selectedIndex, Action<int> onSelected, MaterialNavigationEntry[] entries,
        bool alwaysShowLabel = true, string accessibleName = "Primary navigation") =>
        Reactive.Untracked(() => Build(selectedIndex, onSelected, entries, false, alwaysShowLabel,
            MaterialNavigationIconPosition.Top, MaterialShortNavigationArrangement.EqualWeight, accessibleName));
    /// <summary>Creates the short bar with top or start-positioned icons and equal-weight or centered arrangement.</summary>
    internal static Node CreateShort(Func<int> selectedIndex, Action<int> onSelected, MaterialNavigationEntry[] entries,
        MaterialNavigationIconPosition iconPosition = MaterialNavigationIconPosition.Top,
        MaterialShortNavigationArrangement arrangement = MaterialShortNavigationArrangement.EqualWeight,
        string accessibleName = "Primary navigation") =>
        Reactive.Untracked(() => Build(selectedIndex, onSelected, entries, true, true, iconPosition, arrangement,
            accessibleName));

    private static Node Build(Func<int> selected, Action<int> select, MaterialNavigationEntry[] entries, bool shortBar, bool alwaysLabel,
        MaterialNavigationIconPosition position, MaterialShortNavigationArrangement arrangement, string name)
    {
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(select);
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (entries.Length == 0)
        {
            throw new ArgumentException("A navigation bar needs at least one destination.", nameof(entries));
        }
        RadioGroup group = RadioGroup.Vertical();
        var items = new List<Node>(entries.Length);
        for (int i = 0; i < entries.Length; i++)
        {
            MaterialNavigationEntry entry = entries[i] ?? throw new ArgumentException("Destinations cannot be null.", nameof(entries));
            int index = i;
            Node icon = entry.Icon is { } path ? Icon(path).Width(24).Height(24) : Stack().Width(24).Height(24);
            TextNode label = Text(entry.Label).TextStyle(MaterialTypography.LabelMedium).MaxLines(1)
                .Foreground(() => selected() == index ? MaterialColors.Secondary : MaterialNavigationBarStyles.InactiveColor);
            float indicatorHeight = position == MaterialNavigationIconPosition.Start ? 40 : 32;
            StackLayout indicator = Stack().Width(56).Height(indicatorHeight).AlignItems(Align.Center);
            var indicatorNode = new MaterialNavigationBarIndicatorNode(indicatorHeight, index, () => selected() == index);
            indicator.Add(indicatorNode);
            // NavigationBar.kt's IndicatorRipple: the indication is clipped to the 56 by 32 indicator, while the whole
            // item stays the click target, so the ripple and the focus ring are the pill rather than the item.
            var ripple = new MaterialRipple(MaterialNavigationBarStyles.SelectedColor, MaterialCorners.Full)
            {
                ContentColorSource = () => selected() == index ? MaterialNavigationBarStyles.SelectedColor : MaterialNavigationBarStyles.InactiveColor,
            };
            Node iconBox = Stack(icon).AlignItems(Align.Center).Width(56).Height(indicatorHeight);
            var shell = Stack();
            Node surface = ripple.Wrap(iconBox, shell);
            indicator.Add(surface);
            if (!alwaysLabel && position == MaterialNavigationIconPosition.Top)
                indicator.Translate(() => new Point(0, 12 * (1 - Math.Clamp(indicatorNode.ProgressValue, 0, 1))));
            if (alwaysLabel)
            {
                label.Opacity(1);
            }
            else label.Opacity(() => indicatorNode.ProgressValue);
            Node content = position == MaterialNavigationIconPosition.Top
                ? Column(indicator, label).AlignItems(Align.Center).Gap(6).Padding(4)
                : Row(indicator, label).AlignItems(Align.Center).Gap(4).Padding(new Insets(8, 12));
            // The item grows to its share of the bar, so its one child is centred in it: an item's icon and label sit in
            // the middle of the item, not at its leading edge.
            shell.AlignItems(Align.Center).Add(content);
            Node item = MaterialNavigationItem.Destination(shell.MinHeight(64)
                    // Tracked, so a destination's icon follows the selection rather than the frame it was built in.
                    .Foreground(() => selected() == index
                        ? MaterialNavigationBarStyles.SelectedColor
                        : MaterialNavigationBarStyles.InactiveColor),
                new MaterialNavigationItemLook
                {
                    Disabled = MaterialNavigationBarStyles.Disabled,
                    Ripple = ripple,
                    Surface = surface,
                },
                () => selected() == index, () => select(index), () => entry.IsEnabled, entry.Label);
            item.TestId($"navigation-item-{index}");
            if (!shortBar || arrangement == MaterialShortNavigationArrangement.EqualWeight)
            {
                item.Grow(1);
            }
            items.Add(group.Add(item, () => selected() == index, () => select(index), isEnabled: () => entry.IsEnabled));
        }
        float barHeight = shortBar ? MaterialNavigationBar.ContainerHeight : MaterialNavigationBar.TallContainerHeight;
        RowLayout row = Row(items.ToArray()).AlignItems(Align.Center).MinHeight(barHeight)
            .Style(MaterialNavigationBarStyles.Container);
        bool centered = shortBar && arrangement == MaterialShortNavigationArrangement.Centered;
        if (!centered)
        {
            row.Width(float.PositiveInfinity);
        }
        row.OnControlKeyDown(e =>
        {
            bool left = e.Key == Key.FromNamed(NamedKey.ArrowLeft);
            bool right = e.Key == Key.FromNamed(NamedKey.ArrowRight);
            if ((!left && !right) || entries.Length < 2)
            {
                return;
            }
            int current = items.FindIndex(n => n.IsFocused);
            if (current < 0)
            {
                return;
            }
            int direction = left ^ row.IsRightToLeft ? -1 : 1;
            for (int offset = 1; offset <= entries.Length; offset++)
            {
                int next = (current + direction * offset % entries.Length + entries.Length) % entries.Length;
                if (!entries[next].IsEnabled)
                {
                    continue;
                }
                select(next);
                items[next].Focus();
                e.Handled = true;
                break;
            }
        }, first: true);
        Node bar = centered
            ? Stack(row).AlignItems(Align.Center).Width(float.PositiveInfinity).MinHeight(barHeight)
                .Style(MaterialNavigationBarStyles.Container)
            : row;
        return new MaterialNavigationBarMotionHost(bar).Role(SemanticRole.Navigation).Semantics(s => s.Name(name));
    }
}

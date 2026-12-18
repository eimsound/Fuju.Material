// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using System.Runtime.CompilerServices;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// Material 3 list items: ListItem.kt's <c>ListItem</c> and <c>SegmentedListItem</c> with <c>ListItemDefaults</c>'
/// padding, alignment, shapes and colours.
/// </summary>
public static class MaterialListItem
{
    private static readonly ConditionalWeakTable<Node, MaterialListItemLayout> s_layouts = new();
    private static readonly Dictionary<ColorToken, Style> s_slots = [];
    private static Style? s_container;
    private static Style? s_selectedContainer;

    /// <summary>Builds an item that takes no interaction, or one that is clicked: <c>ListItem(content)</c> and <c>ListItem(onClick, content)</c>.</summary>
    internal static Node Create(Node headline, Node? leading = null, Node? supporting = null, Node? trailing = null,
        Node? overline = null, bool segmented = false, bool enabled = true, Action? onClick = null)
    {
        Node item = Build(headline, leading, supporting, trailing, overline, null, interactive: onClick is not null, enabled);
        if (onClick is not null)
            item.Clickable(onClick);
        // Source: ListItem.kt, ListItem(content): `if (!enabled) disabled()`, and a clickable one's `enabled`.
        if (!enabled)
            item.Enabled(false);
        return item.Role(SemanticRole.ListItem);
    }

    /// <summary>Builds a checkable item: <c>ListItem(checked, onCheckedChange)</c>, announced as a check box.</summary>
    internal static Node Selectable(Node headline, Func<bool> isSelected, Action<bool> setSelected,
        Node? leading = null, Node? supporting = null, Node? trailing = null, Node? overline = null,
        bool segmented = false, bool enabled = true, string? accessibleName = null) =>
        // Source: ListItem.kt, ListItem(checked, onCheckedChange, …): role = Role.Checkbox.
        BuildSelectable(headline, isSelected, setSelected, leading, supporting, trailing, overline, enabled,
            accessibleName, SemanticRole.CheckBox);

    /// <summary>
    /// Builds a single-choice item: <c>ListItem(selected, onClick)</c>, announced as a radio button so a list of them
    /// reads as one choice among several instead of as many independent check boxes.
    /// </summary>
    internal static Node Radio(Node headline, Func<bool> isSelected, Action<bool> setSelected,
        Node? leading = null, Node? supporting = null, Node? trailing = null, Node? overline = null,
        bool segmented = false, bool enabled = true, string? accessibleName = null) =>
        // Source: ListItem.kt, ListItem(selected, onClick, …): role = Role.RadioButton.
        BuildSelectable(headline, isSelected, setSelected, leading, supporting, trailing, overline, enabled,
            accessibleName, SemanticRole.RadioButton);

    private static Node BuildSelectable(Node headline, Func<bool> isSelected, Action<bool> setSelected,
        Node? leading, Node? supporting, Node? trailing, Node? overline, bool enabled,
        string? accessibleName, SemanticRole role)
    {
        ArgumentNullException.ThrowIfNull(isSelected);
        ArgumentNullException.ThrowIfNull(setSelected);
        Node item = Build(headline, leading, supporting, trailing, overline, isSelected, interactive: true, enabled);
        item.Checkable(isSelected, setSelected, keypad: false).Role(role);
        if (accessibleName is not null)
            item.AccessibleName(accessibleName);
        if (!enabled)
            item.Enabled(false);
        return item;
    }

    /// <summary>Creates a non-interactive group heading.</summary>
    // Ours: Compose has no list heading; this is a title in the supporting colour at the items' inset.
    internal static Node Heading(string label) =>
        Text(label).TextStyle(MaterialTypography.TitleSmall).Foreground(MaterialListTokens.Supporting)
            .Padding(new Insets(MaterialListTokens.HorizontalPadding, 16, MaterialListTokens.HorizontalPadding, 8))
            .Role(SemanticRole.Heading).AccessibleName(label);

    /// <summary>
    /// Groups items one under the other, or as a segmented list: the items <see cref="MaterialListTokens.SegmentedGap"/>
    /// apart, with the list's corners at the top of the first and the bottom of the last.
    /// </summary>
    internal static Node Group(bool segmented, params Node[] items)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (segmented)
        {
            // Source: ListItemDefaults.segmentedShapes(index, count), which a segmented list gives each of its items.
            int count = 0;
            foreach (Node item in items)
            {
                if (s_layouts.TryGetValue(item, out _))
                    count++;
            }

            int index = 0;
            foreach (Node item in items)
            {
                if (s_layouts.TryGetValue(item, out MaterialListItemLayout? layout))
                    layout.SetSegment(index++, count);
            }
        }

        // Source: ListItemDefaults.SegmentedGap.
        return Column(items).Gap(segmented ? MaterialListTokens.SegmentedGap : 0).AlignItems(Align.Stretch).Role(SemanticRole.List);
    }

    private static Node Build(Node headline, Node? leading, Node? supporting, Node? trailing, Node? overline,
        Func<bool>? selected, bool interactive, bool enabled)
    {
        ArgumentNullException.ThrowIfNull(headline);

        // Source: ListItem.kt InteractiveListItem: ListTokens.ItemLabelTextFont (BodyLarge), ItemSupportingTextFont
        // (BodyMedium), ItemOverlineFont (LabelSmall), ItemLeadingAvatarLabelFont (TitleMedium) and
        // ItemTrailingSupportingTextFont (LabelSmall).
        // Ours: Compose provides a text style that its content may replace; a Fuju node takes it as its own, so only a
        // text is given one, and a leading or trailing node that is not a text keeps what it has.
        headline.TextStyle(MaterialTypography.BodyLarge);
        WrapText(headline);
        if (supporting is not null)
        {
            supporting.TextStyle(MaterialTypography.BodyMedium);
            WrapText(supporting);
        }

        if (overline is not null)
        {
            overline.TextStyle(MaterialTypography.LabelSmall);
            WrapText(overline);
        }

        if (leading is TextNode)
            leading.TextStyle(MaterialTypography.TitleMedium);
        if (trailing is TextNode)
            trailing.TextStyle(MaterialTypography.LabelSmall);

        // Source: ListItem.kt LeadingDecorator and TrailingDecorator: InteractiveListInternalSpacing between the leading
        // or trailing content and the text.
        var layout = new MaterialListItemLayout(
            leading is null ? null : Slot(leading, MaterialListTokens.Supporting, selected, enabled)
                .Padding(new Insets(0, 0, MaterialListTokens.SlotGap, 0)),
            trailing is null ? null : Slot(trailing, MaterialListTokens.Supporting, selected, enabled)
                .Padding(new Insets(MaterialListTokens.SlotGap, 0, 0, 0)),
            overline is null ? null : Slot(overline, MaterialListTokens.Supporting, selected, enabled),
            Slot(headline, MaterialListTokens.Headline, selected, enabled),
            supporting is null ? null : Slot(supporting, MaterialListTokens.Supporting, selected, enabled),
            supporting as TextNode);

        Node item = layout;
        if (interactive)
        {
            // Source: ListItem.kt InteractiveListItem: `ripple(focusRingShape = shape)` on the item's shape, in its content colour.
            var ripple = new MaterialRipple(MaterialListTokens.Headline)
            {
                ContentColorSource = selected is null ? null
                    : () => selected() ? MaterialListTokens.SelectedContent : MaterialListTokens.Headline,
                Shape = () => layout.Corners,
            };
            item = ripple.Wrap(layout);
            layout.Follow(item);
        }

        // Source: ListItemColors.containerColor: the selected container while selected, the container otherwise, and
        // the container for a disabled item whether it is selected or not.
        if (selected is not null)
        {
            item.Style(() =>
            {
                bool now = selected();
                layout.SetSelected(now);
                return now && enabled ? SelectedContainer : Container;
            });
        }
        else
        {
            item.Style(Container);
        }

        item.CornerRadius(() => layout.Corners);
        s_layouts.Add(item, layout);
        return item;
    }

    // Source: ListItem.kt, the decorators' ProvideContentColorTextStyle: each part's colour is the content colour of what
    // the caller put in it, which a node of the caller's with a colour of its own keeps.
    private static Node Slot(Node content, ColorToken color, Func<bool>? selected, bool enabled)
    {
        Node slot = Stack(content);
        // Source: ListItemDefaults.colors: every part of a disabled item is on-surface at ItemDisabled…Opacity, 0.38,
        // which is the colour MaterialCoreColors.ForegroundDisabled is in a Material theme.
        if (!enabled)
            return slot.Style(SlotStyle(MaterialCoreColors.ForegroundDisabled));
        if (selected is null)
            return slot.Style(SlotStyle(color));
        return slot.Style(() => SlotStyle(selected() ? MaterialListTokens.SelectedContent : color));
    }

    private static Style SlotStyle(ColorToken color)
    {
        if (!s_slots.TryGetValue(color, out Style? style))
        {
            // Source: ListItem.kt InteractiveListItem, colorAnimationSpec = DefaultEffects.
            style = new Style().Foreground(color).Transition(StyleProperties.Foreground, MaterialMotionTokens.EffectsDefault);
            style.Freeze();
            s_slots[color] = style;
        }

        return style;
    }

    private static Style Container => s_container ??= ContainerStyle(MaterialListTokens.Container);

    private static Style SelectedContainer => s_selectedContainer ??= ContainerStyle(MaterialListTokens.SelectedContainer);

    private static Style ContainerStyle(ColorToken color)
    {
        // Source: ListItem.kt InteractiveListItem, colorAnimationSpec = DefaultEffects.
        Style style = new Style().Background(color).Transition(StyleProperties.Background, MaterialMotionTokens.EffectsDefault);
        style.Freeze();
        return style;
    }

    private static void WrapText(Node node)
    {
        if (node is TextNode text)
            text.Wrap();
    }
}

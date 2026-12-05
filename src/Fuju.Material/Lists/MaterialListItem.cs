using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 standard and segmented list item builders.</summary>
public static class MaterialListItem
{
    /// <summary>Builds a non-interactive item with leading, supporting and trailing content slots.</summary>
    internal static Node Create(Node headline, Node? leading = null, Node? supporting = null, Node? trailing = null,
        Node? overline = null, bool segmented = false, bool enabled = true) =>
        Build(headline, leading, supporting, trailing, overline, null, null, segmented, enabled);

    /// <summary>Builds an interactive selectable item backed by reactive checked state.</summary>
    internal static Node Selectable(Node headline, Func<bool> isSelected, Action<bool> setSelected,
        Node? leading = null, Node? supporting = null, Node? trailing = null, Node? overline = null,
        bool segmented = false, bool enabled = true, string? accessibleName = null) =>
        BuildSelectable(headline, isSelected, setSelected, leading, supporting, trailing, overline, segmented, enabled,
            accessibleName, SemanticRole.CheckBox);

    /// <summary>
    /// Builds a single-choice item: the same row as <see cref="Selectable"/>, announced as a radio button so a list of
    /// them reads as one choice among several instead of as many independent check boxes.
    /// </summary>
    /// <remarks>
    /// Ours: the pinned source's <c>ListItem</c> takes no selection role — a caller passes <c>Modifier.selectable</c> with
    /// the role it wants — so this package offers the two roles it needs as named factories.
    /// </remarks>
    internal static Node Radio(Node headline, Func<bool> isSelected, Action<bool> setSelected,
        Node? leading = null, Node? supporting = null, Node? trailing = null, Node? overline = null,
        bool segmented = false, bool enabled = true, string? accessibleName = null) =>
        BuildSelectable(headline, isSelected, setSelected, leading, supporting, trailing, overline, segmented, enabled,
            accessibleName, SemanticRole.RadioButton);

    private static Node BuildSelectable(Node headline, Func<bool> isSelected, Action<bool> setSelected,
        Node? leading, Node? supporting, Node? trailing, Node? overline, bool segmented, bool enabled,
        string? accessibleName, SemanticRole role)
    {
        ArgumentNullException.ThrowIfNull(isSelected);
        ArgumentNullException.ThrowIfNull(setSelected);
        Node item = Build(headline, leading, supporting, trailing, overline, isSelected, setSelected, segmented, enabled);
        item.Checkable(isSelected, setSelected, keypad: false).Role(role);
        if (accessibleName is not null)
        {
            item.AccessibleName(accessibleName);
        }
        return item;
    }

    /// <summary>Creates a non-interactive group heading.</summary>
    internal static Node Heading(string label) =>
        Text(label).TextStyle(MaterialTypography.TitleSmall).Foreground(MaterialListTokens.Supporting)
            .Padding(new Insets(MaterialListTokens.HorizontalPadding, 16, MaterialListTokens.HorizontalPadding, 8))
            .Role(SemanticRole.Heading).AccessibleName(label);

    /// <summary>Groups items continuously with standard spacing, or with the compact segmented gap.</summary>
    internal static Node Group(bool segmented, params Node[] items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return Column(items).Gap(segmented ? MaterialListTokens.SegmentedGap : 0).AlignItems(Align.Stretch).Role(SemanticRole.List);
    }

    private static Node Build(Node headline, Node? leading, Node? supporting, Node? trailing, Node? overline,
        Func<bool>? selected, Action<bool>? setSelected, bool segmented, bool enabled)
    {
        ArgumentNullException.ThrowIfNull(headline);
        Node main = overline is null
            ? supporting is null ? headline : Column(headline, supporting).Gap(0).AlignItems(Align.Stretch)
            : supporting is null ? Column(overline, headline).Gap(0).AlignItems(Align.Stretch) : Column(overline, headline, supporting).Gap(0).AlignItems(Align.Stretch);
        headline.TextStyle(MaterialTypography.BodyLarge).Foreground(MaterialListTokens.Headline);
        WrapText(headline);
        if (supporting is not null) { supporting.TextStyle(MaterialTypography.BodyMedium).Foreground(MaterialListTokens.Supporting); WrapText(supporting); }
        if (overline is not null) { overline.TextStyle(MaterialTypography.LabelSmall).Foreground(MaterialListTokens.Supporting); WrapText(overline); }
        main.Grow();
        var slots = new List<Node>(3);
        if (leading is not null)
        {
            slots.Add(leading.Padding(new Insets(0, 0, MaterialListTokens.SlotGap, 0)));
        }
        slots.Add(main);
        if (trailing is not null)
        {
            slots.Add(trailing.Padding(new Insets(MaterialListTokens.SlotGap, 0, 0, 0)));
        }
        Node body = Row(slots.ToArray()).AlignItems(Align.Center).Padding(new Insets(MaterialListTokens.HorizontalPadding, 0));
        if (!enabled)
        {
            body.Opacity(MaterialStateLayer.Disabled);
        }
        int lines = supporting is not null && overline is not null ? 3 : supporting is not null || overline is not null ? 2 : 1;
        float minHeight = lines == 1 ? MaterialListTokens.OneLineHeight : lines == 2 ? MaterialListTokens.TwoLineHeight : MaterialListTokens.ThreeLineHeight;
        Node result = body.MinHeight(minHeight).Background(() => selected?.Invoke() == true ? MaterialListTokens.SelectedContainer : MaterialColors.Surface)
            .Foreground(MaterialListTokens.Headline);
        if (segmented)
            result.CornerRadius(MaterialCorners.ExtraSmall).Padding(new Insets(0, 0, 0, 0));
        if (selected is not null)
        {
            var ripple = new MaterialRipple(MaterialColors.OnSurface, MaterialCorners.ExtraSmall)
            {
                ContentColorSource = () => selected() ? MaterialColors.OnSecondaryContainer : MaterialColors.OnSurface,
            };
            result = ripple.Wrap(result);
        }
        if (!enabled)
        {
            result.Enabled(false);
        }
        return selected is null ? result.Role(SemanticRole.ListItem) : result;
    }

    private static void WrapText(Node node)
    {
        if (node is Fuju.TextNode text)
        {
            text.Wrap();
        }
    }
}

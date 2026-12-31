// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Animation;
using Fuju.Graphics;

namespace Fuju.Material;

/// <summary>
/// The content of a list item: ListItem.kt's <c>InteractiveListItemLayout</c> inside the item's content padding, and
/// the item's shape, which follows the item's selection and its hover, focus and press.
/// </summary>
/// <remarks>
/// The leading content is at the start and the trailing content at the end, with the overline, the content and the
/// supporting content stacked between them. The item is one, two or three lines tall by what it holds, and its parts
/// are centred in a short item and at the top of a tall one. Each child is measured once.
/// </remarks>
internal sealed class MaterialListItemLayout : Layout
{
    private readonly Node? _leading;
    private readonly Node? _trailing;
    private readonly Node? _overline;
    private readonly Node _content;
    private readonly Node? _supporting;
    private readonly TextNode? _supportingText;
    private readonly Animated<CornerRadii> _radii = Animated.Create(new CornerRadii(MaterialListTokens.Corner));
    private Node? _source;
    private bool _selected;
    private bool _hovered;
    private bool _focused;
    private bool _pressed;
    private int _index = -1;
    private int _count;

    /// <summary>Creates the layout.</summary>
    /// <param name="leading">The leading content with its end padding, or <see langword="null"/>.</param>
    /// <param name="trailing">The trailing content with its start padding, or <see langword="null"/>.</param>
    /// <param name="overline">The overline, or <see langword="null"/>.</param>
    /// <param name="content">The content, also called the headline.</param>
    /// <param name="supporting">The supporting content, or <see langword="null"/>.</param>
    /// <param name="supportingText">The supporting content's text, whose line count says whether it is of several lines.</param>
    internal MaterialListItemLayout(Node? leading, Node? trailing, Node? overline, Node content, Node? supporting,
        TextNode? supportingText)
    {
        _leading = leading;
        _trailing = trailing;
        _overline = overline;
        _content = content;
        _supporting = supporting;
        _supportingText = supportingText;
        if (leading is not null)
            AddChild(leading);
        if (overline is not null)
            AddChild(overline);
        AddChild(content);
        if (supporting is not null)
            AddChild(supporting);
        if (trailing is not null)
            AddChild(trailing);
    }

    /// <summary>The space before the leading content.</summary>
    internal float StartPadding { get; init; } = MaterialListTokens.HorizontalPadding;

    /// <summary>
    /// Whether the item gives up the space above and below its content where it is held to less than a one-line item's
    /// height: a row of a core list, whose height is the list's.
    /// </summary>
    internal bool FitsRow { get; init; }

    /// <summary>The item's corners now: what its container and its indication are clipped to.</summary>
    internal CornerRadii Corners => _radii.Value;

    /// <summary>Has the shape follow the hover, focus and press of the node that takes the item's clicks.</summary>
    internal void Follow(Node source)
    {
        _source = source;
        source.AddInteractionFollower(this);
    }

    /// <summary>Sets whether the item is selected or checked.</summary>
    internal void SetSelected(bool selected)
    {
        if (selected == _selected)
            return;
        _selected = selected;
        UpdateShape();
    }

    /// <summary>Places the item in a segmented list of <paramref name="count"/> items.</summary>
    internal void SetSegment(int index, int count)
    {
        _index = index;
        _count = count;
        UpdateShape();
    }

    /// <inheritdoc/>
    protected override void OnStateSourceChanged()
    {
        base.OnStateSourceChanged();
        if (_source is not { } source)
            return;
        // Ours: Compose's focus interaction is a focus the keyboard gave, which is Fuju's visible focus.
        bool hovered = source.IsHovered, focused = source.IsFocusVisible, pressed = source.IsPressed;
        if (hovered == _hovered && focused == _focused && pressed == _pressed)
            return;
        _hovered = hovered;
        _focused = focused;
        _pressed = pressed;
        UpdateShape();
    }

    private void UpdateShape()
    {
        // Source: ListItemDefaults.kt ListItemShapes.shapeForInteraction: pressed, (dragged,) selected, focused, hovered,
        // then the item's own shape. ListTokens: ItemPressedContainerExpressiveShape, ItemSelectedContainerExpressiveShape
        // and ItemFocusedContainerExpressiveShape are CornerLarge, ItemHoveredContainerExpressiveShape is CornerMedium.
        CornerRadii target = _pressed || _selected || _focused ? new CornerRadii(MaterialListTokens.ActiveCorner)
            : _hovered ? new CornerRadii(MaterialListTokens.HoveredCorner)
            : Rest();
        if (WindowHost is { } host && !host.Clock.ReducesMotion)
            _ = _radii.AnimateTo(target, MaterialMotionTokens.SpatialFast.At(this)); // Source: ListItem.kt InteractiveListItem, shapeAnimationSpec = FastSpatial.
        else
            _radii.SnapTo(target);
    }

    private CornerRadii Rest()
    {
        // Source: ListItemDefaults.segmentedShapes(index, count): the list's shape (ListTokens.ContainerShape, CornerLarge)
        // at the top of the first item and the bottom of the last, and at every corner of an only item.
        float small = MaterialListTokens.Corner, large = MaterialListTokens.SegmentedOuterCorner;
        if (_index < 0)
            return new CornerRadii(small);
        float top = _index == 0 ? large : small;
        float bottom = _index == _count - 1 ? large : small;
        return new CornerRadii(top, top, bottom, bottom);
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // Source: ListItemDefaults.ContentPadding: ListTokens.ItemLeadingSpace and ItemTrailingSpace at the sides,
        // ItemTopSpace and ItemBottomSpace above and below.
        const float horizontal = MaterialListTokens.HorizontalPadding;
        float start = StartPadding, sides = start + horizontal;
        float vertical = FitsRow && constraints.MaxHeight < MaterialListTokens.OneLineHeight ? 0 : MaterialListTokens.VerticalPadding;
        float maxWidth = Math.Max(0, constraints.MaxWidth - sides);
        float maxHeight = Math.Max(0, constraints.MaxHeight - (2 * vertical));
        float minHeight = Math.Max(0, constraints.MinHeight - (2 * vertical));

        // A hidden child is not passed, so the children are found by node.
        int leadingAt = -1, trailingAt = -1, overlineAt = -1, contentAt = -1, supportingAt = -1;
        for (int i = 0; i < children.Count; i++)
        {
            Node node = children[i].Node;
            if (ReferenceEquals(node, _leading))
                leadingAt = i;
            else if (ReferenceEquals(node, _trailing))
                trailingAt = i;
            else if (ReferenceEquals(node, _overline))
                overlineAt = i;
            else if (ReferenceEquals(node, _content))
                contentAt = i;
            else if (ReferenceEquals(node, _supporting))
                supportingAt = i;
        }

        // Source: ListItem.kt InteractiveListItemMeasurePolicy.measure: the leading content, the trailing content in the
        // width that leaves, then the overline, the content and the supporting content in the width those two leave and
        // the height the ones above leave. Each child is measured once, here.
        Size leading = default, trailing = default, overline = default, content = default, supporting = default;
        if (leadingAt >= 0)
            leading = children[leadingAt].Measure(new Constraints(0, maxWidth, 0, maxHeight));
        if (trailingAt >= 0)
            trailing = children[trailingAt].Measure(new Constraints(0, Math.Max(0, maxWidth - leading.Width), 0, maxHeight));
        float textWidth = Math.Max(0, maxWidth - leading.Width - trailing.Width);
        if (overlineAt >= 0)
            overline = children[overlineAt].Measure(new Constraints(0, textWidth, 0, maxHeight));
        if (contentAt >= 0)
            content = children[contentAt].Measure(new Constraints(0, textWidth, 0, Math.Max(0, maxHeight - overline.Height)));
        if (supportingAt >= 0)
        {
            supporting = children[supportingAt].Measure(
                new Constraints(0, textWidth, 0, Math.Max(0, maxHeight - overline.Height - content.Height)));
        }

        // Source: ListItemType.invoke: three lines with an overline and supporting content, or with supporting content
        // of several lines; two with either; one otherwise. Compose compares the supporting content's first and last
        // baselines; a text's line count says the same.
        bool multiline = supportingAt >= 0 && _supportingText is { LineCount: > 1 };
        float typeHeight = (overlineAt >= 0 && supportingAt >= 0) || multiline ? MaterialListTokens.ThreeLineHeight
            : overlineAt >= 0 || supportingAt >= 0 ? MaterialListTokens.TwoLineHeight
            : MaterialListTokens.OneLineHeight;

        // Source: InteractiveListItemMeasurePolicy.calculateHeight: the line count's container height less the padding
        // is the least height unless the caller gave one.
        float main = overline.Height + content.Height + supporting.Height;
        float least = minHeight > 0 ? minHeight : Math.Min(Math.Max(0, typeHeight - (2 * vertical)), maxHeight);
        float inner = Math.Min(Math.Max(Math.Max(leading.Height, Math.Max(main, trailing.Height)), least), maxHeight);

        // Source: calculateWidth: the width given, or the content's when there is none.
        float width = constraints.HasBoundedWidth
            ? constraints.MaxWidth
            : Math.Max(constraints.MinWidth,
                leading.Width + Math.Max(content.Width, Math.Max(overline.Width, supporting.Width)) + trailing.Width + sides);

        // Source: InteractiveListItemMeasurePolicy.place with ListItemDefaults.verticalAlignment().
        if (leadingAt >= 0)
            children[leadingAt].Place(start, vertical + Align(leading.Height, inner));
        float x = start + leading.Width;
        float y = vertical + Align(main, inner);
        if (overlineAt >= 0)
            children[overlineAt].Place(x, y);
        y += overline.Height;
        if (contentAt >= 0)
            children[contentAt].Place(x, y);
        y += content.Height;
        if (supportingAt >= 0)
            children[supportingAt].Place(x, y);
        if (trailingAt >= 0)
            children[trailingAt].Place(width - horizontal - trailing.Width, vertical + Align(trailing.Height, inner));
        return new Size(width, inner + (2 * vertical));
    }

    // Source: ListItemDefaults.verticalAlignment(): centred in a space under InteractiveListVerticalAlignmentBreakpoint,
    // at the top otherwise.
    private static float Align(float size, float space) =>
        space < MaterialListTokens.VerticalAlignmentBreakpoint ? (space - size) / 2 : 0;
}

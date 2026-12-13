namespace Fuju.Material;

/// <summary>
/// The time picker dialog's surface, laid out as TimePickerCustomLayout lays out its portrait form: the title at the
/// top start corner, the picker under it, and the actions under the picker as wide as it, with the surface as wide as
/// the picker and its side padding.
/// </summary>
internal sealed class MaterialTimePickerDialogLayout : Layout
{
    // Source: TimePickerCustomLayout's contentPadding, portTitleTopPadding and portActionsBottomPadding are all 24 dp,
    // and the title sits 24 dp in from the start edge.
    private const float Padding = 24;

    public MaterialTimePickerDialogLayout(Node title, Node content, Node actions)
    {
        AddChild(title);
        AddChild(content);
        AddChild(actions);
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        LayoutChild title = children[0];
        LayoutChild content = children[1];
        LayoutChild actions = children[2];
        // Ours: the picker is offered the room left after the side padding, so the surface stays inside the window;
        // TimePickerCustomLayout offers it the dialog's own constraints.
        float maxWidth = constraints.HasBoundedWidth ? MathF.Max(0, constraints.MaxWidth - 2 * Padding) : float.PositiveInfinity;
        float maxHeight = constraints.HasBoundedHeight ? constraints.MaxHeight : float.PositiveInfinity;
        // Ours: the picker is offered the height the title, the actions and the padding leave, so a short window shrinks
        // the dial rather than pushing the actions out of the surface; TimePickerCustomLayout offers it the whole height.
        title.Measure(Constraints.Loose(new Size(maxWidth, maxHeight)));
        actions.Measure(Constraints.Loose(new Size(maxWidth, maxHeight)));
        float contentMaxHeight = MathF.Max(0, maxHeight - 2 * Padding - title.Size.Height - actions.Size.Height);
        content.Measure(Constraints.Loose(new Size(maxWidth, contentMaxHeight)));
        float contentWidth = content.Size.Width;
        // The actions are a Row with fillMaxWidth measured at most as wide as the content, so they take its width.
        actions.Measure(new Constraints(contentWidth, contentWidth, 0, maxHeight));
        title.Measure(Constraints.Loose(new Size(contentWidth, maxHeight)));
        float width = contentWidth + 2 * Padding;
        float height = Padding + title.Size.Height + content.Size.Height + actions.Size.Height + Padding;
        Size size = constraints.Constrain(new Size(width, height));
        // Ours: Fuju mirrors a layout's placements in right-to-left text, so the title keeps to the start edge there;
        // TimePickerCustomLayout places it with place, not placeRelative, so it stays on the left.
        title.Place(Padding, Padding);
        float contentY = Padding + title.Size.Height;
        content.Place((size.Width - contentWidth) / 2, contentY);
        actions.Place((size.Width - actions.Size.Width) / 2, contentY + content.Size.Height);
        return size;
    }
}

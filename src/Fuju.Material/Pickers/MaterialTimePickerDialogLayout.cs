namespace Fuju.Material;

/// <summary>
/// The time picker dialog's surface, laid out as TimePickerCustomLayout does. A picker wider than it is tall, and at
/// least ClockDialMinContainerSize tall, takes the landscape form: the title in the top start corner and the picker
/// centred in the surface's height with the actions just under it. Any other takes the portrait form: the title, the
/// picker and the actions one under the other. The actions are TimePickerDialogLayout's row: the form toggle at the
/// start, the dismiss and confirm buttons at the end.
/// </summary>
internal sealed class MaterialTimePickerDialogLayout : Layout
{
    // Source: TimePickerCustomLayout. contentPadding 24 at the sides; the portrait title 24 from the top and the actions 24
    // from the bottom; the landscape title at (24, 24), the content 16 from the top, the actions 4 under it and 8 from the
    // bottom, pulled up 16 in a surface at least landMaxDialogHeight tall.
    private const float Padding = 24;
    private const float LandContentTopPadding = 16;
    private const float LandContentActionsPadding = 4;
    private const float LandActionsBottomPadding = 8;
    private const float LandMaxDialogHeight = 384;
    private const float LandAdjustedActionsPadding = 16;
    private const float MinLandscapeContentHeight = 200;
    // Source: TimePickerDialogLayout's actions Row is spacedBy(8.dp).
    private const float ActionGap = 8;

    private readonly bool _hasToggle;

    public MaterialTimePickerDialogLayout(Node title, Node content, Node? toggle, Node buttons)
    {
        _hasToggle = toggle is not null;
        AddChild(title);
        AddChild(content);
        AddChild(buttons);
        if (toggle is not null)
            AddChild(toggle);
    }

    /// <summary>Whether the last layout took the landscape form.</summary>
    internal bool IsLandscape { get; private set; }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        LayoutChild title = children[0];
        LayoutChild content = children[1];
        LayoutChild buttons = children[2];
        float maxWidth = constraints.HasBoundedWidth ? MathF.Max(0, constraints.MaxWidth - 2 * Padding) : float.PositiveInfinity;
        float maxHeight = constraints.HasBoundedHeight ? constraints.MaxHeight : float.PositiveInfinity;
        var loose = Constraints.Loose(new Size(maxWidth, maxHeight));
        // Ours: every part is measured once, before the picker, so the picker can be offered the room they leave;
        // TimePickerCustomLayout measures the picker first and offers the title and the actions its width.
        title.Measure(loose);
        Size buttonsSize = buttons.Measure(loose);
        Size toggleSize = _hasToggle ? children[3].Measure(loose) : default;
        float actionsHeight = MathF.Max(buttonsSize.Height, toggleSize.Height);
        float actionsWidth = buttonsSize.Width + (_hasToggle ? toggleSize.Width + ActionGap : 0);
        // Ours: the picker is offered the height the portrait form leaves, so a short window shrinks the dial rather than
        // pushing the actions out of the surface; TimePickerCustomLayout offers it the whole height.
        float contentMaxHeight = MathF.Max(0, maxHeight - 2 * Padding - title.Size.Height - actionsHeight);
        content.Measure(Constraints.Loose(new Size(maxWidth, contentMaxHeight)));
        Size picker = content.Size;
        float innerWidth = MathF.Max(picker.Width, actionsWidth);
        float width = innerWidth + 2 * Padding;

        IsLandscape = picker.Width > picker.Height && picker.Height >= MinLandscapeContentHeight;
        if (IsLandscape)
        {
            float contentTotal = LandContentTopPadding + picker.Height + LandContentActionsPadding + actionsHeight
                + LandActionsBottomPadding;
            // Ours: TimePickerCustomLayout takes the window's whole height; here the surface is as tall as
            // landMaxDialogHeight, or its content if that is taller, so a tall window does not stretch it.
            float height = MathF.Max(contentTotal, MathF.Min(maxHeight, LandMaxDialogHeight));
            float remaining = height - contentTotal;
            float adjusted = height >= LandMaxDialogHeight ? LandAdjustedActionsPadding : 0;
            title.Place(Padding, Padding);
            float contentY = LandContentTopPadding + remaining / 2;
            content.Place(Padding, contentY);
            float actionsY = contentY + picker.Height + LandContentActionsPadding - adjusted + remaining / 2;
            PlaceActions(children, buttonsSize, toggleSize, actionsHeight, Padding, innerWidth, actionsY);
            return constraints.Constrain(new Size(width, height));
        }

        float portraitHeight = Padding + title.Size.Height + picker.Height + actionsHeight + Padding;
        // Ours: Fuju mirrors a layout's placements in right-to-left text, so the title keeps to the start edge there;
        // TimePickerCustomLayout places it with place, not placeRelative, so it stays on the left.
        title.Place(Padding, Padding);
        float y = Padding + title.Size.Height;
        content.Place(Padding + (innerWidth - picker.Width) / 2, y);
        PlaceActions(children, buttonsSize, toggleSize, actionsHeight, Padding, innerWidth, y + picker.Height);
        return constraints.Constrain(new Size(width, portraitHeight));
    }

    /// <summary>The actions row: the toggle at its start and the buttons at its end, both centred in the row's height.</summary>
    private void PlaceActions(LayoutChildren children, Size buttons, Size toggle, float height, float x, float width, float y)
    {
        if (_hasToggle)
            children[3].Place(x, y + (height - toggle.Height) / 2);
        children[2].Place(x + width - buttons.Width, y + (height - buttons.Height) / 2);
    }
}

namespace Fuju.Material;

/// <summary>
/// The time picker dialog surface, following TimePickerCustomLayout or VibrantTimePickerCustomLayout. A picker wider than it is tall, and at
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

    // Source: TimePickerDialog.kt, VibrantTimePickerCustomLayout. Portrait uses 12 dp on all sides
    // and between content and actions. Landscape uses 24 dp horizontally and between the two rows.
    private const float CompactPadding = 12;
    private readonly MaterialTimePickerNode _picker;
    private readonly int _contentIndex;

    internal MaterialTimePickerDialogLayout(Node? title, MaterialTimePickerNode content, Node toggle, Node buttons)
    {
        _picker = content;
        _contentIndex = title is null ? 0 : 1;
        if (title is not null)
            AddChild(title);
        AddChild(content);
        AddChild(buttons);
        AddChild(toggle);
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        bool vibrant = _contentIndex == 0;
        LayoutChild content = children[_contentIndex];
        LayoutChild buttons = children[_contentIndex + 1];
        LayoutChild toggle = children[_contentIndex + 2];
        float inset = vibrant ? CompactPadding : Padding;
        float maxWidth = MathF.Max(0, constraints.MaxWidth - 2 * inset);
        float maxHeight = constraints.MaxHeight;
        var loose = Constraints.Loose(new Size(maxWidth, maxHeight));
        // Ours: measure each child once. Reserve the toggle and buttons before the picker so long
        // translations wrap and a short window shrinks the dial instead of losing the actions.
        float titleHeight = vibrant ? 0 : children[0].Measure(loose).Height;
        Size toggleSize = toggle.Measure(loose);
        float buttonsWidth = MathF.Max(0, maxWidth - toggleSize.Width - ActionGap);
        Size buttonsSize = buttons.Measure(Constraints.Loose(new Size(buttonsWidth, maxHeight)));
        float actionsHeight = MathF.Max(buttonsSize.Height, toggleSize.Height);
        float actionsWidth = buttonsSize.Width + toggleSize.Width + ActionGap;
        // Source: VibrantTimePickerCustomLayout. Only the clock can reach ClockDialMinContainerSize.
        // Keep both short forms at portrait padding even in a wide window.
        bool wide = vibrant && _picker.Mode == MaterialTimePickerDisplayMode.Picker
            && WindowHost is { } host && host.Size.Width > host.Size.Height;
        float reserved = vibrant ? 2 * CompactPadding + (wide ? Padding : CompactPadding) : 2 * Padding + titleHeight;
        float contentWidth = wide ? MathF.Max(0, constraints.MaxWidth - 2 * Padding) : maxWidth;
        Size picker = content.Measure(Constraints.Loose(new Size(contentWidth, MathF.Max(0, maxHeight - reserved - actionsHeight))));
        bool landscape = picker.Width > picker.Height && picker.Height >= MinLandscapeContentHeight;
        float innerWidth = MathF.Max(picker.Width, actionsWidth);
        if (vibrant)
        {
            float padding = landscape ? Padding : CompactPadding;
            float natural = CompactPadding + picker.Height + padding + actionsHeight + CompactPadding;
            float height = landscape && constraints.HasBoundedHeight ? maxHeight : natural;
            Size surface = constraints.Constrain(new Size(innerWidth + 2 * padding, height));
            float start = (surface.Width - innerWidth) / 2;
            float top = CompactPadding + MathF.Max(0, surface.Height - natural) / 2;
            content.Place((surface.Width - picker.Width) / 2, top);
            PlaceActions(children, buttonsSize, toggleSize, actionsHeight, start, innerWidth, top + picker.Height + padding);
            return surface;
        }

        LayoutChild title = children[0];
        float width = innerWidth + 2 * Padding;
        if (landscape)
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
        children[_contentIndex + 2].Place(x, y + (height - toggle.Height) / 2);
        children[_contentIndex + 1].Place(x + width - buttons.Width, y + (height - buttons.Height) / 2);
    }
}

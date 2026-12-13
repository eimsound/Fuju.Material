namespace Fuju.Material;

/// <summary>
/// SideControlColumn: beside the wheels of a picker that shows its own form toggle, the AM and PM items and the toggle in
/// one column, laid out as TimePicker.kt measures it. Each item is a 40-pixel ToggleButton centred in a 48-pixel target;
/// the AM item's top lines up with the wheels' top, the PM item sits 8 under it, and the toggle's 24-pixel icon 16 under
/// that. Without a period the toggle's icon ends 120 down, at the bottom of the numbers.
/// </summary>
internal sealed class MaterialTimePickerSideControlLayout : Layout
{
    // Source: TimePicker.kt, SideControlColumn and UncontainedToggleHeight.
    internal const float ItemHeight = 40;
    private const float Target = 48;
    private const float ColumnHeight = 140;
    private const float ItemGap = 8;
    private const float ToggleGap = 16;
    private const float ToggleIcon = 24;
    private const float LoneToggleIconBottom = 120;

    private readonly bool _hasPeriod;

    /// <param name="am">The morning item, or null on a 24-hour clock.</param>
    /// <param name="pm">The afternoon item, or null on a 24-hour clock.</param>
    /// <param name="toggle">The form toggle.</param>
    public MaterialTimePickerSideControlLayout(Node? am, Node? pm, Node toggle)
    {
        _hasPeriod = am is not null && pm is not null;
        if (_hasPeriod)
        {
            AddChild(am!);
            AddChild(pm!);
        }

        AddChild(toggle);
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        var loose = Constraints.Loose(new Size(float.PositiveInfinity, Target));
        if (!_hasPeriod)
        {
            LayoutChild lone = children[0];
            lone.Measure(loose);
            float width = MathF.Max(Target, lone.Size.Width);
            float iconTop = LoneToggleIconBottom - ToggleIcon;
            lone.Place((width - lone.Size.Width) / 2, iconTop - ((lone.Size.Height - ToggleIcon) / 2));
            return constraints.Constrain(new Size(width, ColumnHeight));
        }

        LayoutChild am = children[0], pm = children[1], toggle = children[2];
        // Source: SideControlItem: the ToggleButton is at least 40 wide; the column is as wide as its widest item, at least
        // the 48-pixel target.
        var item = new Constraints(ItemHeight, float.PositiveInfinity, 0, Target);
        am.Measure(item);
        pm.Measure(item);
        toggle.Measure(loose);
        float columnWidth = MathF.Max(Target, MathF.Max(am.Size.Width, MathF.Max(pm.Size.Width, toggle.Size.Width)));
        float amTop = 0;
        float pmTop = amTop + ItemHeight + ItemGap;
        float toggleIconTop = pmTop + ItemHeight + ToggleGap;
        am.Place((columnWidth - am.Size.Width) / 2, amTop - ((am.Size.Height - ItemHeight) / 2));
        pm.Place((columnWidth - pm.Size.Width) / 2, pmTop - ((pm.Size.Height - ItemHeight) / 2));
        toggle.Place((columnWidth - toggle.Size.Width) / 2, toggleIconTop - ((toggle.Size.Height - ToggleIcon) / 2));
        return constraints.Constrain(new Size(columnWidth, ColumnHeight));
    }
}

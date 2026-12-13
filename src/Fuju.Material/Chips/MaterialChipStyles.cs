using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The shared, lazily built surface and content styles for Material chips.</summary>
internal static class MaterialChipStyles
{
    private static readonly Style?[] s_styles = new Style?[16];
    private static readonly Style?[] s_leading = new Style?[16];
    private static readonly Style?[] s_trailing = new Style?[16];

    // Source: each chip token file's DisabledLabelTextOpacity and Disabled*IconOpacity.
    internal const float DisabledContentOpacity = 0.38f;

    // Source: each chip token file's DisabledLabelTextColor and Disabled*IconColor, the scheme's on-surface role, drawn
    // at DisabledContentOpacity.
    internal static readonly ColorToken DisabledContent =
        ColorToken.DefineAlias(MaterialColors.OnSurface, HighContrastRole.GrayText);

    // Source: AssistChipTokens, SuggestionChipTokens and FilterChipTokens ElevatedDisabledContainerOpacity,
    // FilterChipTokens.FlatDisabledSelectedContainerOpacity and InputChipTokens.DisabledSelectedContainerOpacity.
    internal const float DisabledContainerOpacity = 0.12f;

    // Ours: Compose elevation is handed to the mobile platform shadow. Fuju draws two desktop shadow layers.
    private static readonly Elevation Level0 = new(
        new Shadow(0, 0, Color.Transparent),
        new Shadow(0, 0, Color.Transparent));
    private static readonly Elevation Level1 = new(
        new Shadow(0, 2, new Color(0, 0, 0, 0.30f)), // Ours: desktop shadow approximation of ElevationTokens.Level1.
        new Shadow(1, 3, new Color(0, 0, 0, 0.15f))); // Ours: as above.
    private static readonly Elevation Level2 = new(
        new Shadow(0, 3, new Color(0, 0, 0, 0.30f)), // Ours: desktop shadow approximation of ElevationTokens.Level2.
        new Shadow(2, 6, new Color(0, 0, 0, 0.15f))); // Ours: as above.

    // Source: each flat chip token file's disabled outline, the on-surface role at 0.12.
    // Ours: a colour token cannot carry a role at an opacity, so the outline is the baseline scheme's on-surface and
    // does not follow a scheme of the application's own.
    private static readonly ColorToken DisabledOutline = ColorToken.Define(
        Color.Hex(0x1D1B20).WithAlpha(0.12f), // Source: ColorLightTokens.kt OnSurface at the disabled outline opacity.
        Color.Hex(0xE6E0E9).WithAlpha(0.12f), HighContrastRole.WindowText); // Ours: as above in dark.

    internal static Style Leading(MaterialChip.Kind kind, bool elevated, bool selected)
    {
        int index = ((int)kind * 2 + (elevated ? 1 : 0)) * 2 + (selected ? 1 : 0);
        // Source: Chip.kt, defaultAssistChipColors and defaultSuggestionChipColors; for the chips that take shapes,
        // defaultTonalFilterChipColors, defaultTonalElevatedFilterChipColors and defaultTonalInputChipColors, whose
        // unselected leading icon is ChipsTokens.UnselectedLeadingIconColor.
        ColorToken color = kind switch
        {
            MaterialChip.Kind.Assist or MaterialChip.Kind.Suggestion => MaterialColors.Primary,
            MaterialChip.Kind.Filter => selected ? MaterialColors.OnSecondaryContainer : MaterialColors.OnSurfaceVariant,
            _ => selected ? MaterialColors.Primary : MaterialColors.OnSurfaceVariant,
        };
        return s_leading[index] ??= IconStyle(color);
    }

    internal static Style Trailing(MaterialChip.Kind kind, bool elevated, bool selected)
    {
        int index = ((int)kind * 2 + (elevated ? 1 : 0)) * 2 + (selected ? 1 : 0);
        // Source: Chip.kt, defaultAssistChipColors: trailingIconContentColor is AssistChipTokens.IconColor. The
        // selectable chips take their Unselected and Selected TrailingIconColor tokens.
        ColorToken color = kind switch
        {
            MaterialChip.Kind.Assist => MaterialColors.Primary,
            MaterialChip.Kind.Filter or MaterialChip.Kind.Input when selected => MaterialColors.OnSecondaryContainer,
            _ => MaterialColors.OnSurfaceVariant,
        };
        return s_trailing[index] ??= IconStyle(color);
    }

    internal static Style For(MaterialChip.Kind kind, bool elevated, bool selected)
    {
        int index = ((int)kind * 2 + (elevated ? 1 : 0)) * 2 + (selected ? 1 : 0);
        return s_styles[index] ??= Build(kind, elevated, selected);
    }

    /// <summary>The colour of the state layer and the ripple.</summary>
    // Source: Surface.kt, Surface(onClick): the content colour is contentColorFor(color), which the ripple takes. The
    // selected container's is its on-colour, the elevated container's is on-surface, and a transparent container
    // leaves the colour of where the chip stands, which is on-surface over the scheme's surfaces.
    internal static ColorToken Content(bool elevated, bool selected) =>
        selected ? MaterialColors.OnSecondaryContainer : MaterialColors.OnSurface;

    private static ColorToken Label(MaterialChip.Kind kind, bool selected) => kind switch
    {
        MaterialChip.Kind.Assist => MaterialColors.OnSurface,
        MaterialChip.Kind.Filter or MaterialChip.Kind.Input => selected ? MaterialColors.OnSecondaryContainer : MaterialColors.OnSurfaceVariant,
        _ => MaterialColors.OnSurfaceVariant,
    };

    private static Style Build(MaterialChip.Kind kind, bool elevated, bool selected)
    {
        bool selectable = kind is MaterialChip.Kind.Filter or MaterialChip.Kind.Input;
        bool outline = !elevated && !(selectable && selected);
        var style = new Style()
            .Foreground(Label(kind, selected))
            .CornerRadius(selectable
                ? selected ? MaterialCorners.Full : MaterialCorners.Medium
                : MaterialCorners.Small)
            .Padding(new Insets(0));

        // Source: Chip.kt, the containerColor of each chip's default colours: transparent for a flat chip, so the
        // chip shows what it stands on.
        if (selectable && selected)
            style.Background(MaterialColors.SecondaryContainer);
        else if (elevated)
            style.Background(MaterialColors.SurfaceContainerLow);
        else
            style.Background(Color.Transparent);

        if (outline)
            style.Border(1, MaterialColors.OutlineVariant); // Source: each flat chip token file's FlatOutlineWidth or UnselectedOutlineWidth.

        // Source: Chip.kt, elevatedAssistChipElevation, elevatedSuggestionChipElevation and
        // elevatedFilterChipElevation: Level1, Level2 under a hover. filterChipElevation gives a flat filter chip
        // FlatSelectedHoverContainerElevation, Level1, under a hover whether it is selected or not.
        // A press takes the chip back to its pressedElevation: Level1 elevated, Level0 flat.
        if (elevated)
            style.Shadow(Level1).Hover(static s => s.Shadow(Level2)).Pressed(static s => s.Shadow(Level1));
        else if (kind == MaterialChip.Kind.Filter)
            style.Hover(static s => s.Shadow(Level1)).Pressed(static s => s.Shadow(Level0));

        // Source: Chip.kt, ChipElevation.animateElevation and SelectableChipElevation.animateElevation: a disabled
        // chip is at its disabledElevation, Level0. The disabled container is the ripple's fill, drawn from the scheme.
        style.Disabled(s => s
            .Background(Color.Transparent)
            .Shadow(Level0)
            .Border(outline ? 1 : 0, DisabledOutline));

        style.Freeze();
        return style;
    }

    private static Style IconStyle(ColorToken color)
    {
        var style = new Style().Foreground(color)
            .Disabled(static s => s.Foreground(DisabledContent).Opacity(DisabledContentOpacity));
        style.Freeze();
        return style;
    }
}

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
    private static readonly Style?[] s_inputTrailing = new Style?[4];

    // Ours: Compose elevation is handed to the mobile platform shadow. Fuju draws two desktop shadow layers.
    private static readonly Elevation Level1 = new(
        new Shadow(0, 2, new Color(0, 0, 0, 0.30f)), // Ours: desktop shadow approximation of ElevationTokens.Level1.
        new Shadow(1, 3, new Color(0, 0, 0, 0.15f))); // Ours: as above.
    private static readonly Elevation Level2 = new(
        new Shadow(0, 3, new Color(0, 0, 0, 0.30f)), // Ours: desktop shadow approximation of ElevationTokens.Level2.
        new Shadow(2, 6, new Color(0, 0, 0, 0.15f))); // Ours: as above.

    // Source: each chip token file's DisabledLabelTextColor at DisabledAlpha (0.38) and disabled outline at 0.12.
    internal static readonly ColorToken DisabledContent = ColorToken.Define(
        Color.Hex(0x1D1B20).WithAlpha(0.38f), // Source: ColorLightTokens.kt OnSurface at DisabledAlpha.
        Color.Hex(0xE6E0E9).WithAlpha(0.38f), HighContrastRole.WindowText); // Ours: as above in dark.
    private static readonly ColorToken DisabledOutline = ColorToken.Define(
        Color.Hex(0x1D1B20).WithAlpha(0.12f), // Source: ColorLightTokens.kt OnSurface at the disabled outline opacity.
        Color.Hex(0xE6E0E9).WithAlpha(0.12f), HighContrastRole.WindowText); // Ours: as above in dark.

    internal static Style Leading(MaterialChip.Kind kind, bool elevated, bool selected)
    {
        int index = ((int)kind * 2 + (elevated ? 1 : 0)) * 2 + (selected ? 1 : 0);
        ColorToken color = kind switch
        {
            MaterialChip.Kind.Assist or MaterialChip.Kind.Suggestion => MaterialColors.Primary,
            MaterialChip.Kind.Filter => selected ? MaterialColors.OnSecondaryContainer : MaterialColors.Primary,
            _ => selected ? MaterialColors.Primary : MaterialColors.OnSurfaceVariant,
        };
        return s_leading[index] ??= IconStyle(color);
    }

    internal static Style Trailing(MaterialChip.Kind kind, bool elevated, bool selected)
    {
        int index = ((int)kind * 2 + (elevated ? 1 : 0)) * 2 + (selected ? 1 : 0);
        ColorToken color = kind is MaterialChip.Kind.Filter or MaterialChip.Kind.Input && selected
            ? MaterialColors.OnSecondaryContainer
            : MaterialColors.OnSurfaceVariant;
        return s_trailing[index] ??= IconStyle(color);
    }

    internal static Style InputTrailing(bool selected, bool enabled)
    {
        int index = (enabled ? 0 : 2) + (selected ? 1 : 0);
        return s_inputTrailing[index] ??= enabled
            ? IconStyle(selected ? MaterialColors.OnSecondaryContainer : MaterialColors.OnSurfaceVariant)
            : IconStyle(DisabledContent);
    }

    internal static Style For(MaterialChip.Kind kind, bool elevated, bool selected)
    {
        int index = ((int)kind * 2 + (elevated ? 1 : 0)) * 2 + (selected ? 1 : 0);
        return s_styles[index] ??= Build(kind, elevated, selected);
    }

    internal static ColorToken Content(MaterialChip.Kind kind, bool elevated, bool selected) => kind switch
    {
        MaterialChip.Kind.Assist => MaterialColors.OnSurface,
        MaterialChip.Kind.Filter or MaterialChip.Kind.Input => selected ? MaterialColors.OnSecondaryContainer : MaterialColors.OnSurfaceVariant,
        MaterialChip.Kind.Suggestion when elevated => MaterialColors.OnSurfaceVariant,
        _ => MaterialColors.OnSurfaceVariant,
    };

    internal static ColorToken DisabledFill(MaterialChip.Kind kind, bool elevated, bool selected) =>
        elevated && (kind is MaterialChip.Kind.Assist or MaterialChip.Kind.Suggestion or MaterialChip.Kind.Filter)
            ? MaterialColors.OnSurface
            : kind is MaterialChip.Kind.Filter or MaterialChip.Kind.Input && selected ? MaterialColors.OnSurface : default;

    internal static float DisabledFillOpacity(MaterialChip.Kind kind, bool elevated, bool selected) =>
        elevated ? 0.12f : selected ? 0.12f : 0; // Source: AssistChipTokens, SuggestionChipTokens, FilterChipTokens and InputChipTokens disabled container opacity.

    private static Style Build(MaterialChip.Kind kind, bool elevated, bool selected)
    {
        ColorToken content = Content(kind, elevated, selected);
        bool selectable = kind is MaterialChip.Kind.Filter or MaterialChip.Kind.Input;
        bool outline = !elevated && !(selectable && selected);
        var style = new Style()
            .Foreground(content)
            .CornerRadius(selectable
                ? selected ? MaterialCorners.Full : MaterialCorners.Medium
                : MaterialCorners.Small)
            .Padding(new Insets(0))
            .Disabled(s => s
                .Foreground(DisabledContent)
                .Background(Color.Transparent)
                .Border(outline ? 1 : 0, DisabledOutline));

        if (selectable && selected)
            style.Background(MaterialColors.SecondaryContainer);
        else if (elevated)
            style.Background(MaterialColors.SurfaceContainerLow);
        else
            style.Background(MaterialColors.Surface);

        if (elevated)
            style.Shadow(Level1).Hover(static s => s.Shadow(Level2));

        if (outline)
            style.Border(1, MaterialColors.OutlineVariant); // Source: each flat chip token file's FlatOutlineWidth or UnselectedOutlineWidth.

        style.Pressed(static s => s.CornerRadius(MaterialCorners.Small));

        style.Freeze();
        return style;
    }

    private static Style IconStyle(ColorToken color)
    {
        var style = new Style().Foreground(color)
            .Disabled(static s => s.Foreground(DisabledContent));
        style.Freeze();
        return style;
    }
}

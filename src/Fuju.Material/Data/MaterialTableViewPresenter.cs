using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.Material.MaterialStyle;

namespace Fuju.Material;

/// <summary>
/// The core's <c>TableView</c> in Material's roles: rows that take a list item's selected container and state layers from
/// edge to edge, and headers in title small.
/// </summary>
/// <remarks>
/// Ours: Compose Material 3 has no table. The colours are the core's <see cref="TableViewStyles"/> tokens, which
/// <see cref="MaterialDesign"/> points at the roles a list item has.
/// </remarks>
public class MaterialTableViewPresenter : TableViewPresenter
{
    private static Style? s_header, s_headerSortable, s_groupHeader;

    /// <inheritdoc/>
    public override Style Header(bool sortable) => sortable
        ? s_headerSortable ??= Text(TableViewStyles.HeaderBackground, TableViewStyles.HeaderForeground)
        : s_header ??= Freeze(new Style()
            .TextStyle(MaterialTypography.TitleSmall)
            .Foreground(TableViewStyles.HeaderForegroundStatic)
            .Disabled(static s => s.Foreground(TableViewStyles.HeaderForeground.Disabled)));

    /// <inheritdoc/>
    public override Style GroupHeader =>
        s_groupHeader ??= Text(TableViewStyles.GroupHeaderBackground, TableViewStyles.GroupHeaderForeground);

    /// <inheritdoc/>
    public override void PaintRow(PaintContext context, Theme theme, in TableViewRowPaint row)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(theme);
        // The outlines of high contrast are the core's.
        if (theme.Variant == ThemeVariant.HighContrast)
        {
            base.PaintRow(context, theme, row);
            return;
        }

        var bounds = new Rect(0, 0, row.Size.Width, row.Size.Height);
        if (row.AlternateFill is { } alternate)
            context.FillRect(bounds, theme.Get(alternate));
        StateTokens fill = row.IsSelected ? TableViewStyles.RowBackgroundSelected : TableViewStyles.RowBackground;
        Color color = theme.Get(!row.IsEnabled ? fill.Disabled : row.IsPressed ? fill.Pressed : row.IsHovered ? fill.Hover : fill.Rest);
        context.FillRect(bounds, row.IsSelected ? color.WithAlpha(color.A * row.SelectionProgress) : color);
        if (row.HasGridLine)
            context.FillRect(new Rect(0, bounds.Height - 1, bounds.Width, 1), theme.Get(TableViewStyles.Divider));
    }

    private static Style Text(StateTokens background, StateTokens foreground) => Freeze(new Style()
        .TextStyle(MaterialTypography.TitleSmall)
        .Background(background.Rest)
        .Foreground(foreground.Rest)
        .Transition(StyleProperties.Background, MaterialMotionTokens.EffectsDefault)
        .Hover(s => s.Background(background.Hover).Foreground(foreground.Hover))
        .Pressed(s => s.Background(background.Pressed).Foreground(foreground.Pressed))
        .Disabled(s => s.Background(background.Disabled).Foreground(foreground.Disabled)));
}

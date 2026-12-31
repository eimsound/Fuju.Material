using Fuju.Styling;
using Fuju.Theming;
using static Fuju.Material.MaterialStyle;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The core's <c>GridView</c> in Material's roles: tiles with a card's corners, a list item's selected container, and a
/// round primary check on a selected one.
/// </summary>
/// <remarks>
/// Ours: Compose Material 3 has no grid of selectable tiles. The colours are the core's <see cref="GridViewStyles"/>
/// tokens, which <see cref="MaterialDesign"/> points at Material's roles.
/// </remarks>
public class MaterialGridViewPresenter : GridViewPresenter
{
    private const float MarkSize = 24, MarkGlyph = 16;
    private static Style? s_tile, s_tileSelected, s_mark, s_groupHeader;

    /// <inheritdoc/>
    public override Style Tile(bool selected) => selected
        ? s_tileSelected ??= Freeze(Shape(GridViewStyles.TileSelectedBackground)
            .Foreground(MaterialColors.OnSecondaryContainer)
            .Border(GridViewStyles.SelectionBorderThickness, GridViewStyles.SelectionBorder.Rest)
            .BackgroundInsideBorder()
            .Disabled(static s => s.BorderColor(GridViewStyles.SelectionBorder.Disabled)))
        : s_tile ??= Freeze(Shape(GridViewStyles.TileBackground));

    /// <inheritdoc/>
    public override float SelectionMarkMargin => 8;

    /// <inheritdoc/>
    public override Node? SelectionMark() => Stack(Icon(Glyphs.Checkmark).Width(MarkGlyph).Height(MarkGlyph))
        .Width(MarkSize).Height(MarkSize).AlignItems(Align.Center)
        .Style(s_mark ??= Freeze(new Style()
            .Background(GridViewStyles.SelectionBadgeBackground)
            .Foreground(GridViewStyles.SelectionBadgeForeground)
            .CornerRadius(MaterialCorners.Full)
            .Disabled(static s => s.Background(GridViewStyles.SelectionBadgeDisabledBackground)
                .Foreground(GridViewStyles.SelectionBadgeDisabledForeground))));

    /// <summary>A group's header, as <see cref="MaterialUI.ListHeading"/> is.</summary>
    /// <param name="content">The content.</param>
    public override Node GroupHeader(Node content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return Stack(content).AlignItems(Align.Start).Style(s_groupHeader ??= Freeze(new Style()
            .TextStyle(MaterialTypography.TitleSmall)
            .Foreground(MaterialListTokens.Supporting)
            .Padding(new Insets(MaterialListTokens.HorizontalPadding, 16, MaterialListTokens.HorizontalPadding, 8))));
    }

    private static Style Shape(StateTokens background) => new Style()
        .Background(background.Rest)
        .CornerRadius(MaterialCorners.Medium) // Source: FilledCardTokens.ContainerShape, CornerMedium.
        .Transition(StyleProperties.Background, MaterialMotionTokens.EffectsDefault)
        .Hover(s => s.Background(background.Hover))
        .Pressed(s => s.Background(background.Pressed))
        .Disabled(s => s.Background(background.Disabled))
        .FocusVisible(static s => s.FocusVisual());
}

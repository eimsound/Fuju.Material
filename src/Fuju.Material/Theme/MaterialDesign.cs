using Fuju.Controls;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3 Expressive as the design for what Fuju's core draws itself.</summary>
/// <remarks>
/// Install it before the first window with <see cref="Install"/>. The class is open so an application can change one
/// presenter while keeping the rest of Material. Material controls remain explicit factories in this package.
/// </remarks>
public class MaterialDesign : Design
{
    private static MaterialDesign? s_instance;
    private PopupPresenter? _popups;
    private MenuPresenter? _menus;
    private TextFieldPresenter? _textFields;
    private SelectionIndicatorPresenter? _selectionIndicator;
    private ListPresenter? _lists;
    private TableViewPresenter? _tables;
    private GridViewPresenter? _grids;
    private ScrollBarPresenter? _scrollBars;

    /// <summary>Creates a Material design; use <see cref="Instance"/> for the package's standard design.</summary>
    protected MaterialDesign()
    {
    }

    /// <summary>The standard Material design.</summary>
    public static MaterialDesign Instance => s_instance ??= new MaterialDesign();

    /// <summary>Installs Material as the application's core design. Call before creating the first window.</summary>
    public static void Install() => AppTheme.Design = Instance;

    /// <inheritdoc/>
    public override PopupPresenter Popups => _popups ??= new MaterialPopupPresenter();

    /// <inheritdoc/>
    public override MenuPresenter Menus => _menus ??= new MaterialMenuPresenter();

    /// <inheritdoc/>
    public override TextFieldPresenter TextFields => _textFields ??= new MaterialTextFieldPresenter();

    /// <inheritdoc/>
    public override SelectionIndicatorPresenter SelectionIndicator => _selectionIndicator ??= new MaterialSelectionIndicatorPresenter();

    /// <inheritdoc/>
    public override ListPresenter Lists => _lists ??= new MaterialListPresenter();

    /// <inheritdoc/>
    public override TableViewPresenter Tables => _tables ??= new MaterialTableViewPresenter();

    /// <inheritdoc/>
    public override GridViewPresenter Grids => _grids ??= new MaterialGridViewPresenter();

    /// <inheritdoc/>
    public override ScrollBarPresenter ScrollBars => _scrollBars ??= new MaterialScrollBarPresenter();

    /// <inheritdoc/>
    /// <remarks>The core's loading glyph uses Material's on-surface-variant role.</remarks>
    public override Node LoadingIndicator(float size) => UI.Icon(Glyphs.More).Width(size).Height(size).Color(MaterialCoreColors.ForegroundSecondary);

    /// <inheritdoc/>
    protected override void SetTokens(ThemeBuilder theme, ThemeVariant variant)
    {
        if (variant != ThemeVariant.HighContrast)
            SetCoreTokens(theme);
        else
        {
            // Ours: the container is all that shows a row's selection here, so in high contrast it is the system's
            // highlight, which stands apart from the window as a container role need not.
            theme.Set(ListViewStyles.ItemBackgroundSelected.Rest, MaterialCoreColors.Accent)
                .Set(ListViewStyles.ItemForegroundSelected.Rest, MaterialCoreColors.OnAccent);
        }

        // Source: androidx.compose.material3 1.5.0, ShapeTokens.kt cornerSmall (8 dp) and TypeScaleTokens.kt.
        theme.Set(ThemeMetrics.CornerRadius, 8)
            .Set(ThemeTextStyles.Default, new TextStyle(FontFamily.System, 16, 24))
            .Set(ThemeTextStyles.Small, new TextStyle(FontFamily.System, 12, 16))
            // Ours: a core flyout, which Compose has not, casts the shadow a menu does (MenuDefaults.ShadowElevation,
            // ElevationTokens.Level2), and none in a high-contrast theme.
            .Set(ThemeElevation.Popup, variant == ThemeVariant.HighContrast ? default : MaterialElevation.Level2Shadow);
    }

    internal static void SetCoreTokens(ThemeBuilder theme) => theme
        .Set(ThemeColors.Foreground, MaterialCoreColors.Foreground)
        .Set(ThemeColors.ForegroundSecondary, MaterialCoreColors.ForegroundSecondary)
        .Set(ThemeColors.ForegroundDisabled, MaterialCoreColors.ForegroundDisabled)
        .Set(ThemeColors.WindowBackground, MaterialCoreColors.WindowBackground)
        .Set(ThemeColors.FocusOuter, MaterialCoreColors.FocusOuter)
        .Set(ThemeColors.FocusInner, MaterialCoreColors.FocusInner)
        .Set(ThemeColors.SelectionBackground, MaterialCoreColors.SelectionBackground)
        .Set(ThemeColors.SelectionForeground, MaterialCoreColors.SelectionForeground)
        .Set(ThemeColors.Surface, MaterialCoreColors.Surface)
        .Set(ThemeColors.SurfaceBorder, MaterialCoreColors.SurfaceBorder)
        .Set(ThemeColors.HoverForeground, MaterialCoreColors.HoverForeground)
        .Set(ThemeColors.Accent, MaterialCoreColors.Accent)
        .Set(ThemeColors.OnAccent, MaterialCoreColors.OnAccent)
        .Set(ThemeColors.StrongBorder, MaterialCoreColors.StrongBorder)
        .Set(ThemeColors.Critical, MaterialCoreColors.Critical)
        .Set(ThemeColors.Caution, MaterialCoreColors.Caution)
        .Set(ThemeColors.Success, MaterialCoreColors.Success)
        .Set(ThemeColors.HoverFill, MaterialCoreColors.HoverFill)
        .Set(ThemeColors.PressedFill, MaterialCoreColors.PressedFill)
        .Set(ThemeColors.Divider, MaterialColors.OutlineVariant) // Source: DividerTokens.Color.
        // Source: CheckboxDefaults.defaultCheckboxColors: a disabled box is on-surface at 0.38 under a surface mark.
        .Set(ThemeColors.AccentDisabled, MaterialCoreColors.ForegroundDisabled)
        .Set(ThemeColors.OnAccentDisabled, MaterialColors.Surface)
        // Ours: Compose styles a link itself; a link's text is primary, as a text button's is.
        .Set(ThemeColors.Link, MaterialColors.Primary)
        .Set(ThemeColors.LinkPointerOver, MaterialColors.Primary)
        .Set(ThemeColors.LinkPressed, MaterialColors.Primary)
        .Set(ThemeColors.LinkDisabled, MaterialCoreColors.ForegroundDisabled)
        // Ours: the strong fill is a part that must stand out from any surface, the outline role's use.
        .Set(ThemeColors.StrongFill, MaterialColors.Outline)
        .Set(ThemeColors.StrongFillDisabled, MaterialCoreColors.ForegroundDisabled)
        // Source: ListTokens.ItemSelectedContainerColor and ItemSelectedLabelTextColor. A tree's tokens follow the list's.
        // Ours: Compose has no table and no grid of selectable tiles; theirs are a selected list item's.
        .Set(ListViewStyles.ItemForeground.Pressed, MaterialColors.OnSurface)
        .Set(ListViewStyles.ItemBackgroundSelected.Rest, MaterialColors.SecondaryContainer)
        .Set(ListViewStyles.ItemBackgroundSelected.Hover, MaterialCoreColors.SelectedHoverFill)
        .Set(ListViewStyles.ItemBackgroundSelected.Pressed, MaterialCoreColors.SelectedPressedFill)
        .Set(ListViewStyles.ItemForegroundSelected.Rest, MaterialColors.OnSecondaryContainer)
        .Set(ListViewStyles.ItemForegroundSelected.Hover, MaterialColors.OnSecondaryContainer)
        .Set(ListViewStyles.ItemForegroundSelected.Pressed, MaterialColors.OnSecondaryContainer)
        .Set(TableViewStyles.RowBackgroundSelected.Rest, MaterialColors.SecondaryContainer)
        .Set(TableViewStyles.RowBackgroundSelected.Hover, MaterialCoreColors.SelectedHoverFill)
        .Set(TableViewStyles.RowBackgroundSelected.Pressed, MaterialCoreColors.SelectedPressedFill)
        .Set(TableViewStyles.RowBackgroundSelected.Disabled, MaterialCoreColors.HoverFill)
        .Set(TableViewStyles.RowForegroundSelected, MaterialColors.OnSecondaryContainer)
        .Set(TableViewStyles.HeaderBackground.Hover, MaterialCoreColors.HoverFill)
        .Set(GridViewStyles.TileSelectedBackground.Rest, MaterialColors.SecondaryContainer)
        .Set(GridViewStyles.TileSelectedBackground.Hover, MaterialCoreColors.SelectedHoverFill)
        .Set(GridViewStyles.TileSelectedBackground.Pressed, MaterialCoreColors.SelectedPressedFill);
}


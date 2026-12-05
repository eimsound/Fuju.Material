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
    /// <remarks>The core's loading glyph uses Material's on-surface-variant role.</remarks>
    public override Node LoadingIndicator(float size) => UI.Icon(Glyphs.More).Width(size).Height(size).Color(MaterialCoreColors.ForegroundSecondary);

    /// <inheritdoc/>
    protected override void SetTokens(ThemeBuilder theme, ThemeVariant variant)
    {
        if (variant != ThemeVariant.HighContrast)
            SetCoreTokens(theme);

        // Source: androidx.compose.material3 1.5.0, ShapeTokens.kt cornerSmall (8 dp) and TypeScaleTokens.kt.
        theme.Set(ThemeMetrics.CornerRadius, 8)
            .Set(ThemeTextStyles.Default, new TextStyle(FontFamily.System, 16, 24))
            .Set(ThemeTextStyles.Small, new TextStyle(FontFamily.System, 12, 16))
            .Set(ThemeElevation.Popup, variant == ThemeVariant.HighContrast ? default : Elevation.ForDepth(3, variant == ThemeVariant.Dark));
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
        .Set(ThemeColors.Success, MaterialCoreColors.Success);
}

/// <summary>Aliases from core roles to Material roles, so theme overrides of a Material role reach core-drawn parts.</summary>
public static class MaterialCoreColors
{
    /// <summary>The core's default text and icon colour.</summary>
    public static readonly ColorToken Foreground = ColorToken.DefineAlias(MaterialColors.OnSurface, HighContrastRole.WindowText);
    /// <summary>The core's secondary text colour.</summary>
    public static readonly ColorToken ForegroundSecondary = ColorToken.DefineAlias(MaterialColors.OnSurfaceVariant, HighContrastRole.ButtonText);
    /// <summary>The core's disabled text colour.</summary>
    public static readonly ColorToken ForegroundDisabled = ColorToken.DefineAlias(MaterialColors.OnSurfaceVariant, HighContrastRole.GrayText);
    /// <summary>The window background.</summary>
    public static readonly ColorToken WindowBackground = ColorToken.DefineAlias(MaterialColors.Background, HighContrastRole.Window);
    /// <summary>The outer focus ring.</summary>
    public static readonly ColorToken FocusOuter = ColorToken.DefineAlias(MaterialColors.Secondary, HighContrastRole.WindowText);
    /// <summary>The inner focus ring.</summary>
    public static readonly ColorToken FocusInner = ColorToken.DefineAlias(MaterialColors.OnSecondary, HighContrastRole.Window);
    /// <summary>The selected-text fill.</summary>
    public static readonly ColorToken SelectionBackground = ColorToken.DefineAlias(MaterialColors.Primary, HighContrastRole.Highlight);
    /// <summary>The selected-text foreground.</summary>
    public static readonly ColorToken SelectionForeground = ColorToken.DefineAlias(MaterialColors.OnPrimary, HighContrastRole.HighlightText);
    /// <summary>Core popup surfaces use Material's surface container.</summary>
    public static readonly ColorToken Surface = ColorToken.DefineAlias(MaterialColors.SurfaceContainer, HighContrastRole.Window);
    /// <summary>Core popup borders use Material's outline variant.</summary>
    public static readonly ColorToken SurfaceBorder = ColorToken.DefineAlias(MaterialColors.OutlineVariant, HighContrastRole.WindowText);
    /// <summary>Foreground on a core hover surface.</summary>
    public static readonly ColorToken HoverForeground = ColorToken.DefineAlias(MaterialColors.OnSurface, HighContrastRole.HighlightText);
    /// <summary>The core accent.</summary>
    public static readonly ColorToken Accent = ColorToken.DefineAlias(MaterialColors.Primary, HighContrastRole.Highlight);
    /// <summary>Content on the core accent.</summary>
    public static readonly ColorToken OnAccent = ColorToken.DefineAlias(MaterialColors.OnPrimary, HighContrastRole.HighlightText);
    /// <summary>Strong core borders use Material's outline.</summary>
    public static readonly ColorToken StrongBorder = ColorToken.DefineAlias(MaterialColors.Outline, HighContrastRole.Highlight);
    /// <summary>Critical status uses Material error.</summary>
    public static readonly ColorToken Critical = ColorToken.DefineAlias(MaterialColors.Error, HighContrastRole.WindowText);
    /// <summary>Caution status uses the Material tertiary role.</summary>
    public static readonly ColorToken Caution = ColorToken.DefineAlias(MaterialColors.Tertiary, HighContrastRole.WindowText);
    /// <summary>Success status uses the Material primary role.</summary>
    public static readonly ColorToken Success = ColorToken.DefineAlias(MaterialColors.Primary, HighContrastRole.WindowText);
}

/// <summary>Material's minimal surface treatment for core popups.</summary>
public class MaterialPopupPresenter : PopupPresenter
{
    private Style? _surface;

    /// <inheritdoc/>
    public override Style Surface => _surface ??= Frozen(new Style()
        .Background(ThemeColors.Surface)
        .Border(1, ThemeColors.SurfaceBorder)
        .Foreground(ThemeColors.Foreground)
        .BackgroundInsideBorder()
        .CornerRadius(MaterialCorners.Small)
        .Elevation(ThemeElevation.Popup));

    /// <inheritdoc/>
    public override Node AnimateMenu(Node surface, PopupNode popup)
    {
        if (MaterialMenuStyles.TryGet(popup, out var variant))
            return surface.Style(variant == MaterialMenus.Variant.Vibrant ? MaterialMenuStyles.Vibrant : MaterialMenuStyles.Standard)
                .Enter(s => s.Opacity(0).Translate(0, popup.OpeningDirection == PopupDirection.Below ? -12 : 12));
        return base.AnimateMenu(surface, popup);
    }

    /// <inheritdoc/>
    public override Node ToolTip(Node content) => MaterialTooltipStyles.Plain(content);
}

/// <summary>The shared, frozen plain tooltip style and its content surface.</summary>
internal static class MaterialTooltipStyles
{
    private static readonly Style s_plain = CreatePlainStyle();

    private static Style CreatePlainStyle()
    {
        var style = new Style()
        .Background(MaterialColors.InverseSurface)
        .Foreground(MaterialColors.InverseOnSurface)
        .CornerRadius(MaterialCorners.ExtraSmall)
        .TextStyle(MaterialTypography.BodySmall);
        style.Freeze();
        return style;
    }

    internal static Node Plain(Node content) => UI.Stack(content)
        .Padding(8, 4, 8, 4)
        .Style(s_plain)
        .MinWidth(40)
        .MinHeight(24)
        // Source: androidx.compose.material3 TooltipDefaults.plainTooltipMaxWidth (Tooltip.kt), 200.dp.
        .MaxWidth(200);
}

/// <summary>Material surface roles and measurements for the core text editor's frame.</summary>
public class MaterialTextFieldPresenter : TextFieldPresenter
{
    private Style? _field;
    private Style? _innerButton;

    /// <summary>
    /// The field's inner buttons — clear, and reveal for a password — show a round state layer, as Material's icon
    /// buttons do; the core's own is a small square suited to a compact desktop field.
    /// </summary>
    public override Style InnerButton => _innerButton ??= Freeze(new Style()
        .CornerRadius(MaterialCorners.Full)
        .Foreground(ThemeColors.ForegroundSecondary)
        .Hover(static s => s.Background(ThemeColors.HoverFill).Foreground(ThemeColors.HoverForeground))
        .Pressed(static s => s.Background(ThemeColors.PressedFill).Foreground(ThemeColors.HoverForeground)));

    /// <inheritdoc/>
    public override Style Field => _field ??= Freeze(new Style()
        .Background(ThemeColors.Surface)
        .Foreground(ThemeColors.Foreground)
        .Border(1, ThemeColors.SurfaceBorder)
        .CornerRadius(MaterialCorners.ExtraSmall)
        .BackgroundInsideBorder(true)
        .Padding(new Insets(12, 8, 12, 8))
        .Cursor(CursorShape.Text)
        .Hover(static s => s.BorderColor(ThemeColors.ForegroundSecondary))
        .Focused(static s => s.BorderColor(ThemeColors.Accent))
        .Disabled(static s => s.Foreground(ThemeColors.ForegroundDisabled).BorderColor(ThemeColors.Divider)));

    /// <inheritdoc/>
    public override float MinHeight => 56;

}

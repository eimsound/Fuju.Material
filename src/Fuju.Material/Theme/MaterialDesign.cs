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
        .Set(ThemeColors.Success, MaterialCoreColors.Success);
}


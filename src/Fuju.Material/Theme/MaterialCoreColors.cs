using Fuju.Theming;

namespace Fuju.Material;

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

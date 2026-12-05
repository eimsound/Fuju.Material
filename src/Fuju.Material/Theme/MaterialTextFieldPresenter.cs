using Fuju.Controls;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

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

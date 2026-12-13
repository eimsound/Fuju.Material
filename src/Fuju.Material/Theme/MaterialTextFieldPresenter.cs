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
    /// <remarks>
    /// The core's text field drawn as Compose's <c>OutlinedTextField</c> without a label: the outline, hovered outline
    /// and focused outline roles, the extra small corner and the input's padding. The package's own text fields
    /// (<c>MaterialUI.OutlinedTextField</c> and <c>MaterialUI.FilledTextField</c>) are the full components.
    /// </remarks>
    public override Style Field => _field ??= Freeze(new Style()
        .Background(ThemeColors.Surface)
        .Foreground(ThemeColors.Foreground)
        .Border(1, MaterialColors.Outline) // Source: OutlinedTextFieldTokens.OutlineWidth and OutlineColor.
        .CornerRadius(MaterialCorners.ExtraSmall) // Source: OutlinedTextFieldTokens.ContainerShape.
        .BackgroundInsideBorder(true)
        // Source: TextFieldDefaults.contentPaddingWithoutLabel, TextFieldPadding (16) at the sides.
        // Ours: 8 above and below, which with the least height centres one line as 16 does and keeps a field of several
        // lines compact; the core lays the editor out inside this padding.
        .Padding(new Insets(16, 8, 16, 8))
        .Cursor(CursorShape.Text)
        .Hover(static s => s.BorderColor(MaterialColors.OnSurface)) // Source: OutlinedTextFieldTokens.HoverOutlineColor.
        // Source: OutlinedTextFieldTokens.FocusOutlineColor. Ours: the focused outline stays 1 wide where
        // FocusOutlineWidth is 2, since a style's border width is part of the field's layout.
        .Focused(static s => s.BorderColor(MaterialColors.Primary))
        // Ours: OutlinedTextFieldTokens.DisabledOutlineColor is on-surface at 0.12, which no role carries; the core's
        // divider role stands in.
        .Disabled(static s => s.Foreground(ThemeColors.ForegroundDisabled).BorderColor(ThemeColors.Divider)));

    /// <inheritdoc/>
    public override float MinHeight => 56; // Source: TextFieldDefaults.MinHeight.

}

using Fuju.Controls;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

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

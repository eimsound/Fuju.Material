using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.Material.MaterialStyle;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 navigation drawer roles, shapes and motion.</summary>
public static class MaterialNavigationDrawerStyles
{
    // Source: NavigationDrawer.kt, DrawerDefaults.standardContainerColor (NavigationDrawerTokens.StandardContainerColor).
    /// <summary>Permanent and dismissible drawer surface role.</summary>
    public static readonly ColorToken PermanentContainer = MaterialColors.Surface;
    // Source: NavigationDrawer.kt, DrawerDefaults.modalContainerColor (NavigationDrawerTokens.ModalContainerColor).
    /// <summary>Modal drawer surface role.</summary>
    public static readonly ColorToken ModalContainer = MaterialColors.SurfaceContainerLow;
    // Source: NavigationDrawer.kt, contentColorFor(drawerContainerColor): onSurface for both containers. It is also what
    // an unselected destination's ripple and state layer are drawn in, since its transparent Surface keeps the sheet's
    // content colour.
    /// <summary>The sheet's content role, which an unselected destination's state layer is drawn in.</summary>
    public static readonly ColorToken Content = MaterialColors.OnSurface;
    // Source: NavigationDrawer.kt, NavigationDrawerItemDefaults.colors, selectedContainerColor.
    /// <summary>Selected destination indicator.</summary>
    public static readonly ColorToken ActiveIndicator = MaterialColors.SecondaryContainer;
    // Source: NavigationDrawer.kt, NavigationDrawerItemDefaults.colors, selectedIconColor and selectedTextColor. It is
    // also the selected Surface's content colour, so the selected destination's state layer is drawn in it.
    /// <summary>Selected icon and label, and the selected destination's state layer.</summary>
    public static readonly ColorToken ActiveContent = MaterialColors.OnSecondaryContainer;
    // Source: NavigationDrawer.kt, NavigationDrawerItemDefaults.colors, unselectedIconColor and unselectedTextColor.
    /// <summary>Inactive icon and label.</summary>
    public static readonly ColorToken InactiveContent = MaterialColors.OnSurfaceVariant;
    /// <summary>Modal light-dismiss scrim.</summary>
    public static readonly ColorToken Scrim = MaterialColors.Scrim;

    // Ours: NavigationDrawerItem has no enabled parameter. A destination that cannot be chosen shows its icon and label
    // at the 0.38 the bar's and the rail's NavigationItemColors give a disabled destination's content.
    /// <summary>The opacity of a disabled destination's icon and label.</summary>
    public const float DisabledContentOpacity = MaterialStateLayer.Disabled;

    // Source: NavigationDrawer.kt, AnchoredDraggableDefaultAnimationSpec, TweenSpec(durationMillis = 256) on the default
    // FastOutSlowInEasing: what DrawerState's AnchoredDraggableState settles with once a drag is released.
    internal static readonly Motion DragSettle = Motion.Milliseconds(256, MaterialMotion.Legacy);

    // Source: NavigationDrawer.kt, DrawerPositionalThreshold: a released drawer goes to the anchor it is nearer.
    internal const float PositionalThreshold = 0.5f;

    // Ours: how far a press moves before it is a drag, so that a press that slips a few pixels is still a click. 8 is
    // the touch slop Compose's draggable waits for on a touch screen.
    internal const float DragSlop = MaterialPointerSlop.Touch;

    private static Style? s_indicator;
    private static Style? s_activeItem, s_item, s_container;

    // Source: NavigationDrawer.kt, ModalDrawerSheet's drawerShape, DrawerDefaults.shape
    // (NavigationDrawerTokens.ContainerShape, CornerLargeEnd). PermanentDrawerSheet and DismissibleDrawerSheet default to
    // RectangleShape, and no sheet casts a shadow: each passes its elevation as tonalElevation only.
    /// <summary>The modal drawer's container shape: <c>CornerLargeEnd</c>, the end corners rounded by 16.</summary>
    public static Style Container => s_container ??= Freeze(new Style().CornerRadius(RelativeCornerRadii.End(16)));

    /// <summary>Active pill indicator.</summary>
    public static Style Indicator => s_indicator ??= Freeze(new Style().Background(ActiveIndicator).CornerRadius(MaterialCorners.Full));

    // Source: NavigationDrawer.kt, NavigationDrawerItem: a Surface in containerColor(selected), which changes at once,
    // clipped to NavigationDrawerTokens.ActiveIndicatorShape (CornerFull). The hover, focus and press indications are the
    // Surface's ripple, drawn over this container.
    /// <summary>The destination's container for the current selection state: the pill, or nothing.</summary>
    public static Style Item(bool selected) => selected
        ? s_activeItem ??= Freeze(new Style().Background(ActiveIndicator).CornerRadius(MaterialCorners.Full))
        : s_item ??= Freeze(new Style().CornerRadius(MaterialCorners.Full));
}

using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Builds Material 3 floating toolbars and floating toolbars with a floating action button beside them.</summary>
/// <remarks>
/// The horizontal and vertical, standard and vibrant forms follow androidx.compose.material3 1.5.0, FloatingToolbar.kt.
/// A toolbar with a FAB is a <see cref="MaterialFloatingToolbarNode"/>. Not offered: the leading and trailing content a
/// toolbar without a FAB hides while collapsed, a FAB at the start or the top (FloatingToolbarHorizontalFabPosition,
/// FloatingToolbarVerticalFabPosition), and FloatingToolbarDefaults.exitAlwaysScrollBehavior, which slides a whole
/// toolbar off the screen.
/// </remarks>
public static class MaterialFloatingToolbar
{
    /// <summary>The least height of a horizontal toolbar and the least width of a vertical one.</summary>
    public const float ContainerSize = 64; // Source: FloatingToolbar.kt, FloatingToolbarDefaults.ContainerSize (FloatingToolbarTokens.ContainerHeight).

    /// <summary>The padding between a toolbar's edge and its content, on every side.</summary>
    public const float ContentPadding = 8; // Source: FloatingToolbar.kt, FloatingToolbarDefaults.ContentPadding (ContainerLeadingSpace and ContainerTrailingSpace on all four sides).

    /// <summary>The space between a toolbar and the FAB beside it.</summary>
    public const float ToolbarToFabGap = 8; // Source: FloatingToolbar.kt, FloatingToolbarDefaults.ToolbarToFabGap.

    /// <summary>The FAB's size beside an expanded toolbar.</summary>
    public const float ExpandedFabSize = 56; // Source: FloatingToolbar.kt, FloatingToolbarDefaults.FabSizeRange.start (FabBaselineTokens.ContainerWidth).

    /// <summary>The FAB's size once the toolbar has collapsed, and the least cross size of a toolbar with a FAB.</summary>
    public const float CollapsedFabSize = 80; // Source: FloatingToolbar.kt, FloatingToolbarDefaults.FabSizeRange.endInclusive (FabMediumTokens.ContainerWidth).

    /// <summary>How far the content scrolls before a bound toolbar collapses or expands.</summary>
    public const float ScrollDistanceThreshold = 40; // Source: FloatingToolbar.kt, FloatingToolbarDefaults.ScrollDistanceThreshold.

    // Ours: Compose hands an elevation level to the platform's shadow; Fuju draws two blurred copies of the shape, so the
    // levels are described as an ambient shadow of 30 % black and a directional one of 15 % black, as the package's
    // buttons describe theirs. Raster parity with a real capture is not claimed.
    private static readonly Elevation Level1 = new(
        new Shadow(0, 2, new Color(0, 0, 0, 0.30f)), // Ours: the ambient shadow of the two-layer approximation.
        new Shadow(1, 3, new Color(0, 0, 0, 0.15f))); // Ours: the directional shadow of the two-layer approximation.
    private static readonly Elevation Level2 = new(
        new Shadow(0, 2, new Color(0, 0, 0, 0.30f)), // Ours: the ambient shadow of the two-layer approximation.
        new Shadow(2, 5, new Color(0, 0, 0, 0.15f))); // Ours: the directional shadow of the two-layer approximation.

    // Ours: level 3 is the shadow the package's FABs rest at (MaterialFabStyles.Level3), so that a hovered toolbar FAB
    // and a resting FAB, both at 6 dp in Compose, look the same.
    private static readonly Elevation Level3 = MaterialFabStyles.Level3;

    // Source: FloatingToolbar.kt, HorizontalFloatingToolbar with a FAB: `expandedShadowElevation =
    // ContainerExpandedElevationWithFab` (ElevationTokens.Level1) and `collapsedShadowElevation =
    // ContainerCollapsedElevationWithFab` (Level0), animated with FloatingToolbarDefaults.animationSpec (FastSpatial).
    internal static readonly Style ExpandedWithFab = MaterialStyle.Freeze(new Style().Shadow(Level1)
        .Transition(StyleProperties.Shadow, MaterialMotion.SpatialFast));
    internal static readonly Style CollapsedWithFab = MaterialStyle.Freeze(new Style()
        .Transition(StyleProperties.Shadow, MaterialMotion.SpatialFast));

    private static readonly Style StandardFabStyle = FabStyle(vibrant: false);
    private static readonly Style VibrantFabStyle = FabStyle(vibrant: true);

    /// <summary>A horizontal floating toolbar, at least 64 high.</summary>
    internal static Node Horizontal(params Node[] actions) => Surface(Strip(actions, vertical: false), vertical: false, vibrant: false);
    /// <summary>A horizontal floating toolbar with a FAB after it.</summary>
    internal static MaterialFloatingToolbarNode HorizontalWithFab(Node fab, params Node[] actions) => WithFab(fab, actions, vertical: false, vibrant: false);
    /// <summary>A horizontal floating toolbar in the vibrant colours.</summary>
    internal static Node VibrantHorizontal(params Node[] actions) => Surface(Strip(actions, vertical: false), vertical: false, vibrant: true);
    /// <summary>A horizontal vibrant floating toolbar with a FAB after it.</summary>
    internal static MaterialFloatingToolbarNode VibrantHorizontalWithFab(Node fab, params Node[] actions) => WithFab(fab, actions, vertical: false, vibrant: true);
    /// <summary>A vertical floating toolbar, at least 64 wide.</summary>
    internal static Node Vertical(params Node[] actions) => Surface(Strip(actions, vertical: true), vertical: true, vibrant: false);
    /// <summary>A vertical floating toolbar with a FAB below it.</summary>
    internal static MaterialFloatingToolbarNode VerticalWithFab(Node fab, params Node[] actions) => WithFab(fab, actions, vertical: true, vibrant: false);
    /// <summary>A vertical floating toolbar in the vibrant colours.</summary>
    internal static Node VibrantVertical(params Node[] actions) => Surface(Strip(actions, vertical: true), vertical: true, vibrant: true);
    /// <summary>A vertical vibrant floating toolbar with a FAB below it.</summary>
    internal static MaterialFloatingToolbarNode VibrantVerticalWithFab(Node fab, params Node[] actions) => WithFab(fab, actions, vertical: true, vibrant: true);

    /// <summary>
    /// The FAB FloatingToolbarDefaults.StandardFloatingActionButton and VibrantFloatingActionButton make for a toolbar:
    /// it fills the size the toolbar gives it, 56 beside an expanded toolbar and 80 beside a collapsed one.
    /// </summary>
    internal static Node Fab(string name, Func<VectorPath> icon, Action onClick, bool vibrant)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(onClick);
        // Source: FloatingActionButton.kt, FloatingActionButtonDefaults.shape: FabBaselineTokens.ContainerShape, CornerLarge.
        // The icon is the 24 dp one an Icon is by default.
        Node content = Stack(Icon(icon).Width(24).Height(24)).AlignItems(Align.Center);
        return new MaterialRipple(vibrant ? MaterialColors.OnTertiaryContainer : MaterialColors.OnPrimaryContainer, MaterialCorners.Large)
            .Wrap(content)
            .Style(vibrant ? VibrantFabStyle : StandardFabStyle)
            .Clickable(onClick).Role(SemanticRole.Button).AccessibleName(name).ClicksOnEnter();
    }

    /// <summary>Creates a toolbar with a toggle FAB, whose expanded state the caller holds.</summary>
    internal static MaterialFloatingToolbarNode Create(Func<bool> expanded, Action<bool> onExpandedChange,
        string toggleName, VectorPath openIcon, VectorPath closeIcon, bool vertical = false, bool vibrant = false,
        params Func<Action, Node>[] actions)
    {
        ArgumentNullException.ThrowIfNull(expanded);
        ArgumentNullException.ThrowIfNull(onExpandedChange);
        ArgumentException.ThrowIfNullOrWhiteSpace(toggleName);
        ArgumentNullException.ThrowIfNull(openIcon);
        ArgumentNullException.ThrowIfNull(closeIcon);
        ArgumentNullException.ThrowIfNull(actions);
        if (actions.Any(static action => action is null))
        {
            throw new ArgumentException("Toolbar action factories cannot contain null.", nameof(actions));
        }

        MaterialFloatingToolbarNode? node = null;
        var nodes = new Node[actions.Length];
        for (int i = 0; i < nodes.Length; i++)
            nodes[i] = actions[i](() => node?.SetExpanded(false));
        // Ours: Compose's toolbar takes whatever FAB the caller gives it and leaves `expanded` to the caller. This form
        // makes the FAB the toolbar's own toggle, with one icon for each state, because that is the control a desktop
        // application asks for most; the state is still the caller's.
        // The icon follows the node's state, which is tracked whatever the caller's function reads.
        node = new MaterialFloatingToolbarNode(expanded, onExpandedChange, Strip(nodes, vertical),
            (isExpanded, setExpanded) => Fab(toggleName, () => isExpanded() ? closeIcon : openIcon, () => setExpanded(!isExpanded()), vibrant),
            vertical, vibrant);
        MaterialFloatingToolbarNode created = node;
        created.Toggle.Semantics(s => s.Expanded(created.IsExpanded));
        return node;
    }

    private static MaterialFloatingToolbarNode WithFab(Node fab, Node[] actions, bool vertical, bool vibrant)
    {
        ArgumentNullException.ThrowIfNull(fab);
        return new MaterialFloatingToolbarNode(static () => true, static _ => { }, Strip(actions, vertical), fab, vertical, vibrant);
    }

    // Source: FloatingToolbar.kt, HorizontalFloatingToolbarLayout and VerticalFloatingToolbarLayout: the content is a Row
    // (a Column) with nothing between its children, centred across the toolbar. FloatingToolbarTokens.ContainerBetweenSpace
    // (4 dp) is not read by the component.
    private static Node Strip(Node[] actions, bool vertical)
    {
        ArgumentNullException.ThrowIfNull(actions);
        if (actions.Any(static node => node is null))
        {
            throw new ArgumentException("Toolbar actions cannot contain null.", nameof(actions));
        }

        return vertical ? Column(actions).AlignItems(Align.Center) : Row(actions).AlignItems(Align.Center);
    }

    // Source: FloatingToolbar.kt, HorizontalFloatingToolbarLayout: `heightIn(min = ContainerSize)`, the container colour
    // behind the ContainerShape (CornerFull), `padding(contentPadding)`, `Arrangement.Center`, and no shadow
    // (ContainerExpandedElevation and ContainerCollapsedElevation are Level0).
    private static Node Surface(Node strip, bool vertical, bool vibrant) =>
        Colours(Stack(strip).AlignItems(Align.Center), vibrant)
            .Padding(ContentPadding)
            .MinWidth(vertical ? ContainerSize : 0).MinHeight(vertical ? 0 : ContainerSize);

    // Source: FloatingToolbar.kt, FloatingToolbarDefaults.standardFloatingToolbarColors and vibrantFloatingToolbarColors:
    // SurfaceContainer or PrimaryContainer, with contentColorFor each as the content colour.
    // Ours: Compose gives the toolbar no role and no name. A desktop screen reader is told it is a toolbar, named
    // "Toolbar" until the caller names it with AccessibleName.
    internal static T Colours<T>(T surface, bool vibrant)
        where T : Node => surface
        .Background(vibrant ? MaterialColors.PrimaryContainer : MaterialColors.SurfaceContainer)
        .Foreground(vibrant ? MaterialColors.OnPrimaryContainer : MaterialColors.OnSurface)
        .CornerRadius(MaterialCorners.Full).Clip()
        .Role(SemanticRole.Toolbar).AccessibleName("Toolbar");

    // Source: FloatingToolbar.kt, FloatingToolbarDefaults.StandardFloatingActionButton and VibrantFloatingActionButton:
    // PrimaryContainer (TertiaryContainer when vibrant) with contentColorFor it, and
    // `FloatingActionButtonDefaults.elevation(defaultElevation = Level2, pressedElevation = Level2, focusedElevation =
    // Level2, hoveredElevation = Level3)`. internal/Elevation.kt gives the 120 ms incoming and 150 ms outgoing change.
    private static Style FabStyle(bool vibrant)
    {
        var incoming = Motion.Milliseconds(120, MaterialMotion.Legacy); // Source: internal/Elevation.kt, DefaultIncomingSpec.
        var outgoing = Motion.Milliseconds(150, Easing.CubicBezier(0.40f, 0, 0.60f, 1)); // Source: internal/Elevation.kt, DefaultOutgoingSpec.
        return MaterialStyle.Freeze(new Style()
            .Background(vibrant ? MaterialColors.TertiaryContainer : MaterialColors.PrimaryContainer)
            .Foreground(vibrant ? MaterialColors.OnTertiaryContainer : MaterialColors.OnPrimaryContainer)
            .CornerRadius(MaterialCorners.Large).Shadow(Level2)
            .Transition(StyleProperties.Shadow, outgoing)
            .Hover(s => s.Shadow(Level3).Transition(StyleProperties.Shadow, incoming))
            .Pressed(s => s.Shadow(Level2).Transition(StyleProperties.Shadow, incoming)));
    }
}

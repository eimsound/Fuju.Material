using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Where a horizontal floating toolbar's FAB sits: FloatingToolbar.kt's <c>FloatingToolbarHorizontalFabPosition</c>.</summary>
public enum MaterialFloatingToolbarHorizontalFabPosition : byte
{
    /// <summary>Before the toolbar, at the logical start.</summary>
    Start,

    /// <summary>After the toolbar, at the logical end: the default.</summary>
    End,
}

/// <summary>Where a vertical floating toolbar's FAB sits: FloatingToolbar.kt's <c>FloatingToolbarVerticalFabPosition</c>.</summary>
public enum MaterialFloatingToolbarVerticalFabPosition : byte
{
    /// <summary>Above the toolbar.</summary>
    Top,

    /// <summary>Below the toolbar: the default.</summary>
    Bottom,
}

/// <summary>Builds Material 3 floating toolbars and floating toolbars with a floating action button beside them.</summary>
/// <remarks>
/// The horizontal and vertical, standard and vibrant forms follow androidx.compose.material3 1.5.0, FloatingToolbar.kt.
/// A toolbar with a FAB is a <see cref="MaterialFloatingToolbarNode"/>. A toolbar without one hides its leading and
/// trailing content while it is collapsed, and a <see cref="MaterialFloatingToolbarScrollBehavior"/> slides either kind
/// off the edge of its parent as the content scrolls. The forms that take <c>expanded</c> also take the toolbar's
/// colours, content padding, corner and shadow elevations.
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

    // The shadow of each level is MaterialElevation's, the package's one table, so that a hovered toolbar FAB and a
    // resting FAB, both at 6 dp in Compose, cast the same shadow.
    private static readonly Elevation Level1 = MaterialElevation.Level1Shadow;
    private static readonly Elevation Level2 = MaterialElevation.Level2Shadow;
    private static readonly Elevation Level3 = MaterialElevation.Level3Shadow;

    // Source: FloatingToolbar.kt, HorizontalFloatingToolbar with a FAB: `expandedShadowElevation =
    // ContainerExpandedElevationWithFab` (ElevationTokens.Level1) and `collapsedShadowElevation =
    // ContainerCollapsedElevationWithFab` (Level0), animated with FloatingToolbarDefaults.animationSpec (FastSpatial).
    // Without a FAB both are ContainerExpandedElevation and ContainerCollapsedElevation, Level0.
    private const float ExpandedElevationWithFab = 1;
    private static readonly Style Level1Shadow = ShadowStyleOf(Level1);
    private static readonly Style NoShadow = ShadowStyleOf(default);

    private static readonly Style StandardFabStyle = FabStyle(MaterialFloatingToolbarColors.Standard);
    private static readonly Style VibrantFabStyle = FabStyle(MaterialFloatingToolbarColors.Vibrant);

    /// <summary>A horizontal floating toolbar, at least 64 high.</summary>
    internal static Node Horizontal(params Node[] actions) => Create(actions, vertical: false, vibrant: false);
    /// <summary>A horizontal floating toolbar with a FAB after it.</summary>
    internal static MaterialFloatingToolbarNode HorizontalWithFab(Node fab, params Node[] actions) => WithFab(fab, actions, vertical: false, vibrant: false);
    /// <summary>A horizontal floating toolbar in the vibrant colours.</summary>
    internal static Node VibrantHorizontal(params Node[] actions) => Create(actions, vertical: false, vibrant: true);
    /// <summary>A horizontal vibrant floating toolbar with a FAB after it.</summary>
    internal static MaterialFloatingToolbarNode VibrantHorizontalWithFab(Node fab, params Node[] actions) => WithFab(fab, actions, vertical: false, vibrant: true);
    /// <summary>A vertical floating toolbar, at least 64 wide.</summary>
    internal static Node Vertical(params Node[] actions) => Create(actions, vertical: true, vibrant: false);
    /// <summary>A vertical floating toolbar with a FAB below it.</summary>
    internal static MaterialFloatingToolbarNode VerticalWithFab(Node fab, params Node[] actions) => WithFab(fab, actions, vertical: true, vibrant: false);
    /// <summary>A vertical floating toolbar in the vibrant colours.</summary>
    internal static Node VibrantVertical(params Node[] actions) => Create(actions, vertical: true, vibrant: true);
    /// <summary>A vertical vibrant floating toolbar with a FAB below it.</summary>
    internal static MaterialFloatingToolbarNode VibrantVerticalWithFab(Node fab, params Node[] actions) => WithFab(fab, actions, vertical: true, vibrant: true);

    /// <summary>
    /// The FAB FloatingToolbarDefaults.StandardFloatingActionButton and VibrantFloatingActionButton make for a toolbar:
    /// it fills the size the toolbar gives it, 56 beside an expanded toolbar and 80 beside a collapsed one.
    /// </summary>
    internal static Node Fab(string name, Func<VectorPath> icon, Action onClick, bool vibrant,
        MaterialFloatingToolbarColors? colors = null)
    {
        if (name is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(onClick);
        // Source: FloatingActionButton.kt, FloatingActionButtonDefaults.shape: FabBaselineTokens.ContainerShape, CornerLarge.
        // The icon is the 24 dp one an Icon is by default.
        Node content = Stack(Icon(icon).Width(24).Height(24)).AlignItems(Align.Center);
        MaterialFloatingToolbarColors roles = colors ?? (vibrant ? MaterialFloatingToolbarColors.Vibrant : MaterialFloatingToolbarColors.Standard);
        Style style = colors is null ? vibrant ? VibrantFabStyle : StandardFabStyle : FabStyle(roles);
        return new MaterialRipple(roles.FabContent, MaterialCorners.Large)
            .Wrap(content)
            .Style(style)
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
            vertical, Look(vibrant, withFab: true));
        MaterialFloatingToolbarNode created = node;
        created.Toggle.Semantics(s => s.Expanded(created.IsExpanded));
        return node;
    }

    private static MaterialFloatingToolbarNode WithFab(Node fab, Node[] actions, bool vertical, bool vibrant)
    {
        ArgumentNullException.ThrowIfNull(fab);
        return new MaterialFloatingToolbarNode(static () => true, static _ => { }, Strip(actions, vertical), fab, vertical,
            Look(vibrant, withFab: true));
    }

    /// <summary>
    /// Creates a toolbar with the caller's FAB, as FloatingToolbar.kt's HorizontalFloatingToolbar and
    /// VerticalFloatingToolbar with a <c>floatingActionButton</c>: the caller holds <paramref name="expanded"/>, and
    /// the FAB may sit before the toolbar.
    /// </summary>
    internal static MaterialFloatingToolbarNode CreateWithFab(Func<bool> expanded, Node fab, Node[] content, bool vertical,
        bool fabFirst, MaterialFloatingToolbarLook look, MaterialFloatingToolbarScrollBehavior? scrollBehavior,
        Action<bool>? onExpandedChange)
    {
        ArgumentNullException.ThrowIfNull(expanded);
        ArgumentNullException.ThrowIfNull(fab);
        return new MaterialFloatingToolbarNode(expanded, onExpandedChange ?? (static _ => { }), Strip(content, vertical),
            (_, _) => fab, vertical, look, fabFirst, scrollBehavior);
    }

    /// <summary>
    /// The look of one toolbar: the caller's colours, padding, corner and shadow elevations, or the defaults for its form.
    /// </summary>
    /// <remarks>Source: FloatingToolbar.kt, the defaults of HorizontalFloatingToolbar and VerticalFloatingToolbar:
    /// standardFloatingToolbarColors (vibrantFloatingToolbarColors for the vibrant form), ContentPadding, ContainerShape
    /// and the expanded and collapsed elevations, Level1 and Level0 beside a FAB and Level0 without one.</remarks>
    internal static MaterialFloatingToolbarLook Look(bool vibrant, bool withFab, MaterialFloatingToolbarColors? colors = null,
        Insets? contentPadding = null, MetricToken? cornerRadius = null, float? expandedShadowElevation = null,
        float? collapsedShadowElevation = null)
    {
        Insets padding = contentPadding ?? new Insets(ContentPadding);
        if (!IsDistance(padding.Start) || !IsDistance(padding.Top) || !IsDistance(padding.End) || !IsDistance(padding.Bottom))
            throw new ArgumentOutOfRangeException(nameof(contentPadding));
        float expandedElevation = expandedShadowElevation ?? (withFab ? ExpandedElevationWithFab : 0);
        if (!IsDistance(expandedElevation))
            throw new ArgumentOutOfRangeException(nameof(expandedShadowElevation));
        float collapsedElevation = collapsedShadowElevation ?? 0;
        if (!IsDistance(collapsedElevation))
            throw new ArgumentOutOfRangeException(nameof(collapsedShadowElevation));
        return new MaterialFloatingToolbarLook(
            colors ?? (vibrant ? MaterialFloatingToolbarColors.Vibrant : MaterialFloatingToolbarColors.Standard),
            padding, cornerRadius ?? MaterialCorners.Full, expandedElevation, collapsedElevation);

        static bool IsDistance(float value) => float.IsFinite(value) && value >= 0;
    }

    /// <summary>The style that casts the shadow of <paramref name="elevation"/> and animates a change to it.</summary>
    /// <remarks>Source: FloatingToolbar.kt, the layouts' <c>animateDpAsState(..., FloatingToolbarDefaults.animationSpec())</c>
    /// and HorizontalFloatingToolbarWithFabLayout's shadow on the expanded progress, both FastSpatial.</remarks>
    internal static Style ShadowStyle(float elevation) => elevation switch
    {
        0 => NoShadow,
        ExpandedElevationWithFab => Level1Shadow,
        _ => ShadowStyleOf(MaterialElevation.ShadowFor(elevation)),
    };

    private static Style ShadowStyleOf(Elevation shadow) => MaterialStyle.Freeze(
        (shadow == default ? new Style() : new Style().Shadow(shadow))
            .Transition(StyleProperties.Shadow, MaterialMotionTokens.SpatialFast));

    /// <summary>
    /// Creates a toolbar without a FAB, as FloatingToolbar.kt's HorizontalFloatingToolbarLayout and
    /// VerticalFloatingToolbarLayout: the content between leading and trailing content that show only while the toolbar
    /// is expanded.
    /// </summary>
    internal static Node Create(Node[] content, bool vertical, bool vibrant, Func<bool>? expanded = null,
        Node[]? leadingContent = null, Node[]? trailingContent = null,
        MaterialFloatingToolbarScrollBehavior? scrollBehavior = null, Action<bool>? onExpandedChange = null,
        string? accessibleName = null, MaterialFloatingToolbarLook? look = null)
    {
        MaterialFloatingToolbarLook paint = look ?? Look(vibrant, withFab: false);
        if (accessibleName is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        // Source: FloatingToolbar.kt, HorizontalFloatingToolbarLayout and VerticalFloatingToolbarLayout: a Row (Column)
        // of the leading content, the content and the trailing content, each a Row (Column) of its own with nothing
        // between its children, `Arrangement.Center` along the toolbar and centred across it.
        // FloatingToolbarTokens.ContainerBetweenSpace (4 dp) is not read by the component.
        Node? leading = leadingContent is { Length: > 0 } ? Strip(leadingContent, vertical) : null;
        Node? trailing = trailingContent is { Length: > 0 } ? Strip(trailingContent, vertical) : null;
        var centre = new MaterialFloatingToolbarContent(Strip(content, vertical), leading, trailing, vertical,
            expanded ?? (static () => true));
        var slots = new List<Node>(3);
        if (centre.Leading is { } lead)
            slots.Add(lead.TestId("material-floating-toolbar-leading"));
        slots.Add(centre.TestId("material-floating-toolbar-content"));
        if (centre.Trailing is { } trail)
            slots.Add(trail.TestId("material-floating-toolbar-trailing"));
        Node row = vertical
            ? Column([.. slots]).AlignItems(Align.Center).Justify(Justify.Center)
            : Row([.. slots]).AlignItems(Align.Center).Justify(Justify.Center);
        // Source: the same layouts: `heightIn(min = ContainerSize)` (widthIn for the vertical one), the container colour
        // behind the shape (ContainerShape, CornerFull, by default), `padding(contentPadding)`, and the shadow of the
        // expanded or collapsed elevation (both Level0 by default).
        Node surface = Colours(row, paint, accessibleName)
            .Padding(paint.Padding)
            .MinWidth(vertical ? ContainerSize : 0).MinHeight(vertical ? 0 : ContainerSize);
        if (paint.ExpandedElevation > 0 || paint.CollapsedElevation > 0)
        {
            Style expandedShadow = ShadowStyle(paint.ExpandedElevation), collapsedShadow = ShadowStyle(paint.CollapsedElevation);
            Func<bool> isExpanded = expanded ?? (static () => true);
            surface.Style(() => isExpanded() ? expandedShadow : collapsedShadow);
        }
        if (onExpandedChange is not null)
        {
            // Source: FloatingToolbar.kt, customToolbarActions: a custom accessibility action expands a collapsed
            // toolbar and collapses an expanded one.
            // Ours: Compose's actions override the caller's state inside the toolbar, which also stays expanded while
            // touch exploration is on. Fuju has no signal that a screen reader is running, so the actions ask the
            // caller for the change and keep both actions available with stable identities.
            surface.AccessibleAction(static () => MaterialText.FloatingToolbarExpand, () => onExpandedChange(true));
            surface.AccessibleAction(static () => MaterialText.FloatingToolbarCollapse, () => onExpandedChange(false));
        }

        return scrollBehavior is null ? surface : scrollBehavior.Host(surface);
    }

    // Source: FloatingToolbar.kt, HorizontalFloatingToolbarLayout and VerticalFloatingToolbarLayout: the content is a Row
    // (a Column) with nothing between its children, centred across the toolbar.
    private static Node Strip(Node[] actions, bool vertical)
    {
        ArgumentNullException.ThrowIfNull(actions);
        if (actions.Any(static node => node is null))
        {
            throw new ArgumentException("Toolbar actions cannot contain null.", nameof(actions));
        }

        return vertical ? Column(actions).AlignItems(Align.Center) : Row(actions).AlignItems(Align.Center);
    }

    // Source: FloatingToolbar.kt, FloatingToolbarDefaults.standardFloatingToolbarColors and vibrantFloatingToolbarColors:
    // SurfaceContainer or PrimaryContainer, with contentColorFor each as the content colour.
    // Ours: Compose gives the toolbar no role and no name. A desktop screen reader is told it is a toolbar, named
    // "Toolbar" until the caller names it with AccessibleName.
    internal static T Colours<T>(T surface, MaterialFloatingToolbarLook look, string? accessibleName = null)
        where T : Node => surface
        .Background(look.Colors.ToolbarContainer)
        .Foreground(look.Colors.ToolbarContent)
        .CornerRadius(look.Corner).Clip()
        .Role(SemanticRole.Toolbar).DefaultName(() => accessibleName ?? MaterialText.Toolbar);

    // Source: FloatingToolbar.kt, FloatingToolbarDefaults.StandardFloatingActionButton and VibrantFloatingActionButton:
    // PrimaryContainer (TertiaryContainer when vibrant) with contentColorFor it, and
    // `FloatingActionButtonDefaults.elevation(defaultElevation = Level2, pressedElevation = Level2, focusedElevation =
    // Level2, hoveredElevation = Level3)`. internal/Elevation.kt gives the 120 ms incoming and 150 ms outgoing change.
    private static Style FabStyle(MaterialFloatingToolbarColors colors)
    {
        var incoming = Motion.Milliseconds(120, MaterialMotion.Legacy); // Source: internal/Elevation.kt, DefaultIncomingSpec.
        var outgoing = Motion.Milliseconds(150, Easing.CubicBezier(0.40f, 0, 0.60f, 1)); // Source: internal/Elevation.kt, DefaultOutgoingSpec.
        return MaterialStyle.Freeze(new Style()
            .Background(colors.FabContainer)
            .Foreground(colors.FabContent)
            .CornerRadius(MaterialCorners.Large).Shadow(Level2)
            .Transition(StyleProperties.Shadow, outgoing)
            .Hover(s => s.Shadow(Level3).Transition(StyleProperties.Shadow, incoming))
            .Pressed(s => s.Shadow(Level2).Transition(StyleProperties.Shadow, incoming)));
    }
}

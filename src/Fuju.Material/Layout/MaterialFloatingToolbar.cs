using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Builds Material 3 floating toolbars and floating toolbars with an independent FAB.</summary>
/// <remarks>Horizontal/vertical, standard/vibrant, and WithFab variants follow Compose Material 3 1.5.0 FloatingToolbar.kt and FloatingToolbarTokens at AndroidX revision 919e948eaa351c590e7e6fc89d4014fad7a6e78c. Compose has separate overloads for a floating toolbar and for a floating toolbar with an independent FAB; it does not define a distinct docked toolbar form. Compose scrollBehavior also supports nested-scroll offsets and fling settling. The desktop binding here reacts to wheel/trackpad direction and preserves the host's scroll handling.</remarks>
public static class MaterialFloatingToolbar
{
    /// <summary>A horizontal floating toolbar with 64 px minimum height.</summary>
    internal static Node Horizontal(params Node[] actions) => Build(actions, vertical: false, withFab: false, null);
    /// <summary>The official horizontal floating-toolbar-with-FAB form, with separate toolbar and FAB surfaces.</summary>
    internal static Node HorizontalWithFab(Node fab, params Node[] actions) => Build(actions, vertical: false, withFab: true, fab);
    /// <summary>A horizontal floating toolbar with the vibrant primary-container treatment.</summary>
    internal static Node VibrantHorizontal(params Node[] actions) => Build(actions, vertical: false, withFab: false, null, vibrant: true);
    /// <summary>The official horizontal vibrant floating-toolbar-with-FAB form.</summary>
    internal static Node VibrantHorizontalWithFab(Node fab, params Node[] actions) => Build(actions, vertical: false, withFab: true, fab, vibrant: true);
    /// <summary>A vertical floating toolbar with 64 px minimum width.</summary>
    internal static Node Vertical(params Node[] actions) => Build(actions, vertical: true, withFab: false, null);
    /// <summary>The official vertical floating-toolbar-with-FAB form, with separate toolbar and FAB surfaces.</summary>
    internal static Node VerticalWithFab(Node fab, params Node[] actions) => Build(actions, vertical: true, withFab: true, fab);
    /// <summary>A vertical floating toolbar with the vibrant primary-container treatment.</summary>
    internal static Node VibrantVertical(params Node[] actions) => Build(actions, vertical: true, withFab: false, null, vibrant: true);
    /// <summary>The official vertical vibrant floating-toolbar-with-FAB form.</summary>
    internal static Node VibrantVerticalWithFab(Node fab, params Node[] actions) => Build(actions, vertical: true, withFab: true, fab, vibrant: true);

    /// <summary>Creates a controlled floating toolbar bound to tracked caller state. Its toggle remains available as action slots enter and exit.</summary>
    /// <param name="expanded">A getter that reads reactive Fuju state. External changes update the toolbar without invoking <paramref name="onExpandedChange"/>.</param>
    /// <param name="onExpandedChange">Receives toggle, selection, Escape and scroll state changes; write the reactive state read by <paramref name="expanded"/>.</param>
    /// <param name="toggleName">Accessible name of the FAB toggle.</param>
    /// <param name="openIcon">Icon shown while collapsed.</param>
    /// <param name="closeIcon">Icon shown while expanded.</param>
    /// <param name="vertical">Whether the toolbar is vertical.</param>
    /// <param name="vibrant">Whether it uses the primary-container treatment.</param>
    /// <param name="actions">Factories in leading-to-trailing or top-to-bottom order. Each receives a close-after-selection action.</param>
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
        return new MaterialFloatingToolbarNode(expanded, onExpandedChange, toggleName, openIcon, closeIcon, vertical, vibrant, actions);
    }

    private static Node Build(Node[] actions, bool vertical, bool withFab, Node? fab, bool vibrant = false)
    {
        ArgumentNullException.ThrowIfNull(actions);
        if (actions.Any(static node => node is null))
        {
            throw new ArgumentException("Toolbar actions cannot contain null.", nameof(actions));
        }
        if (withFab)
        {
            ArgumentNullException.ThrowIfNull(fab);
        }
        Node strip = vertical ? (Node)Column(actions).Gap(4).AlignItems(Align.Center) : Row(actions).Gap(4).AlignItems(Align.Center);
        Node toolbar = Surface(strip, vertical, vibrant);
        if (!withFab)
        {
            return toolbar;
        }
        return vertical
            ? (Node)Column(toolbar, fab!).Gap(8).AlignItems(Align.Center)
            : Row(toolbar, fab!).Gap(8).AlignItems(Align.Center);
    }

    internal static Node Surface(Node content, bool vertical, bool vibrant) => content
        .Background(vibrant ? MaterialColors.PrimaryContainer : MaterialColors.SurfaceContainer)
        .Foreground(vibrant ? MaterialColors.OnPrimaryContainer : MaterialColors.OnSurface)
        .CornerRadius(MaterialCorners.Full).Padding(new Insets(8, 0, 8, 0))
        .MinWidth(vertical ? 64 : 0).MinHeight(vertical ? 0 : 64)
        .Role(SemanticRole.Toolbar).AccessibleName("Toolbar");
}


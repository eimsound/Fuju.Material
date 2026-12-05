using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3's surface: the passive node, and the clickable and selectable forms Surface.kt adds.</summary>
public static class MaterialSurface
{
    /// <summary>Creates a passive surface around the content.</summary>
    /// <param name="content">The content, laid out at the surface's own size.</param>
    internal static MaterialSurfaceNode Create(Node content) => new(content);

    /// <summary>Makes a configured surface clickable: a button that presses like one, with the shared ripple, focus ring
    /// and button semantics.</summary>
    /// <param name="surface">The surface, configured before it is handed over — its fill, shape and content role are what
    /// the button draws and clips to.</param>
    /// <param name="onClick">What activating it does.</param>
    /// <param name="name">The accessible name.</param>
    internal static Node Clickable(MaterialSurfaceNode surface, Action onClick, string name) =>
        Wrap(surface, onClick, name, isSelected: null, onSelected: null, SemanticRole.Button);

    /// <summary>Makes a configured surface selectable: a check box in semantics that shows the shared press indication and
    /// keeps a selected state the caller owns.</summary>
    /// <param name="surface">The surface, configured before it is handed over.</param>
    /// <param name="isSelected">Reads the selected state; tracked.</param>
    /// <param name="onSelected">Called with the next state when the surface is activated.</param>
    /// <param name="name">The accessible name.</param>
    /// <param name="role">The role assistive technologies see; a check box by default.</param>
    internal static Node Selectable(MaterialSurfaceNode surface, Func<bool> isSelected, Action<bool> onSelected,
        string name, SemanticRole role = SemanticRole.CheckBox)
    {
        ArgumentNullException.ThrowIfNull(isSelected);
        ArgumentNullException.ThrowIfNull(onSelected);
        return Wrap(surface, onClick: null, name, isSelected, onSelected, role);
    }

    /// <summary>
    /// The content role paired with a background role, as Compose's <c>contentColorFor</c>: a container's content on the
    /// container, the on-surface role for every surface role, and the pairing each of the fixed roles carries.
    /// </summary>
    /// <param name="fill">The background role.</param>
    internal static ColorToken ContentColorFor(ColorToken fill) =>
        fill == MaterialColors.Primary ? MaterialColors.OnPrimary
        : fill == MaterialColors.PrimaryContainer ? MaterialColors.OnPrimaryContainer
        : fill == MaterialColors.PrimaryFixed ? MaterialColors.OnPrimaryFixed
        : fill == MaterialColors.PrimaryFixedDim ? MaterialColors.OnPrimaryFixed
        : fill == MaterialColors.Secondary ? MaterialColors.OnSecondary
        : fill == MaterialColors.SecondaryContainer ? MaterialColors.OnSecondaryContainer
        : fill == MaterialColors.SecondaryFixed ? MaterialColors.OnSecondaryFixed
        : fill == MaterialColors.SecondaryFixedDim ? MaterialColors.OnSecondaryFixed
        : fill == MaterialColors.Tertiary ? MaterialColors.OnTertiary
        : fill == MaterialColors.TertiaryContainer ? MaterialColors.OnTertiaryContainer
        : fill == MaterialColors.Error ? MaterialColors.OnError
        : fill == MaterialColors.ErrorContainer ? MaterialColors.OnErrorContainer
        : fill == MaterialColors.InverseSurface ? MaterialColors.InverseOnSurface
        : fill == MaterialColors.InversePrimary ? MaterialColors.OnPrimary
        : fill == MaterialColors.SurfaceVariant ? MaterialColors.OnSurfaceVariant
        : fill == MaterialColors.Background ? MaterialColors.OnBackground
        : MaterialColors.OnSurface;

    private static Node Wrap(MaterialSurfaceNode surface, Action? onClick, string name,
        Func<bool>? isSelected, Action<bool>? onSelected, SemanticRole role)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        MetricToken shape = surface.CornerRadius;
        var ripple = new MaterialRipple(surface.ContentColor, shape)
        {
            ContentColorSource = () => surface.ContentColor,
            /* A shaped surface's indication follows the shape's outline rather than the surface's box. */
            Polygon = surface.Polygon is null ? null : () => surface.Polygon,
        };
        Node visual = ripple.Wrap(surface).Style(MaterialSurfaceStyles.Frame)
            .Role(role).AccessibleName(name);
        if (isSelected is not null)
        {
            visual.Checkable(isSelected, onSelected!).ClicksOnEnter();
            return visual;
        }

        ArgumentNullException.ThrowIfNull(onClick);
        return visual.Clickable(onClick).ClicksOnEnter();
    }
}


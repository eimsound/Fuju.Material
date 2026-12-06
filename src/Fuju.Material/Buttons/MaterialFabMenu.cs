using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Builds a Material 3 expressive FAB menu whose action nodes are rebuilt on each expansion.</summary>
/// <remarks>Item sizes and ordering follow Compose Material 3 1.5.0 FloatingActionButtonMenu.kt and FabMenuBaselineTokens at AndroidX revision 919e948eaa351c590e7e6fc89d4014fad7a6e78c. Fuju's Show/Enter/Exit transitions keep exiting nodes painted while removing them from focus, hit testing, and semantics. Outside dismissal observes focus changes from the toggle; Fuju exposes no public window-wide pointer observer or pass-through overlay, so a click on a nonfocusable background cannot dismiss the menu without intercepting that click.</remarks>
public static class MaterialFabMenu
{
    /// <summary>Creates a caller-controlled FAB menu bound to a tracked expanded-state getter.</summary>
    /// <param name="expanded">A getter that reads reactive Fuju state. External changes update the menu without invoking <paramref name="onExpandedChange"/>.</param>
    /// <param name="onExpandedChange">Receives toggle, selection and Escape state changes; write the reactive state read by <paramref name="expanded"/>.</param>
    /// <param name="toggleName">Accessible name of the FAB toggle.</param>
    /// <param name="openIcon">Icon shown while collapsed.</param>
    /// <param name="closeIcon">Icon shown while expanded.</param>
    /// <param name="items">Item factories in top-to-bottom order. Each receives an after-selection callback.</param>
    internal static MaterialFabMenuNode Create(Func<bool> expanded, Action<bool> onExpandedChange,
        string toggleName, VectorPath openIcon, VectorPath closeIcon, params Func<Action, Node>[] items)
    {
        ArgumentNullException.ThrowIfNull(expanded);
        ArgumentNullException.ThrowIfNull(onExpandedChange);
        ArgumentException.ThrowIfNullOrWhiteSpace(toggleName);
        ArgumentNullException.ThrowIfNull(openIcon);
        ArgumentNullException.ThrowIfNull(closeIcon);
        ArgumentNullException.ThrowIfNull(items);
        if (items.Any(static item => item is null))
        {
            throw new ArgumentException("Menu item factories cannot contain null.", nameof(items));
        }
        return new MaterialFabMenuNode(expanded, onExpandedChange, toggleName, openIcon, closeIcon, items);
    }

    /// <summary>Creates a labeled pill action that dismisses the menu and returns focus after its callback runs.</summary>
    internal static Func<Action, Node> Item(string label, VectorPath icon, Action onClick)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(onClick);
        return afterSelection =>
        {
            Node contents = Row(Icon(icon).Width(24).Height(24), Text(label).TextStyle(MaterialTypography.TitleMedium))
                .Gap(8).AlignItems(Align.Center).Padding(new Insets(24, 0, 24, 0));
            Action activate = () =>
            {
                try { onClick(); }
                finally { afterSelection(); }
            };
            // Source: FabMenuBaselineTokens.ListItemContainerShape is CornerFull; the container and the ripple share it.
            return new MaterialRipple(MaterialColors.OnPrimaryContainer, MaterialCorners.Full)
                .Wrap(contents).Background(MaterialColors.PrimaryContainer).Foreground(MaterialColors.OnPrimaryContainer)
                .Style(MaterialFabMenuStyles.Item)
                .CornerRadius(MaterialCorners.Full)
                .MinWidth(56).MinHeight(56).Clickable(activate).Role(SemanticRole.Button).AccessibleName(label).ClicksOnEnter();
        };
    }
}


using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The size of a FAB menu's toggle while the menu is closed. Open, every toggle is 56 px and round.</summary>
/// <remarks>Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButtonDefaults.containerSize, containerSizeMedium and containerSizeLarge.</remarks>
public enum MaterialFabMenuSize
{
    /// <summary>56 px with a 16 px corner and a 24 px icon.</summary>
    Standard,

    /// <summary>80 px with a 20 px corner and a 28 px icon.</summary>
    Medium,

    /// <summary>96 px with a 28 px corner and a 36 px icon.</summary>
    Large,
}

/// <summary>Builds a Material 3 expressive FAB menu whose action nodes are rebuilt on each expansion.</summary>
/// <remarks>Item sizes, ordering and motion follow Compose Material 3 1.5.0 FloatingActionButtonMenu.kt and FabMenuBaselineTokens at AndroidX revision 919e948eaa351c590e7e6fc89d4014fad7a6e78c. As there, an item that is fading out can still be focused and activated until it is gone. Outside dismissal observes focus changes from the toggle; Fuju exposes no public window-wide pointer observer or pass-through overlay, so a click on a nonfocusable background cannot dismiss the menu without intercepting that click.</remarks>
public static class MaterialFabMenu
{
    /// <summary>Creates a caller-controlled FAB menu bound to a tracked expanded-state getter.</summary>
    /// <param name="expanded">A getter that reads reactive Fuju state. External changes update the menu without invoking <paramref name="onExpandedChange"/>.</param>
    /// <param name="onExpandedChange">Receives toggle, selection and Escape state changes; write the reactive state read by <paramref name="expanded"/>.</param>
    /// <param name="toggleName">Accessible name of the FAB toggle.</param>
    /// <param name="openIcon">Icon shown while collapsed.</param>
    /// <param name="closeIcon">Icon shown while expanded.</param>
    /// <param name="toggleSize">The toggle's size while the menu is closed.</param>
    /// <param name="items">Item factories in top-to-bottom order. Each receives an after-selection callback.</param>
    internal static MaterialFabMenuNode Create(Func<bool> expanded, Action<bool> onExpandedChange,
        string toggleName, VectorPath openIcon, VectorPath closeIcon, MaterialFabMenuSize toggleSize, params Func<Action, Node>[] items)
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
        if (!Enum.IsDefined(toggleSize))
            throw new ArgumentOutOfRangeException(nameof(toggleSize));
        return new MaterialFabMenuNode(expanded, onExpandedChange, toggleName, openIcon, closeIcon, toggleSize, items);
    }

    /// <summary>Creates a labeled pill action that dismisses the menu and returns focus after its callback runs.</summary>
    internal static Func<Action, Node> Item(string label, VectorPath icon, Action onClick)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(onClick);
        return afterSelection =>
        {
            // Source: FloatingActionButtonMenu.kt, FloatingActionButtonMenuItem: the Row is at least
            // FabMenuItemMinWidth by FabMenuItemHeight (56), padded by FabMenuItemContentPaddingStart and End (24),
            // with its icon and text FabMenuItemContentSpacingHorizontal (8) apart and centred; the text is titleMedium.
            Node row = Row(Icon(icon).Width(24).Height(24), Text(label).TextStyle(MaterialTypography.TitleMedium))
                .Gap(8).AlignItems(Align.Center).Justify(Justify.Center).Padding(new Insets(24, 0, 24, 0))
                .MinWidth(56).MinHeight(56);
            var content = new ItemContent(row);
            Action activate = () =>
            {
                try { onClick(); }
                finally { afterSelection(); }
            };
            // Source: FabMenuBaselineTokens.ListItemContainerShape is CornerFull; the container and the ripple share it.
            // FloatingActionButtonMenuItem's Surface takes no elevation, so the item casts no shadow.
            Node pill = new MaterialRipple(MaterialColors.OnPrimaryContainer, MaterialCorners.Full)
                .Wrap(content).Background(MaterialColors.PrimaryContainer).Foreground(MaterialColors.OnPrimaryContainer)
                .CornerRadius(MaterialCorners.Full)
                .Clickable(activate).Role(SemanticRole.Button).AccessibleName(label).ClicksOnEnter();
            pill.ClipsContent = true;
            s_contents.Add(pill, content);
            return pill;
        };
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Node, ItemContent> s_contents = new();

    /// <summary>The growing content of an item made by <see cref="Item"/>, or null for any other node.</summary>
    internal static ItemContent? ContentOf(Node item) => s_contents.TryGetValue(item, out ItemContent? content) ? content : null;

    /// <summary>An item's row, laid out at a share of its width and kept against the end edge.</summary>
    /// <remarks>
    /// Source: FloatingActionButtonMenu.kt, FloatingActionButtonMenuItem: the Row's layout reports
    /// width * max(widthAnim, 0) and places the row with horizontalAlignment (End), inside the Surface, so the pill
    /// itself grows from its end edge and clips the row.
    /// </remarks>
    internal sealed class ItemContent : Layout
    {
        private float _progress = 1;

        internal ItemContent(Node row) => AddChild(row);

        /// <summary>The row's own size at its last measure.</summary>
        internal Size Natural { get; private set; }

        /// <summary>The share of the row's width the pill takes; it passes one while the spring settles.</summary>
        internal float Progress
        {
            get => _progress;
            set
            {
                if (_progress == value)
                    return;
                _progress = value;
                InvalidateLayout();
            }
        }

        /// <inheritdoc/>
        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size natural = children[0].Measure(new Constraints(0, constraints.MaxWidth, 0, constraints.MaxHeight));
            Natural = natural;
            float width = MathF.Min(natural.Width * MathF.Max(_progress, 0), constraints.MaxWidth);
            children[0].Place(width - natural.Width, 0);
            return new Size(width, natural.Height);
        }
    }
}

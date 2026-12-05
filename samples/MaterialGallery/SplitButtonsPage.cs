using System.Globalization;
using System.Runtime.CompilerServices;
using Fuju;
using Fuju.Accessibility;
using Fuju.Material;
using Fuju.Theming;
using Icons = Fuju.MaterialIcons.Outlined;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

sealed partial class SplitButtonsPage : Component
{
    [State] private partial bool Expanded { get; set; }
    [State] private partial string LastAction { get; set; } = "No action yet";

    protected override Node Build() => Sections(
        Example("Primary action with a menu",
            Column(MaterialUI.MenuSplitButton(MaterialButtonVariant.Filled, "Save", () => LastAction = "Saved",
                    "Save options", Icons.ExpandMore,
                    [MenuFlyoutItem("Save a copy", () => LastAction = "Copy saved"),
                     MenuFlyoutItem("Export", () => LastAction = "Exported")]),
                Text(() => LastAction)).Gap(12)),
        Example("Controlled trailing action",
            Column(MaterialUI.OutlinedSplitButton("Share", () => LastAction = "Shared",
                    "Share options", Icons.ExpandMore, () => Expanded, value => Expanded = value),
                Show(() => Expanded, () => Text("Share options are open"))).Gap(12)),
        Example("Sizes",
            Wrap(Enumerable.Range(0, 5).Select(i => (MaterialButtonSize)i).Reverse()
                .Select(size => (Node)MaterialUI.MenuSplitButton(MaterialButtonVariant.FilledTonal,
                    size.ToString(), () => LastAction = "Primary " + size, "Options", Icons.ExpandMore,
                    [MenuFlyoutItem("Option", () => LastAction = "Option")], size)).ToArray()).Gap(8).AlignItems(Align.Center)));
}

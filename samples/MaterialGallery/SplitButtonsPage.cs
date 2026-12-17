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
        Example("Treatments",
            Wrap(
                        MaterialUI.MenuSplitButton(MaterialButtonVariant.Elevated, "Elevated",
                            () => LastAction = "Elevated", "Elevated options", Icons.ExpandMore,
                            [MenuFlyoutItem("Save a copy", () => LastAction = "Copy saved")]),
                        MaterialUI.MenuSplitButton(MaterialButtonVariant.Filled, "Filled",
                            () => LastAction = "Filled", "Filled options", Icons.ExpandMore,
                            [MenuFlyoutItem("Save a copy", () => LastAction = "Copy saved")]),
                        MaterialUI.MenuSplitButton(MaterialButtonVariant.FilledTonal, "Tonal",
                            () => LastAction = "Tonal", "Tonal options", Icons.ExpandMore,
                            [MenuFlyoutItem("Save a copy", () => LastAction = "Copy saved")]),
                        MaterialUI.MenuSplitButton(MaterialButtonVariant.Outlined, "Outlined",
                            () => LastAction = "Outlined", "Outlined options", Icons.ExpandMore,
                            [MenuFlyoutItem("Save a copy", () => LastAction = "Copy saved")]))
                .Gap(12),
            "Four emphasis levels, each with the same trailing menu and independently operable action."),
        Example("Controlled trailing action",
            Column(MaterialUI.OutlinedSplitButton("Share", () => LastAction = "Shared",
                    "Share options", Icons.ExpandMore, () => Expanded, value => Expanded = value),
                Show(() => Expanded, () => Text("Share options are open"))).Gap(12)),
        Example("Larger labels",
            Column(
                MaterialUI.MenuSplitButton(MaterialButtonVariant.Filled, "Send", () => LastAction = "Sent",
                    "Send options", Icons.ExpandMore, [MenuFlyoutItem("Send later", () => LastAction = "Scheduled")]),
                MaterialUI.MenuSplitButton(MaterialButtonVariant.Filled, "Send", () => LastAction = "Sent",
                    "Large send options", Icons.ExpandMore, [MenuFlyoutItem("Send later", () => LastAction = "Scheduled")])
                    .Theme(theme =>
                    {
                        TextStyle label = theme.Get(MaterialTypography.LabelLarge);
                        return theme.With(b => b.Set(MaterialTypography.LabelLarge,
                            label with { Size = label.Size * 2, LineHeight = label.LineHeight * 2 }));
                    }),
                Text(() => LastAction).TextStyle(MaterialTypography.BodyMedium))
                .AlignItems(Align.Start).Gap(16),
            "The second label is twice as large. The menu button follows its height and keeps the same icon."),
        Example("Disabled",
            MaterialUI.MenuSplitButton(MaterialButtonVariant.Filled, "Disabled", static () => { },
                "Disabled options", Icons.ExpandMore, [MenuFlyoutItem("Option", static () => { })])
                .Enabled(false).AlignSelf(Align.Start),
            "The primary and the trailing action share the disabled treatment; neither opens its menu."),
        Example("Sizes",
            Wrap(Enumerable.Range(0, 5).Select(i => (MaterialButtonSize)i).Reverse()
                .Select(size => (Node)MaterialUI.MenuSplitButton(MaterialButtonVariant.FilledTonal,
                    size.ToString(), () => LastAction = "Primary " + size, "Options", Icons.ExpandMore,
                    [MenuFlyoutItem("Option", () => LastAction = "Option")], size)).ToArray()).Gap(8).AlignItems(Align.Center)));
}

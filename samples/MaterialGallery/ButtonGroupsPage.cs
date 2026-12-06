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

sealed partial class ButtonGroupsPage : Component
{
    [State] private partial bool Bold { get; set; }
    [State] private partial bool Italic { get; set; }
    [State] private partial string LastAction { get; set; } = "Choose a format";

    protected override Node Build() => Sections(
        Example("Standard group",
            Column(StandardActions(),
                Text(() => LastAction)).Gap(12)),
        Example("Standard group at narrow width (overflow)",
            Column(Row(StandardActions().Width(180), Spacer().Grow()),
                Text(() => LastAction).Wrap()).Gap(12)),
        Example("Connected icon actions",
            MaterialUI.ConnectedButtonGroup(
                MaterialUI.FilledIconButton("Undo", Icons.Undo, static () => { }),
                MaterialUI.FilledIconButton("Redo", Icons.Redo, static () => { }),
                MaterialUI.FilledIconButton("More", Icons.MoreVert, static () => { })),
            "Connected corners apply to icon buttons as well: the shared edge keeps its small inner radius and the "
                + "state layer follows the same shape."),
        Example("Connected toggles",
            MaterialUI.ConnectedToggleButtonGroup(
                new MaterialButtonGroupItem(MaterialUI.FilledToggleButton("Bold", () => Bold, value => Bold = value), () => Bold),
                new MaterialButtonGroupItem(MaterialUI.FilledToggleButton("Italic", () => Italic, value => Italic = value), () => Italic))));

    private Node StandardActions() => MaterialUI.ButtonGroupWithOverflow(
        [
            new MaterialButtonGroupAction(MaterialUI.FilledButton("Copy", () => LastAction = "Copied"), "Copy", () => LastAction = "Copied"),
            new MaterialButtonGroupAction(MaterialUI.FilledTonalButton("Paste", () => LastAction = "Pasted"), "Paste", () => LastAction = "Pasted"),
            new MaterialButtonGroupAction(MaterialUI.OutlinedButton("Cut", () => LastAction = "Cut"), "Cut", () => LastAction = "Cut"),
        ],
        Icons.MoreVert);
}

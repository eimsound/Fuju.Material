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
        Example("Connected toggles",
            MaterialButtonGroup.ConnectedToggle(
                new MaterialButtonGroupItem(MaterialButton.FilledToggle("Bold", () => Bold, value => Bold = value), () => Bold),
                new MaterialButtonGroupItem(MaterialButton.FilledToggle("Italic", () => Italic, value => Italic = value), () => Italic))));

    private Node StandardActions() => MaterialButtonGroup.StandardWithOverflow(
        [
            new MaterialButtonGroupAction(MaterialButton.Filled("Copy", () => LastAction = "Copied"), "Copy", () => LastAction = "Copied"),
            new MaterialButtonGroupAction(MaterialButton.FilledTonal("Paste", () => LastAction = "Pasted"), "Paste", () => LastAction = "Pasted"),
            new MaterialButtonGroupAction(MaterialButton.Outlined("Cut", () => LastAction = "Cut"), "Cut", () => LastAction = "Cut"),
        ],
        Icons.MoreVert);
}

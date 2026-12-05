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

sealed partial class FabMenuPage : Component
{
    [State] private partial bool Expanded { get; set; }
    [State] private partial string LastAction { get; set; } = "Choose an action";

    protected override Node Build() => Sections(
        Example("Expandable FAB menu",
            Column(MaterialFabMenu.Create(() => Expanded, value => Expanded = value, "More actions",
                    Icons.Add, Icons.Close,
                    MaterialFabMenu.Item("Create note", Icons.Add, () => LastAction = "Created a note"),
                    MaterialFabMenu.Item("Copy link", Icons.ContentCopy, () => LastAction = "Copied a link"),
                    MaterialFabMenu.Item("Archive", Icons.Archive, () => LastAction = "Archived item")),
                Text(() => LastAction)).Gap(12).AlignItems(Align.Start)),
        Example("Controlled open state",
            Column(MaterialButton.Outlined("Open menu", () => Expanded = true),
                Text(() => Expanded ? "Menu is open" : "Menu is closed")).Gap(12).AlignItems(Align.Start)));
}

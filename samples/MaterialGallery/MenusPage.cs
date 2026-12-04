using Fuju;
using Fuju.Material;
using static Fuju.UI;
using static MaterialGallery.Examples;
using Icons = Fuju.MaterialIcons.Outlined;

namespace MaterialGallery;

/// <summary>Standalone baseline menu example, awaiting registration in the shared Gallery catalog.</summary>
sealed partial class MenusPage : Component
{
    [State] private partial string Selection { get; set; } = "No action selected";

    protected override Node Build() => Sections(
        Example("Baseline dropdown menu",
            Column(
                MaterialMenus.Attach(
                    MaterialButton.Outlined("More actions", static () => { }, Icons.MoreVert),
                    () =>
                    [
                        MaterialMenus.Item("Edit", () => Selection = "Edited", Icons.Edit),
                        MaterialMenus.Item("Duplicate", () => Selection = "Duplicated", Icons.ContentCopy),
                        MaterialMenus.Separator(),
                        MaterialMenus.Item("Archive", () => Selection = "Archived", Icons.Archive),
                        MaterialMenus.Item("Delete", () => Selection = "Deleted", Icons.Delete, static () => false),
                    ]),
                Text(() => Selection)).Gap(12).AlignItems(Align.Start)));
}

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

sealed partial class NavigationDrawerPage : Component
{
    [State] private partial int Selection { get; set; }
    [State] private partial bool Open { get; set; }
    [State] private partial bool DismissibleOpen { get; set; }

    private static readonly MaterialNavigationEntry[] Entries =
    [
        MaterialNavigationEntry.Destination("Inbox", Icons.Inbox),
        MaterialNavigationEntry.Destination("Archive", Icons.Archive),
        MaterialNavigationEntry.Destination("Drafts", Icons.Edit),
        MaterialNavigationEntry.Destination("Disabled", Icons.Block, isEnabled: false),
    ];

    private Node CurrentContent() => Column(
        Text(() => Entries[Selection].Label).TextStyle(MaterialTypography.TitleLarge).Heading(3),
        Text("This page changes when you select a destination.").Wrap(),
        MaterialButton.Outlined("Close drawer", () => Open = false).AlignSelf(Align.Start))
        .Gap(12).Padding(16).AlignItems(Align.Start);

    protected override Node Build() => Sections(
        Example("Permanent drawer", MaterialNavigationDrawer.CreatePermanent(
            () => Selection, value => Selection = value, Entries, CurrentContent(),
            header: Text("Mail").TextStyle(MaterialTypography.TitleMedium))),
        Example("Dismissible drawer", Column(
            MaterialButton.FilledTonalToggle("Drawer open", () => DismissibleOpen, value => DismissibleOpen = value),
            MaterialNavigationDrawer.CreateDismissible(() => DismissibleOpen, value => DismissibleOpen = value,
                () => Selection, value => Selection = value, Entries,
                Column(Text(() => "Current page: " + Entries[Selection].Label),
                    MaterialButton.Text("Page action", () => Selection = (Selection + 1) % 3)
                        .TestId("dismissible-page-action"))
                    .Gap(12).Padding(16),
                header: Text("Mail").TextStyle(MaterialTypography.TitleMedium))
                .TestId("dismissible-navigation-drawer"))
            .Gap(12).AlignItems(Align.Start)),
        Example("Modal drawer", Column(
            MaterialButton.FilledTonal("Open navigation", () => Open = true, Icons.Menu)
                .TestId("open-navigation-drawer"),
            MaterialNavigationDrawer.CreateModal(() => Open, value => Open = value,
                () => Selection, value => Selection = value, Entries,
                Column(Text(() => "Current page: " + Entries[Selection].Label),
                    MaterialButton.Text("Close drawer", () => Open = false)).Gap(12).Padding(16),
                header: Text("Mail").TextStyle(MaterialTypography.TitleMedium))
                .TestId("modal-navigation-drawer"))
            .Gap(12).AlignItems(Align.Start)));
}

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
        MaterialNavigationEntry.Destination("Inbox", Icons.Inbox, badge: MaterialNavigationBadge.Count(24)),
        MaterialNavigationEntry.Destination("Archive", Icons.Archive, badge: MaterialNavigationBadge.Dot),
        MaterialNavigationEntry.Destination("Drafts", Icons.Edit),
        MaterialNavigationEntry.Destination("Disabled", Icons.Block, isEnabled: false),
    ];

    // NavigationDrawerTokens: a drawer's headline is TitleSmall in OnSurfaceVariant.
    private static Node Headline() => Text("Mail").TextStyle(MaterialTypography.TitleSmall)
        .Foreground(MaterialColors.OnSurfaceVariant);

    private Node CurrentContent() => Column(
        Text(() => Entries[Selection].Label).TextStyle(MaterialTypography.TitleLarge).Heading(3),
        Text("This page changes when you select a destination.").Wrap())
        .Gap(12).Padding(16).AlignItems(Align.Start);

    protected override Node Build() => Sections(
        // Ours: give the permanent layout the width of a two-pane view even in a narrow gallery.
        Example("Permanent drawer",
            ScrollView(MaterialUI.PermanentNavigationDrawer(
                    () => Selection, value => Selection = value, Entries, CurrentContent(),
                    header: Headline()).Width(640),
                ScrollAxes.Horizontal).TestId("permanent-viewport"),
            "The drawer and page share a row. In a narrow window, scroll sideways to see the page.", edgeToEdge: true),
        Example("Dismissible drawer", Column(
            MaterialUI.FilledTonalToggleButton("Drawer open", () => DismissibleOpen, value => DismissibleOpen = value),
            Text("Drag sideways on the page or drawer. It settles on the nearer side. A quick flick sends it in the direction of the flick.").Wrap(),
            MaterialUI.DismissibleNavigationDrawer(() => DismissibleOpen, value => DismissibleOpen = value,
                () => Selection, value => Selection = value, Entries,
                Column(Text(() => "Current page: " + Entries[Selection].Label),
                    MaterialUI.TextButton("Page action", () => Selection = (Selection + 1) % 3)
                        .TestId("dismissible-page-action"))
                    .Gap(12).Padding(16),
                header: Headline())
                .TestId("dismissible-navigation-drawer"))
            .Gap(12).AlignItems(Align.Start)),
        Example("Modal drawer", Column(
            MaterialUI.FilledTonalButton("Open navigation", () => Open = true, Icons.Menu)
                .TestId("open-navigation-drawer"),
            Text("Drag towards the end on the page below to pull the drawer out, and back on the scrim or the sheet to close it.").Wrap(),
            MaterialUI.ModalNavigationDrawer(() => Open, value => Open = value,
                () => Selection, value => Selection = value, Entries,
                Column(Text(() => "Current page: " + Entries[Selection].Label),
                    MaterialUI.TextButton("Close drawer", () => Open = false)).Gap(12).Padding(16),
                header: Headline())
                .TestId("modal-navigation-drawer"))
            .Gap(12).AlignItems(Align.Start)));
}

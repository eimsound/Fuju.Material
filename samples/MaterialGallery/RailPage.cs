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

sealed partial class RailPage : Component
{
    [State] private partial int Selection { get; set; }
    [State] private partial bool RailExpanded { get; set; }
    private MaterialModalNavigationRailSession? _modalRail;
    private readonly MaterialWideNavigationRailState _wideRail = new();
    private readonly MaterialWideNavigationRailState _modalWideRail = new();

    private static readonly MaterialNavigationRailEntry[] Entries =
    [
        MaterialNavigationRailEntry.Destination("Inbox", Icons.Inbox, badge: MaterialNavigationBadge.Count(3)),
        MaterialNavigationRailEntry.Destination("Archive", Icons.Archive),
        MaterialNavigationRailEntry.Destination("Drafts", Icons.Edit, badge: MaterialNavigationBadge.Dot),
    ];

    // The reference's samples put a menu button in the header, 24 in from the rail's start.
    private static Node MenuButton(MaterialWideNavigationRailState state) =>
        Stack(MaterialUI.IconButton("Expand or collapse the rail", Icons.Menu, state.Toggle))
            .Padding(new Insets(24, 0, 0, 0));

    protected override Node Build() => Sections(
        Example("Collapsed rail",
            Row(MaterialUI.NavigationRail(() => Selection, value => Selection = value, Entries).Height(300).Padding(0),
                Text(() => Entries[Selection].Label).Wrap().Grow())
                .Gap(12).AlignItems(Align.Center)),
        Example("Animated rail", Column(
            MaterialUI.FilledTonalToggleButton("Expanded", () => RailExpanded, value => RailExpanded = value),
            Row(MaterialUI.AnimatedNavigationRail(() => RailExpanded, () => Selection, value => Selection = value,
                    Entries).Height(300).Padding(0),
                Text(() => Entries[Selection].Label).Wrap().Grow()).Gap(12).AlignItems(Align.Center))),
        Example("Wide rail with a state", Column(
            Row(
                MaterialUI.FilledTonalButton("Expand", () => _wideRail.Expand()).TestId("wide-rail-expand"),
                MaterialUI.OutlinedButton("Collapse", () => _wideRail.Collapse()).TestId("wide-rail-collapse"),
                MaterialUI.TextButton("Toggle", () => _wideRail.Toggle()).TestId("wide-rail-toggle")).Gap(8),
            Text("The reference's wide rail follows a state object: 96 dp collapsed, and as wide as its widest destination "
                + "between 220 and 360 dp once expanded, square and on the surface role in both.").Wrap(),
            Row(MaterialUI.WideNavigationRail(_wideRail, () => Selection, value => Selection = value, Entries,
                        header: MenuButton(_wideRail))
                    .Height(380).Padding(0).TestId("wide-rail"),
                Text(() => Entries[Selection].Label).Wrap().Grow()).Gap(12).AlignItems(Align.Center))),
        Example("Expanded rail",
            Row(MaterialUI.NavigationRail(() => Selection, value => Selection = value, Entries,
                    MaterialNavigationRailMode.Expanded).Height(280).Padding(0),
                Text(() => Entries[Selection].Label).Wrap().Grow())
                .Gap(12).AlignItems(Align.Center)),
        Example("Modal wide rail", Column(
            Text("A collapsed rail keeps its place; its menu button grows a modal rail over a scrim, on the surface "
                + "container with a 16 dp corner. The scrim or Escape collapses it.").Wrap(),
            Row(MaterialUI.ModalWideNavigationRail(_modalWideRail, () => Selection, value => Selection = value, Entries,
                        header: () => MenuButton(_modalWideRail))
                    .Height(380).Padding(0).TestId("modal-wide-rail"),
                Text(() => Entries[Selection].Label).Wrap().Grow()).Gap(12).AlignItems(Align.Center))),
        Example("Baseline rail",
            Row(MaterialUI.BaselineNavigationRail(() => Selection, value => Selection = value, Entries,
                        header: MaterialUI.Fab("Compose", Icons.Edit, () => { }))
                    .Height(380).Padding(0),
                Text(() => Entries[Selection].Label).Wrap().Grow())
                .Gap(12).AlignItems(Align.Center)),
        Example("Modal rail that hides when collapsed", Column(
            Text("The rail slides in from the start edge; drag it back, press the scrim or Escape to close it.").Wrap(),
            MaterialUI.FilledTonalButton("Open modal rail", () =>
        {
            if (_modalRail is not { IsOpen: true })
                _modalRail = MaterialUI.ModalNavigationRail(WindowHost.Current!, () => Selection,
                    value => Selection = value, Entries);
        }, Icons.Menu))));
}

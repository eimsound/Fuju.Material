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

    private static readonly MaterialNavigationRailEntry[] Entries =
    [
        MaterialNavigationRailEntry.Destination("Inbox", Icons.Inbox),
        MaterialNavigationRailEntry.Destination("Archive", Icons.Archive),
        MaterialNavigationRailEntry.Destination("Drafts", Icons.Edit),
    ];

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
            Text("The reference's wide rail follows a state object: 96 dp on the surface role when collapsed, 220 to 360 dp "
                + "on the surface container with a 16 dp corner once expanded.").Wrap(),
            Row(MaterialUI.WideNavigationRail(_wideRail, () => Selection, value => Selection = value, Entries)
                    .Height(300).Padding(0).TestId("wide-rail"),
                Text(() => Entries[Selection].Label).Wrap().Grow()).Gap(12).AlignItems(Align.Center))),
        Example("Expanded rail",
            Row(MaterialUI.NavigationRail(() => Selection, value => Selection = value, Entries,
                    MaterialNavigationRailMode.Expanded).Height(280).Padding(0),
                Text(() => Entries[Selection].Label).Wrap().Grow())
                .Gap(12).AlignItems(Align.Center)),
        Example("Modal expanded rail", MaterialUI.FilledTonalButton("Open modal rail", () =>
        {
            if (_modalRail is not { IsOpen: true })
                _modalRail = MaterialUI.ModalNavigationRail(WindowHost.Current!, () => Selection,
                    value => Selection = value, Entries);
        }, Icons.Menu)));
}

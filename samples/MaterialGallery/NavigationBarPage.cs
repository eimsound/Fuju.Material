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

sealed partial class NavigationBarPage : Component
{
    [State] private partial int Selection { get; set; }
    [State] private partial bool Short { get; set; }
    [State] private partial bool Start { get; set; }
    [State] private partial bool Centered { get; set; }
    [State] private partial bool Narrow { get; set; }
    [State] private partial bool Rtl { get; set; }

    private static readonly MaterialNavigationEntry[] Entries =
    [
        MaterialNavigationEntry.Destination("Home", Icons.Home),
        MaterialNavigationEntry.Destination("Search", Icons.Search, badge: MaterialNavigationBadge.Dot),
        MaterialNavigationEntry.Destination("Saved", Icons.Bookmark, badge: MaterialNavigationBadge.Count(12)),
        MaterialNavigationEntry.Destination("Profile", Icons.Person),
        MaterialNavigationEntry.Destination("Disabled", Icons.Block, isEnabled: false),
    ];

    private Node Bar(float width)
    {
        MaterialNavigationEntry[] centeredEntries = Entries[..3];
        Node ShortAt(MaterialNavigationIconPosition position, MaterialShortNavigationArrangement arrangement,
            MaterialNavigationEntry[] entries) => MaterialUI.ShortNavigationBar(
                () => Selection, value => Selection = value, entries, position, arrangement)
            .Direction(() => Rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight)
            .Width(width);
        Node ShortArrangement(MaterialNavigationIconPosition position) => Show(() => Centered,
            () => ShortAt(position, MaterialShortNavigationArrangement.Centered, centeredEntries),
            () => ShortAt(position, MaterialShortNavigationArrangement.EqualWeight, Entries));
        Node ShortBar() => Show(() => Start,
            () => ShortArrangement(MaterialNavigationIconPosition.Start),
            () => ShortArrangement(MaterialNavigationIconPosition.Top));

        return Show(() => Short,
            ShortBar,
            () => MaterialUI.NavigationBar(() => Selection, value => Selection = value, Entries)
                .Direction(() => Rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight)
                .Width(width));
    }

    protected override Node Build() => Sections(
        Example("Standard and short navigation bars", Column(
            Column(
                Row(
                    MaterialUI.FilledTonalToggleButton("Short", () => Short, value => Short = value),
                    MaterialUI.FilledTonalToggleButton("Icon at start", () => Start, value => Start = value).Enabled(() => Short),
                    MaterialUI.FilledTonalToggleButton("Centered", () => Centered, value => Centered = value).Enabled(() => Short))
                    .Gap(4).AlignItems(Align.Center),
                Row(
                    MaterialUI.FilledTonalToggleButton("Narrow width", () => Narrow, value => Narrow = value),
                    MaterialUI.FilledTonalToggleButton("Right to left", () => Rtl, value => Rtl = value))
                    .Gap(4).AlignItems(Align.Center))
                .Gap(4).AlignItems(Align.Start),
            Show(() => Narrow, () => Bar(320), () => Bar(420)),
            Column(
                Text(() => "Selected destination: " + Entries[Selection].Label).TestId("navigation-bar-selection"),
                MaterialUI.TextButton("Set selection to Saved", () => Selection = 2))
                .Gap(6).AlignItems(Align.Start))
            .Gap(12).AlignItems(Align.Start)),
        Example("Labels shown for the selection only", Column(
            MaterialUI.NavigationBar(() => Selection, value => Selection = value, Entries, alwaysShowLabel: false)
                .Width(420),
            Text(() => "Selected destination: " + Entries[Selection].Label))
            .Gap(12).AlignItems(Align.Start)));
}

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

sealed partial class TabsPage : Component
{
    [State] private partial int Primary { get; set; }
    [State] private partial int Secondary { get; set; }

    protected override Node Build() => Sections(
        Example("Fixed primary tabs",
            MaterialUI.TabRow(() => Primary, value => Primary = value,
                [new("Overview"), new("Activity"), new("Details")])),
        Example("Scrollable secondary tabs",
            Column(MaterialUI.TabRow(() => Secondary, value => Secondary = value,
                    [new("Recent"), new("Collections"), new("Favorites"), new("Archived"), new("Shared"), new("Trash"), new("Unavailable", IsEnabled: false)],
                    MaterialTabKind.Secondary, MaterialTabLayout.Scrollable).Width(320))
                .AlignItems(Align.Start)),
        Example("Primary tabs with the tokens' inactive colour",
            Column(
                Text("Tab.kt's unselected colour defaults to the selected one; this row passes OnSurfaceVariant.").Wrap(),
                MaterialUI.TabRow(() => Primary, value => Primary = value,
                    [new("Overview"), new("Activity"), new("Details")],
                    unselectedContentColor: MaterialColors.OnSurfaceVariant)).Gap(8).AlignItems(Align.Stretch)),
        Example("Scrollable primary tabs: the selected tab is brought to the centre",
            Column(MaterialUI.TabRow(() => Secondary, value => Secondary = value,
                    Enumerable.Range(1, 12).Select(i => new MaterialTab($"Section {i}")).ToArray(),
                    MaterialTabKind.Primary, MaterialTabLayout.Scrollable).Width(420))
                .AlignItems(Align.Start)),
        Example("Icon above label tabs",
            MaterialUI.TabRow(() => Primary, value => Primary = value,
                [new("Photos", Icon(Icons.Image), IconAbove: true), new("Audio", Icon(Icons.MusicNote), IconAbove: true),
                 new("Files", Icon(Icons.Description), IconAbove: true)])),
        Example("Leading icon tabs",
            MaterialUI.TabRow(() => Primary, value => Primary = value,
                [new("Photos", Icon(Icons.Image)), new("Audio", Icon(Icons.MusicNote)),
                 new("Files", Icon(Icons.Description)), new("Off", Icon(Icons.Block), IsEnabled: false)])));
}

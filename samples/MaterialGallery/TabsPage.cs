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
            MaterialTabRow.Create(() => Primary, value => Primary = value,
                [new("Overview"), new("Activity"), new("Details")])),
        Example("Scrollable secondary tabs",
            Column(MaterialTabRow.Create(() => Secondary, value => Secondary = value,
                    [new("Recent"), new("Collections"), new("Favorites"), new("Archived"), new("Unavailable", IsEnabled: false)],
                    MaterialTabKind.Secondary, MaterialTabLayout.Scrollable).Width(320))
                .AlignItems(Align.Start)),
        Example("Icon and label tabs",
            MaterialTabRow.Create(() => Primary, value => Primary = value,
                [new("Photos", Icon(Icons.Image)), new("Audio", Icon(Icons.MusicNote)),
                 new("Files", Icon(Icons.Description)), new("Off", Icon(Icons.Block), IsEnabled: false)])));
}

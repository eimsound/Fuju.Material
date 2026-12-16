using System.Globalization;
using System.Runtime.CompilerServices;
using Fuju;
using Fuju.Accessibility;
using Fuju.Material;
using Fuju.Platform;
using Fuju.Theming;
using Icons = Fuju.MaterialIcons.Outlined;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

sealed partial class AppBarsPage : Component
{
    [State] private partial int Saves { get; set; }

    protected override Node Build()
    {
        var behavior = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
        var pinned = MaterialAppBarScrollBehavior.Pinned();
        var enterAlways = MaterialAppBarScrollBehavior.EnterAlways();
        var large = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
        static Node Rows(string name) => Column(Enumerable.Range(1, 24)
            .Select(i => Text($"{name} {i}").Padding(16, 8)).ToArray());
        return Sections(
            Example("Small app bar",
                Column(MaterialUI.SmallAppBar(Text("Inbox"),
                    actions: MaterialUI.TextButton("Save", () => Saves++)), Text(() => $"Saved: {Saves}"))),
            Example("Centred small app bar",
                Column(
                    Text("The title is centred in the bar and moves clear of the navigation icon or the actions only where "
                        + "it would reach under them.").Wrap(),
                    MaterialUI.CenterAlignedSmallAppBar(Text("Inbox"),
                        navigation: MaterialUI.IconButton("Back", Icons.ArrowBack, () => { }),
                        actions: Row(
                            MaterialUI.IconButton("More", Icons.MoreVert, () => { }),
                            MaterialUI.IconButton("Save", Icons.Archive, () => Saves++))),
                    Text(() => $"Saved: {Saves}")).Gap(12).AlignItems(Align.Stretch)),
            Example("Medium flexible app bar with two title slots",
                Column(MaterialUI.MediumFlexibleAppBarWithTitles(
                        Text("Library collection"),
                        Text("Library"),
                        navigation: MaterialUI.IconButton("Back", Icons.ArrowBack, () => { }),
                        actions: MaterialUI.IconButton("More", Icons.MoreVert, () => { }),
                        subtitle: Text("Scroll the list to collapse the bar."), scrollBehavior: behavior),
                    behavior.Bind(ScrollView(Rows("Collection"))).Height(180))
                    .AlignItems(Align.Stretch)),
            Example("Pinned: the container takes the scrolled colour",
                Column(MaterialUI.SmallAppBar(Text("Inbox"), subtitle: Text("Pinned"),
                        navigation: MaterialUI.IconButton("Back", Icons.ArrowBack, () => { }), scrollBehavior: pinned),
                    pinned.Bind(ScrollView(Rows("Message"))).Height(180))
                    .AlignItems(Align.Stretch)),
            Example("Enter always: the bar leaves with the scroll and returns as soon as it turns",
                Column(MaterialUI.SmallAppBar(Text("Inbox"),
                        navigation: MaterialUI.IconButton("Back", Icons.ArrowBack, () => { }), scrollBehavior: enterAlways),
                    enterAlways.Bind(ScrollView(Rows("Message"))).Height(180))
                    .Height(244).AlignItems(Align.Stretch)),
            Example("Adaptive action row",
                Column(
                    Text("The actions sit in the bar while they fit; the ones that do not are gathered behind the overflow "
                        + "indicator, which offers them in a menu. Give the row less width and it overflows sooner.").Wrap(),
                    MaterialUI.SmallAppBar(Text("Inbox"),
                        navigation: MaterialUI.IconButton("Back", Icons.ArrowBack, () => { }),
                        actions: MaterialUI.AppBarRow(
                        [
                            MaterialAppBarItem.Action("Archive", Icons.Archive, () => { }),
                            MaterialAppBarItem.Action("Delete", Icons.Delete, () => { }),
                            MaterialAppBarItem.Action("Share", Icons.ContentCopy, () => { }),
                            MaterialAppBarItem.Action("Edit", Icons.Edit, () => { }),
                        ])),
                    MaterialUI.AppBarRow(
                    [
                        MaterialAppBarItem.Action("Archive", Icons.Archive, () => { }),
                        MaterialAppBarItem.Action("Delete", Icons.Delete, () => { }),
                        MaterialAppBarItem.Action("Share", Icons.ContentCopy, () => { }),
                        MaterialAppBarItem.Action("Edit", Icons.Edit, () => { }),
                    ]).Width(160).AlignSelf(Align.Start)).Gap(12).AlignItems(Align.Stretch)),
            Example("Large flexible app bar",
                Column(MaterialUI.LargeFlexibleAppBar(Text("Explore"),
                        navigation: MaterialUI.IconButton("Back", Icons.ArrowBack, () => { }),
                        subtitle: Text("Browse your collections"), scrollBehavior: large),
                    large.Bind(ScrollView(Rows("Topic"))).Height(180))
                    .AlignItems(Align.Stretch)),
            Example("Bottom app bar with a FAB",
                MaterialUI.BottomAppBar(
                    MaterialUI.Fab("Create", Icons.Add, () => { }, MaterialFab.ColorPreset.Secondary),
                    MaterialUI.IconButton("Edit", Icons.Edit, () => { }),
                    MaterialUI.IconButton("Archive", Icons.Archive, () => { }),
                    MaterialUI.IconButton("Delete", Icons.Delete, () => { })).Width(360).AlignSelf(Align.Start)),
            Example("Search app bar",
                MaterialUI.SearchAppBar(TextField("").InputPurpose(TextInputPurpose.Search).Role(SemanticRole.SearchInput)
                    .Placeholder("Search messages").AccessibleName("Search messages"))));
    }
}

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

sealed partial class AppBarsPage : Component
{
    [State] private partial int Saves { get; set; }

    protected override Node Build()
    {
        var behavior = new MaterialAppBarScrollBehavior();
        return Sections(
            Example("Small app bar",
                Column(MaterialAppBar.Small(Text("Inbox").TextStyle(MaterialTypography.TitleLarge),
                    actions: MaterialButton.Text("Save", () => Saves++)), Text(() => $"Saved: {Saves}"))),
            Example("Centred small app bar",
                Column(
                    Text("The title is centred in the bar; the navigation icon and the actions flank it, and a wider slot "
                        + "narrows the title instead of moving it.").Wrap(),
                    MaterialAppBar.SmallCentered(Text("Inbox").TextStyle(MaterialTypography.TitleLarge),
                        navigation: MaterialIconButton.Standard("Back", Icons.ArrowBack, () => { }),
                        actions: Row(
                            MaterialIconButton.Standard("More", Icons.MoreVert, () => { }),
                            MaterialIconButton.Standard("Save", Icons.ArrowBack, () => Saves++)).Gap(4)),
                    Text(() => $"Saved: {Saves}")).Gap(12).AlignItems(Align.Stretch)),
            Example("Medium flexible app bar with two title slots",
                Column(MaterialAppBar.MediumFlexibleWithTitles(
                        Text("Library collection").TextStyle(MaterialTypography.HeadlineSmall),
                        Text("Library").TextStyle(MaterialTypography.TitleLarge),
                        navigation: MaterialIconButton.Standard("Back", Icons.ArrowBack, () => { }),
                        actions: MaterialIconButton.Standard("More", Icons.MoreVert, () => { }),
                        subtitle: Text("Scroll the list to collapse the bar."), scrollBehavior: behavior),
                    behavior.Bind(ScrollView(Column(Enumerable.Range(1, 12)
                        .Select(i => Text($"Collection {i}").Padding(16, 8)).ToArray())).Height(140)))
                    .AlignItems(Align.Stretch)),
            Example("Adaptive action row",
                Column(
                    Text("The actions sit in the bar while they fit; the ones that do not are gathered behind the overflow "
                        + "indicator, which offers them in a menu. Give the row less width and it overflows sooner.").Wrap(),
                    MaterialAppBar.Small(Text("Inbox").TextStyle(MaterialTypography.TitleLarge),
                        navigation: MaterialIconButton.Standard("Back", Icons.ArrowBack, () => { }),
                        actions: MaterialAppBarRow.Row(
                        [
                            MaterialAppBarItem.Action("Archive", Icons.Archive, () => { }),
                            MaterialAppBarItem.Action("Delete", Icons.Delete, () => { }),
                            MaterialAppBarItem.Action("Share", Icons.ContentCopy, () => { }),
                            MaterialAppBarItem.Action("Edit", Icons.Edit, () => { }),
                        ])),
                    MaterialAppBarRow.Row(
                    [
                        MaterialAppBarItem.Action("Archive", Icons.Archive, () => { }),
                        MaterialAppBarItem.Action("Delete", Icons.Delete, () => { }),
                        MaterialAppBarItem.Action("Share", Icons.ContentCopy, () => { }),
                        MaterialAppBarItem.Action("Edit", Icons.Edit, () => { }),
                    ]).Width(160).AlignSelf(Align.Start)).Gap(12).AlignItems(Align.Stretch)),
            Example("Large flexible app bar",
                MaterialAppBar.LargeFlexible(Text("Explore").TextStyle(MaterialTypography.HeadlineLarge),
                    subtitle: Text("Browse your collections"))),
            Example("Search app bar",
                MaterialAppBar.Search(TextField("").Placeholder("Search messages").AccessibleName("Search messages"))));
    }
}

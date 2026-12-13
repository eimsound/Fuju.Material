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

/// <summary>The scaffold: an app bar, content, a bottom bar, a floating action button and a snackbar over them.</summary>
sealed partial class ScaffoldPage : Component
{
    [State] private partial bool ShowSnackbar { get; set; }
    [State] private partial int Count { get; set; }

    protected override Node Build()
    {
        var behavior = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
        Node appBar = MaterialUI.MediumFlexibleAppBar(Text("Scaffold"),
            actions: MaterialUI.IconButton("Search", Icons.Search, () => { }), scrollBehavior: behavior);
        Node bottomBar = MaterialUI.NavigationBar(() => 0, _ => { },
            [MaterialNavigationEntry.Destination("Home", Icons.Home),
             MaterialNavigationEntry.Destination("Search", Icons.Search)]);
        Node fab = MaterialUI.Fab("New item", Icons.Add, () => Count++);
        Node body = behavior.Bind(ScrollView(Column(
            [
                Text("Content fills the rows the bars leave. Scrolling collapses the top bar before the content moves, "
                    + "and expands it again once the content is back at its start. The button sits 16 dp from the edge "
                    + "and above the bar; the snackbar is centred above whichever of the two comes last.").Wrap(),
                Text(() => $"Items added: {Count}"),
                .. Enumerable.Range(1, 20).Select(i => (Node)Text($"Row {i}")),
            ]).Gap(12).Padding(16).AlignItems(Align.Start)));

        Node scaffold = MaterialUI.Scaffold(body)
            .WithTopBar(appBar)
            .WithBottomBar(bottomBar)
            .WithFab(fab)
            .WithSnackbar(() => ShowSnackbar ? MaterialUI.Snackbar("Item added", "Undo", () => Count--) : null)
            .TestId("scaffold");

        return Sections(
            Example("Bars, content, FAB and snackbar", Column(
                MaterialUI.FilledTonalButton("Toggle snackbar", () => ShowSnackbar = !ShowSnackbar)
                    .TestId("scaffold-snackbar-toggle"),
                Stack(scaffold).MaxWidth(560).Height(340).TestId("scaffold-frame"))
                .Gap(12).AlignItems(Align.Start)));
    }
}

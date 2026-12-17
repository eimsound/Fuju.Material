using Fuju;
using Fuju.Material;
using Icons = Fuju.MaterialIcons.Outlined;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

sealed partial class AppBarsPage : Component
{
    [State] private partial int Saves { get; set; }
    [State] private partial int Shelf { get; set; }
    [State] private partial int Folder { get; set; }
    [State] private partial string Query { get; set; } = "";
    private static readonly (string Name, string[] Books)[] Shelves =
    [
        ("Fiction", ["Jane Eyre", "Little Women", "Great Expectations", "Emma", "Wuthering Heights", "Middlemarch"]),
        ("Adventure", ["Treasure Island", "The Lost World", "The Jungle Book", "Moby-Dick", "The Call of the Wild"]),
        ("Mystery", ["The Moonstone", "The Hound of the Baskervilles", "The Secret Adversary", "The Woman in White", "The 39 Steps"]),
    ];
    private static readonly string[] Messages = ["Meeting notes", "Design review", "Release schedule", "Monthly report"];

    private static ScrollViewNode MailList(bool archived, params string[] subjects) =>
        ScrollView(Column(subjects.Select(subject => MaterialUI.ListItem(Text(subject),
                leading: Icon(archived ? Icons.Archive : Icons.Mail).Width(24).Height(24)))
            .ToArray()).AlignItems(Align.Stretch));

    private Node Matches(MaterialSearchBarState state)
    {
        Node[] matches = Messages.Where(text => text.Contains(Query, StringComparison.OrdinalIgnoreCase))
            .Select(text => MaterialUI.ListItem(Text(text), leading: Icon(Icons.Mail).Width(24).Height(24),
                onClick: () =>
                {
                    Query = text;
                    state.Collapse();
                })).ToArray();
        return matches.Length == 0 ? Text("No matching messages").Padding(16) : Column(matches).AlignItems(Align.Stretch);
    }

    protected override Node Build()
    {
        var behavior = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
        var standard = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
        var custom = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
        var pinned = MaterialAppBarScrollBehavior.Pinned();
        var inbox = pinned.Bind(MailList(false,
            [.. Messages, "Workshop invitation", "New illustrations", "Team lunch", "Studio visit"])).TestId("mail-inbox");
        var archive = MailList(true, "Spring planning", "Travel receipts", "March newsletter", "Team directory",
            "Project handover", "January minutes", "Year in review").TestId("mail-archive");
        var enterAlways = MaterialAppBarScrollBehavior.EnterAlways();
        var large = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
        var search = MaterialAppBarScrollBehavior.Pinned();
        var state = new MaterialSearchBarState();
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
            Example("Standard medium and large bars",
                Column(
                    MaterialUI.MediumAppBar(() => Text("Reading list"),
                        actions: MaterialUI.IconButton("Save", Icons.Archive, () => Saves++)),
                    MaterialUI.HorizontalDivider(),
                    MaterialUI.LargeAppBar(() => Text("Bookmarks"),
                        navigation: MaterialUI.IconButton("Undo save", Icons.Undo, () => Saves = Math.Max(0, Saves - 1)),
                        actions: MaterialUI.IconButton("Save bookmark", Icons.Bookmark, () => Saves++),
                        scrollBehavior: standard),
                    standard.Bind(ScrollView(Rows("Chapter"))).Height(160).TestId("standard-chapters"),
                    Text(() => $"Saved: {Saves}"))
                    .AlignItems(Align.Stretch),
                "Scroll the chapters to collapse the large bar from 152 to 64 pixels. The medium bar stays at 112."),
            Example("Custom two-row bar",
                Column(
                    MaterialUI.TwoRowsAppBar(Text("Book club"), Text("Library"),
                        navigation: MaterialUI.IconButton("Previous shelf", Icons.ArrowBack, () => Shelf = (Shelf + Shelves.Length - 1) % Shelves.Length),
                        actions: MaterialUI.IconButton("Next shelf", Icons.ArrowForward, () => Shelf = (Shelf + 1) % Shelves.Length),
                        subtitle: Text(() => Shelves[Shelf].Name), compactSubtitle: Text(() => $"{Shelves[Shelf].Books.Length} books"),
                        titleAlignment: Align.Center, collapsedHeight: 72, expandedHeight: 152, scrollBehavior: custom),
                    custom.Bind(ScrollView(Dynamic(() => Column(Shelves[Shelf].Books.Select(book =>
                        MaterialUI.ListItem(Text(book), leading: Icon(Icons.Bookmark).Width(24).Height(24))).ToArray()))))
                        .Height(180).TestId("custom-books"))
                    .AlignItems(Align.Stretch),
                "Use the arrows to change shelves. Scroll the books to collapse the title and see how many are on this shelf."),
            Example("Medium flexible app bar with two title slots",
                Column(MaterialUI.MediumFlexibleAppBarWithTitles(
                        Text("Library collection"),
                        Text("Library"),
                        navigation: MaterialUI.IconButton("Back", Icons.ArrowBack, () => { }),
                        actions: MaterialUI.IconButton("More", Icons.MoreVert, () => { }),
                        subtitle: Text("Scroll the list to collapse the bar."), scrollBehavior: behavior),
                    behavior.Bind(ScrollView(Rows("Collection"))).Height(180))
                    .AlignItems(Align.Stretch)),
            Example("One pinned app bar, two folders",
                Column(
                    MaterialUI.SmallAppBar(Text("Team mail"), scrollBehavior: pinned),
                    MaterialUI.TabRow(() => Folder, index =>
                    {
                        Folder = index;
                        pinned.Bind(index == 0 ? inbox : archive);
                    }, [new("Inbox"), new("Archive")], accessibleName: "Mail folders").TestId("mail-tabs"),
                    Stack(inbox.Visible(() => Folder == 0), archive.Visible(() => Folder == 1))
                        .Height(224).AlignItems(Align.Stretch))
                    .AlignItems(Align.Stretch).Background(MaterialColors.Surface)
                    .CornerRadius(MaterialCorners.Large).Clip().TestId("mail-panel"),
                "Scroll the inbox, switch to Archive, then return. The bar changes colour as you scroll. Each folder keeps its place."),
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
            Example("Pinned search app bar",
                Column(
                    MaterialUI.SearchAppBar(
                        MaterialUI.DockedSearchBarWithGap(
                            new MaterialSearchInput(() => Query, value => Query = value, "Messages", _ => state.Collapse())
                            {
                                Placeholder = static () => "Search messages",
                            },
                            () => Matches(state), state),
                        scrollBehavior: search),
                    search.Bind(ScrollView(Column(Messages.Select(message =>
                        MaterialUI.ListItem(Text(message), leading: Icon(Icons.Mail).Width(24).Height(24),
                            onClick: () => Query = message)).ToArray()).AlignItems(Align.Stretch)))
                        .Height(160)).AlignItems(Align.Stretch),
                "Scroll the messages to change both surface colours. Type to filter the dropdown."));
    }
}

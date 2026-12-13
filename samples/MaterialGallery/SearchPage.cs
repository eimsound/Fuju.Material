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

sealed partial class SearchPage : Component
{
    private static readonly string[] Topics = ["Buttons", "Cards", "Chips", "Progress", "Sliders", "Switches"];
    [State] private partial string Query { get; set; } = "";
    [State] private partial string Selected { get; set; } = "";

    private MaterialFullScreenSearchSession? _fullScreenSession;
    private MaterialFullScreenSearchSession? _containedSession;
    private readonly MaterialSearchBarState _searchState = new();

    /// <summary>
    /// The rows every bar on this page shows, filtered by the query, with a row closing whichever search opened it.
    /// </summary>
    private Node Results(Action? picked = null) => Dynamic(() =>
    {
        string[] matches = Topics.Where(name => name.Contains(Query, StringComparison.OrdinalIgnoreCase)).ToArray();
        // The reference never leaves an empty table: a search with no matches says so.
        if (matches.Length == 0)
        {
            return Text($"No matches for \"{Query}\".").Wrap().Padding(16)
                .Foreground(MaterialColors.OnSurfaceVariant);
        }

        return Column(matches.Select(name => MaterialUI.ListItem(
                Text(name).TextStyle(MaterialTypography.BodyLarge),
                leading: Stack().Width(40).Height(40).CornerRadius(8).Background(MaterialColors.SecondaryContainer),
                supporting: Text("Topic"),
                trailing: Text("Open").TextStyle(MaterialTypography.LabelMedium)
                    .Foreground(MaterialColors.OnSurfaceVariant))
            .Clickable(() =>
            {
                Selected = name;
                picked?.Invoke();
            })).ToArray());
    });

    private static Node Note(string text) => Text(text).Wrap().Foreground(MaterialColors.OnSurfaceVariant);

    // Enter hands the query over and the caller collapses the search, as the reference's samples do in onSearch.
    private Node FullScreenBar()
    {
        MaterialSearchBarMorphNode? bar = null;
        return bar = MaterialUI.SearchBar(() => Query, value => Query = value, "Search",
            value => { Selected = value; bar!.Collapse(); }, () => Results(() => bar!.Collapse()));
    }

    private Node DockedBar()
    {
        MaterialDockedSearchBarNode? bar = null;
        return bar = MaterialUI.DockedSearchBar(() => Query, value => Query = value, "Search",
            value => { Selected = value; bar!.Collapse(); }, () => Results(() => bar!.Collapse()));
    }

    private Node DropdownBar()
    {
        MaterialSearchBarNode? bar = null;
        return bar = MaterialUI.DockedSearchBarWithGap(() => Query, value => Query = value, "Search",
            value => { Selected = value; bar!.Collapse(); }, () => Results(() => bar!.Collapse()));
    }

    private Node AppBar()
    {
        MaterialTopSearchBarNode? bar = null;
        return bar = MaterialUI.TopSearchBar(() => Query, value => Query = value, "Search",
            () => Results(() => bar!.Collapse()),
            navigation: MaterialUI.IconButton("Menu", Icons.Menu, static () => { }),
            actions: Row(
                MaterialUI.IconButton("Voice", Icons.Mic, static () => { }),
                MaterialUI.IconButton("More", Icons.MoreVert, static () => { })).Gap(4));
    }

    protected override Node Build() => Sections(
        Example("SearchBar with a full-screen expansion",
            Column(
                Note("The collapsed bar, 360 dp wide unless it is given a width. Click it, press Down in it or type in it "
                    + "and its surface grows on a spring until it covers the window, squaring off from its 28 dp corner, "
                    + "with a divider under the field and nothing dimmed around it; Escape or Back shrinks it back. "
                    + "Reaching it with Tab does not expand it. It is one field the whole time, so what you type while it "
                    + "expands stays typed."),
                FullScreenBar().AlignSelf(Align.Start),
                Text(() => Selected.Length == 0 ? "Click the bar to search." : $"Selected: {Selected}"))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("SearchBar with a docked expansion",
            Column(
                Note("The bar stays where it is and its surface grows downward over the page, which does not move: field, "
                    + "divider and results in one 28 dp cornered surface, between 240 dp and two thirds of the window "
                    + "tall. A press outside it collapses it. Down moves from the field into the results and Up comes back."),
                DockedBar().AlignSelf(Align.Start),
                Text(() => Selected.Length == 0 ? "Type to filter topics." : $"Selected: {Selected}"))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("SearchBar with a dropdown",
            Column(
                Note("The bar keeps its own surface and a separate dropdown opens 2 dp under it, cornered 12 dp, over a "
                    + "scrim; the two together never take more than half the window. A click on the scrim collapses it."),
                DropdownBar().Width(320).AlignSelf(Align.Start),
                Text(() => Selected.Length == 0 ? "Type to filter topics." : $"Selected: {Selected}"))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("App bar with search",
            Column(
                Note("A search bar in an app bar row, with the bar's own navigation and actions beside it. It expands as "
                    + "the first bar does: its surface grows from where it stands in the row until it covers the window."),
                AppBar().AlignSelf(Align.Stretch),
                Text(() => Selected.Length == 0 ? "Type to filter topics." : $"Selected: {Selected}"))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("The expansion's state",
            Column(
                Note("A bar's expansion belongs to its caller: Expand, Collapse and Toggle animate it, and SnapTo puts it "
                    + "at a fraction and leaves it there, as the reference's snapTo does. Past 2% it counts as expanded "
                    + "and its surface is on screen."),
                Row(
                    MaterialUI.FilledTonalButton("Expand", () => _searchState.Expand()).TestId("search-expand"),
                    MaterialUI.OutlinedButton("Collapse", () => _searchState.Collapse()).TestId("search-collapse"),
                    MaterialUI.TextButton("Toggle", () => _searchState.Toggle()).TestId("search-toggle"),
                    MaterialUI.TextButton("Half way", () => _searchState.SnapTo(0.5f)).TestId("search-half"))
                    .Gap(8),
                MaterialUI.DockedSearchBar(() => Query, value => Query = value, "Search", value => Selected = value,
                        () => Results(), _searchState)
                    .Width(420).AlignSelf(Align.Start),
                Text(() => $"{_searchState.CurrentValue}, {_searchState.Progress:P0}"
                    + (_searchState.IsAnimating ? ", moving" : "")))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("Contained full-screen search, shown on its own",
            Column(
                Note("The contained full-screen surface, shown without a bar in the page (the package's own addition: the "
                    + "reference always grows it from a bar). A lower surface fades in over the whole window, and the field "
                    + "keeps its own rounded container, 8 dp in from the sides, with no divider under it."),
                MaterialUI.OutlinedButton("Open contained search", () =>
                {
                    if (_containedSession is { IsOpen: true })
                        return;
                    _containedSession = MaterialUI.FullScreenSearch(WindowHost.Current!, () => Query, value => Query = value,
                        () => Results(() => _containedSession?.Close()),
                        MaterialFullScreenSearch.Expansion.Contained);
                }).TestId("open-contained-search")).Gap(12).AlignItems(Align.Start)),

        Example("Full-screen search, shown on its own",
            Column(
                Note("The full-screen surface without a bar in the page: it grows down from the top of the window, and "
                    + "Escape, Back or a result shrinks it away again."),
                MaterialUI.FilledButton("Open full-screen search", () =>
                {
                    if (_fullScreenSession is { IsOpen: true })
                        return;
                    _fullScreenSession = MaterialUI.FullScreenSearch(WindowHost.Current!, () => Query, value => Query = value,
                        () => Results(() => _fullScreenSession?.Close()));
                }).TestId("open-full-search")).Gap(12).AlignItems(Align.Start)));
}

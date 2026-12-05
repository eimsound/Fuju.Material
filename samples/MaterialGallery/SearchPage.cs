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

        return Column(matches.Select(name => MaterialListItem.Create(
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

    protected override Node Build() => Sections(
        Example("SearchBar",
            Column(
                Note("The bar in the page: click it and the field itself grows into a search view that fills the window, "
                    + "squaring off from its 28 dp corner, and shrinks back into the page when you press Escape or Back. It "
                    + "is one field the whole time, so what you type while it opens stays typed. Open, it is laid out as the "
                    + "full-screen search is — Back in a 48 dp slot, the field 16 dp in — because it is the same search view; "
                    + "what differs is that this one lives in the page and grows out of its own field."),
                MaterialSearchBar.SearchBar(() => Query, value => Query = value, "Search", value => Selected = value,
                        () => Results())
                    .Width(320).AlignSelf(Align.Start),
                Text(() => Selected.Length == 0 ? "Click the field to search." : $"Selected: {Selected}"))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("DockedSearchBar",
            Column(
                Note("The bar that stays put: field, divider and a bounded table inside one container. The table runs from "
                    + "240 dp to two thirds of the window, and the bar from 360 to 720 dp wide."),
                MaterialSearchBar.DockedSearchBar(() => Query, value => Query = value, "Search", value => Selected = value,
                        () => Results())
                    .AlignSelf(Align.Start),
                Text(() => Selected.Length == 0 ? "Type to filter topics." : $"Selected: {Selected}"))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("DockedSearchBarWithGap",
            Column(
                Note("The field with its own surface and a separate table hanging 2 dp below it, cornered 12 dp rather than "
                    + "28, and never taller than half the window."),
                MaterialSearchBar.DockedSearchBarWithGap(() => Query, value => Query = value, "Search",
                        value => Selected = value, () => Results())
                    .Width(320).AlignSelf(Align.Start),
                Text(() => Selected.Length == 0 ? "Type to filter topics." : $"Selected: {Selected}"))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("TopSearchBar",
            Column(
                Note("A search field in an app bar row, with the bar's own navigation and actions beside it. It is a bar rather "
                    + "than a dropdown: pressing the field opens the search view over the window."),
                MaterialSearchBar.TopSearchBar(() => Query, value => Query = value, "Search",
                    () => Results(),
                    navigation: MaterialIconButton.Standard("Back", Icons.ArrowBack, static () => { }),
                    actions: Row(
                        MaterialIconButton.Standard("Voice", Icons.Mic, static () => { }),
                        MaterialIconButton.Standard("More", Icons.MoreVert, static () => { })).Gap(4))
                    .AlignSelf(Align.Stretch),
                Text(() => Selected.Length == 0 ? "Type to filter topics." : $"Selected: {Selected}"))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("Expansion as a fraction",
            Column(
                Note("A bar's expansion belongs to its caller: Expand, Collapse and Toggle move it, and SnapTo takes a "
                    + "fraction — a bar rests on whichever value the fraction is nearest, as the reference's does."),
                Row(
                    MaterialButton.FilledTonal("Expand", () => _searchState.Expand()).TestId("search-expand"),
                    MaterialButton.Outlined("Collapse", () => _searchState.Collapse()).TestId("search-collapse"),
                    MaterialButton.Text("Toggle", () => _searchState.Toggle()).TestId("search-toggle"),
                    MaterialButton.Text("Half way", () => _searchState.SnapTo(0.5f)).TestId("search-half"))
                    .Gap(8),
                MaterialSearchBar.DockedSearchBar(() => Query, value => Query = value, "Search", value => Selected = value,
                        () => Results(), _searchState)
                    .Width(420).AlignSelf(Align.Start),
                Text(() => $"{_searchState.CurrentValue}{(_searchState.IsAnimating ? ", moving" : "")}"))
                .Gap(12).AlignItems(Align.Stretch)),

        Example("Contained search",
            Column(
                Note("The same search view, opened as an overlay rather than grown from a field: it keeps the window's margins, "
                    + "sits in a rounded container over the dimmed page, and closes back to where you were."),
                MaterialButton.Outlined("Open contained search", () =>
                {
                    if (_containedSession is { IsOpen: true })
                        return;
                    _containedSession = MaterialFullScreenSearch.Show(WindowHost.Current!, () => Query, value => Query = value,
                        () => Results(() => _containedSession?.Close()),
                        MaterialFullScreenSearch.Expansion.Contained);
                }).TestId("open-contained-search")).Gap(12).AlignItems(Align.Start)),

        Example("Full-screen search",
            Column(
                Note("The same overlay with no margins at all, covering the window until Escape or a result closes it. Nothing "
                    + "grows here: it appears, and it goes away."),
                MaterialButton.Filled("Open full-screen search", () =>
                {
                    if (_fullScreenSession is { IsOpen: true })
                        return;
                    _fullScreenSession = MaterialFullScreenSearch.Show(WindowHost.Current!, () => Query, value => Query = value,
                        () => Results(() => _fullScreenSession?.Close()));
                }).TestId("open-full-search")).Gap(12).AlignItems(Align.Start)));
}

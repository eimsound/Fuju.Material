using Fuju;
using Fuju.Material;
using Icons = Fuju.MaterialIcons.Outlined;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

sealed partial class SearchPage : Component
{
    [State] private partial string Query { get; set; } = "";
    [State] private partial bool SelectionOnly { get; set; }
    [State] private partial string Choice { get; set; } = "";

    private readonly MaterialSearchBarState _contained = new();
    private readonly MaterialSearchBarState _full = new();
    private readonly MaterialSearchBarState _docked = new();
    private readonly MaterialSearchBarState _dropdown = new();
    private readonly MaterialSearchBarState _top = new();
    private readonly MaterialSearchBarState _searchState = new();
    private MaterialFullScreenSearchSession? _session;
    private Action<string>? _open;

    private Node Results(Action close, bool selectionOnly = false)
    {
        string term = Query.Trim();
        Node[] rows = Gallery.ComponentPages
            .Where(page => (!selectionOnly || page.Group == "Selection") && page.Matches(term))
            .Select(page => MaterialUI.ListItem(Text(page.Title),
                leading: Icon(page.Icon()).Width(24).Height(24), supporting: Text(page.Group),
                trailing: Icon(Icons.ArrowForward).Width(20).Height(20),
                onClick: () =>
                {
                    Choice = page.Title;
                    close();
                    _open?.Invoke(page.Id);
                }).AccessibleName(page.Title))
            .ToArray();
        return rows.Length == 0
            ? Text($"No components match “{term}”.").Wrap().Padding(16).Foreground(MaterialColors.OnSurfaceVariant)
            : Column(rows).AlignItems(Align.Stretch);
    }

    private void Submit(string text, Action close)
    {
        Choice = text.Trim();
        close();
    }

    private Node Selection() => Text(() => Choice.Length == 0 ? "Choose a result or press Enter." : $"Submitted “{Choice}”")
        .Wrap().TextStyle(MaterialTypography.BodyMedium).Color(MaterialColors.OnSurfaceVariant);

    private void ShowSearch(MaterialFullScreenSearch.Expansion expansion)
    {
        if (_session is { IsOpen: true })
            return;
        _session?.Dispose();
        _session = MaterialUI.FullScreenSearch(WindowHost.Current!,
            new MaterialSearchInput(() => Query, value => Query = value, "Components",
                text => Submit(text, () => _session?.Close())) { Placeholder = static () => "Search components" },
            () => Results(() => _session?.Dispose()), expansion);
    }

    protected override Node Build()
    {
        _open = Gallery.OpenPage.Get();
        var behavior = MaterialAppBarScrollBehavior.EnterAlways();
        return Sections(
            Example("Contained search with a filter",
                Column(
                    MaterialUI.SearchBar(
                        new MaterialSearchInput(() => Query, value => Query = value, "Find a component",
                            text => Submit(text, _contained.Collapse))
                        {
                            Placeholder = () => SelectionOnly ? "Search selection controls" : "Search components",
                            TrailingIcon = MaterialUI.ToggleIconButton("Selection controls only", Icons.FilterList,
                                () => SelectionOnly, value => SelectionOnly = value).ToolTip("Selection controls only"),
                        },
                        () => Results(_contained.Collapse, SelectionOnly), _contained,
                        MaterialFullScreenSearch.Expansion.Contained)
                        .AlignSelf(Align.Start).TestId("search-contained"),
                    Selection()).Gap(12),
                "Use the filter to limit matches to selection controls. The field keeps its shape as the window fills."),

            Example("Full-screen search",
                Column(
                    MaterialUI.SearchBar(() => Query, value => Query = value, "Components",
                        text => Submit(text, _full.Collapse), () => Results(_full.Collapse), _full)
                        .AlignSelf(Align.Start),
                    Selection()).Gap(12),
                "Tab to the field and start typing. Down moves into the results. Escape returns to the field."),

            Example("Docked search",
                Column(
                    MaterialUI.DockedSearchBar(() => Query, value => Query = value, "Component titles",
                        text => Submit(text, _docked.Collapse), () => Results(_docked.Collapse), _docked)
                        .AlignSelf(Align.Start),
                    Selection()).Gap(12),
                "Open a component page from the list. Use the gallery’s Back button to return."),

            Example("Separate dropdown",
                Column(
                    MaterialUI.DockedSearchBarWithGap(
                        new MaterialSearchInput(() => Query, value => Query = value, "Search the catalog",
                            text => Submit(text, _dropdown.Collapse))
                        {
                            Prefix = Text("In gallery"),
                            Placeholder = static () => "Component name",
                        },
                        () => Results(_dropdown.Collapse), _dropdown).AlignSelf(Align.Start),
                    Selection()).Gap(12),
                "Only the query is editable. Click outside the dropdown to dismiss it."),

            Example("Search in a scrolling app bar",
                Column(
                    MaterialUI.TopSearchBar(
                        new MaterialSearchInput(() => Query, value => Query = value, "Search topics",
                            text => Submit(text, _top.Collapse)) { Placeholder = static () => "Search topics" },
                        () => Results(_top.Collapse),
                        actions: MaterialUI.IconButton("Clear search", Icons.Close, () => Query = ""),
                        state: _top, scrollBehavior: behavior,
                        expansion: MaterialFullScreenSearch.Expansion.Contained),
                    behavior.Bind(ScrollView(Column(Gallery.ComponentPages.Select(page =>
                        MaterialUI.ListItem(Text(page.Title), leading: Icon(page.Icon()).Width(24).Height(24),
                            supporting: Text(page.Group), onClick: () => _open?.Invoke(page.Id))).ToArray())
                        .AlignItems(Align.Stretch))).Grow(),
                    Selection().Padding(12)).AlignItems(Align.Stretch).Height(284).Clip(),
                "Scroll down to hide the bar. Scroll back a little to see the field over scrolled content."),

            Example("Drive the expansion",
                Column(
                    Wrap(
                        MaterialUI.FilledTonalButton("Expand", _searchState.Expand).TestId("search-expand"),
                        MaterialUI.OutlinedButton("Collapse", _searchState.Collapse).TestId("search-collapse"),
                        MaterialUI.TextButton("Toggle", _searchState.Toggle).TestId("search-toggle"),
                        MaterialUI.TextButton("Half way", () => _searchState.SnapTo(0.5f)).TestId("search-half"))
                        .Gap(8),
                    MaterialUI.DockedSearchBar(() => Query, value => Query = value, "Search by state",
                        text => Submit(text, _searchState.Collapse), () => Results(_searchState.Collapse), _searchState)
                        .Width(420).AlignSelf(Align.Start),
                    Text(() => $"{_searchState.CurrentValue}, {_searchState.Progress:P0}"
                        + (_searchState.IsAnimating ? ", moving" : "")))
                    .Gap(12).AlignItems(Align.Stretch),
                "Snap to a fraction of the full height or animate to either end."),

            Example("Open search from a button",
                Wrap(
                    MaterialUI.OutlinedButton("Contained", () => ShowSearch(MaterialFullScreenSearch.Expansion.Contained))
                        .TestId("open-contained-search"),
                    MaterialUI.FilledButton("Full screen", () => ShowSearch(MaterialFullScreenSearch.Expansion.FullScreen))
                        .TestId("open-full-search")).Gap(12),
                "Escape returns focus to the button that opened the search."));
    }

    protected override void OnUnmount()
    {
        _session?.Dispose();
        _session = null;
        base.OnUnmount();
    }
}

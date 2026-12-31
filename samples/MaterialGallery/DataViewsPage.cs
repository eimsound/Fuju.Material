using Fuju;
using Fuju.Material;
using Icons = Fuju.MaterialIcons.Outlined;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

/// <summary>The core's lists, tables, trees and grids, and its selection indicator, as <see cref="MaterialDesign"/> draws them.</summary>
sealed partial class DataViewsPage : Component
{
    private sealed record Track(int Id, string Title, string Artist, string Album, int Seconds);

    private sealed record Folder(string Path, params Folder[] Children)
    {
        public string Name => Path[(Path.LastIndexOf('/') + 1)..];
    }

    private static readonly string[] s_artists = ["Ada", "Grace", "Edsger", "Barbara"];

    private static readonly Track[] s_tracks = [.. Enumerable.Range(1, 400).Select(static i =>
        new Track(i, $"Track {i}", s_artists[i % s_artists.Length], $"Album {1 + (i / 12)}", 120 + (i * 37 % 200)))];

    private static readonly Folder[] s_folders =
    [
        new("Documents", new Folder("Documents/Reports", new Folder("Documents/Reports/Spring"), new Folder("Documents/Reports/Autumn")),
            new Folder("Documents/Letters")),
        new("Pictures", new Folder("Pictures/Holidays"), new Folder("Pictures/Family")),
        new("Downloads"),
    ];

    private readonly StateList<string> _mail = new(["Inbox", "Starred", "Snoozed", "Sent", "Drafts", "Spam", "Archive"]);

    [State] private partial IReadOnlySet<string> Mail { get; set; } = new HashSet<string> { "Starred" };
    [State] private partial IReadOnlySet<string> Open { get; set; } = new HashSet<string> { "Documents" };
    [State] private partial int Section { get; set; }

    protected override Node Build() => Sections(
        Example("List view", () =>
            ListView(() => _mail, static m => m, static m => Text(m))
                .ItemHeight(MaterialListTokens.OneLineHeight)
                .Selects(SelectionMode.Toggle, () => Mail, value => Mail = value)
                .OnReorder(e =>
                {
                    _mail.RemoveAt(e.SourceIndex);
                    _mail.Insert(e.TargetIndex, e.Item);
                })
                .Height(6 * MaterialListTokens.OneLineHeight).TestId("list-view"),
            "Rows take a list item's state layers, shapes and selected container. Drag one to move it, or press Alt+Shift with an arrow key."),
        Example("Tree view", () =>
            TreeView(() => s_folders, static f => f.Path, static f => f.Children, static f => Text(f.Name))
                .Expanded(f => Open.Contains(f.Path), (f, open) =>
                    Open = open ? new HashSet<string>(Open) { f.Path } : new HashSet<string>(Open.Where(p => p != f.Path)))
                .Selects(SelectionMode.Single)
                .ItemHeight(48)
                .Height(6 * 48).TestId("tree-view"),
            "A level is indented under the one above; the arrows and the chevrons open and close it."),
        Example("Table", () =>
            TableView(() => s_tracks, static t => t.Id,
                    TableViewColumn("Title", (Track t) => Text(t.Title), Star).SortBy(static t => t.Id),
                    TableViewColumn("Artist", (Track t) => Text(t.Artist), 140).SortBy(static t => t.Artist),
                    TableViewColumn("Album", (Track t) => Text(t.Album), 140),
                    TableViewColumn("Length", (Track t) => Text($"{t.Seconds / 60}:{t.Seconds % 60:00}"), 90)
                        .SortBy(static t => t.Seconds).AlignCells(Align.End))
                .SortRows()
                .RowHeight(48)
                .GridLines(TableViewGridLines.Horizontal)
                .Selects(SelectionMode.Multiple)
                .Height(340).TestId("table-view"),
            "Sort by a header, and select rows with a click, Shift or Control."),
        Example("Grid view", () =>
            GridView(() => s_tracks, static t => t.Id, static t => Column(
                        Icon(Icons.Image).Width(32).Height(32),
                        Text(t.Title).TextStyle(MaterialTypography.TitleSmall))
                    .Gap(8).AlignItems(Align.Center).Justify(Justify.Center))
                .ItemSize(144, 112)
                .Selects(SelectionMode.Multiple)
                .Height(360).TestId("grid-view"),
            "Tiles have a card's corners, and a check on each selected one."),
        Example("Selection indicator", () =>
            SelectionIndicator(
                Row([.. s_artists.Select((name, i) =>
                    Text(name).TextStyle(MaterialTypography.TitleSmall)
                        .Color(() => Section == i ? MaterialColors.Primary : MaterialColors.OnSurfaceVariant)
                        .Padding(16, 14).Selectable(() => Section == i, () => Section = i))]),
                Orientation.Horizontal).TestId("selection-indicator"),
            "A bar that slides to the selected item of any content."));
}

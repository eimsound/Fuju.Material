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

sealed class CarouselPage : Component
{
    private readonly MaterialCarouselState _album = new();

    protected override Node Build()
    {
        Node Card(string prefix, int index, int count, float width, bool sized = true)
        {
            Node card = MaterialUI.FilledCard(Column(Text($"{prefix} {index}").TextStyle(MaterialTypography.TitleMedium).MaxLines(1),
                Text(new[] { "Amber · warm light", "Cobalt · deep blue", "Coral · vivid color", "Emerald · green", "Indigo · dusk", "Lilac · soft violet" }[(index - 1) % 6]).MaxLines(1),
                Text($"Distinct item {index} of {count}").MaxLines(1)).Gap(8).Padding(16)).MinHeight(160);
            return sized ? card.Width(width) : card;
        }
        // Ours: the mask shrinks around the tile's centre. Keep its number there and let
        // the shape run past the mask, so the smallest cards still show a complete label.
        MaterialPolygon[] shapes = [MaterialShapes.Sunny, MaterialShapes.Clover4Leaf, MaterialShapes.Cookie7Sided,
            MaterialShapes.PuffyDiamond, MaterialShapes.Flower, MaterialShapes.SoftBurst, MaterialShapes.Gem, MaterialShapes.Bun];
        Node[] Tiles(string prefix, int count) => Enumerable.Range(1, count).Select(i => Tile(prefix, i, count)).ToArray();
        Node Tile(string prefix, int i, int count)
        {
            var (background, fill, ink) = (i % 3) switch
            {
                1 => (MaterialColors.PrimaryContainer, MaterialColors.Primary, MaterialColors.OnPrimary),
                2 => (MaterialColors.TertiaryContainer, MaterialColors.Tertiary, MaterialColors.OnTertiary),
                _ => (MaterialColors.SecondaryContainer, MaterialColors.Secondary, MaterialColors.OnSecondary),
            };
            return Stack(
                MaterialUI.Surface(Stack()).Width(118).Height(118).Fill(fill).Shape(shapes[(i - 1) % shapes.Length]),
                Text(i.ToString(CultureInfo.InvariantCulture)).TextStyle(MaterialTypography.HeadlineLarge)
                    .Color(ink).AccessibleName($"{prefix} {i} of {count}"))
                .AlignItems(Align.Center).Height(200).Background(background);
        }
        Node[] Cards(string prefix, int count, float width) =>
            Enumerable.Range(1, count).Select(i => Card(prefix, i, count, width)).ToArray();
        return Column(
            Example("Equal-width list", Column(
                Text("Not one of the reference's carousels: equal-width cards that settle on a card. Use the horizontal scroll area or arrow keys to reach the last card; the next card peeks into view when space allows.").Wrap(),
                MaterialUI.HorizontalCarousel(Cards("Collection", 6, 210), 210, "Gallery cards", 12).TestId("gallery-carousel")).Gap(12)),
            Example("Multi-browse", Column(
                Text("Drag a card and hold it in place. Release slowly to snap to the nearest card, or flick to advance one card.").Wrap(),
                MaterialUI.MultiBrowseCarousel(Tiles("Browse", 8), 186, "Browse cards", itemSpacing: 8,
                        itemCornerRadius: 28)
                    .TestId("gallery-carousel-browse")).Gap(12)),
            Example("Multi-browse with content padding and a free fling", Column(
                Text("Flick to move through several cards. The row has 16 dp of padding at both ends.").Wrap(),
                MaterialUI.MultiBrowseCarousel(Tiles("Padded", 8), 150, "Padded cards", itemSpacing: 8,
                        contentPadding: new Insets(16, 0), itemCornerRadius: 28,
                        fling: MaterialCarouselFling.MultiBrowse)
                    .TestId("gallery-carousel-padded")).Gap(12)),
            Example("Centered hero", Column(
                Text("One large item with a small item on each side. The first and the last items rest against the edges.").Wrap(),
                MaterialUI.HeroCarousel(Tiles("Hero", 5), accessibleName: "Hero cards", itemSpacing: 8,
                        itemCornerRadius: 28)
                    .TestId("gallery-carousel-hero")).Gap(12)),
            Example("A long gallery built by index", Column(
                Text("Three hundred items, of which only those in view are built. The state reports the current item and moves the carousel to another.").Wrap(),
                Row(
                    MaterialUI.TextButton("First", () => _album.ScrollToItem(0)).TestId("gallery-carousel-first"),
                    MaterialUI.TextButton("Ten on", () => _ = _album.AnimateScrollToItem(_album.CurrentItem + 10))
                        .TestId("gallery-carousel-ten"),
                    MaterialUI.TextButton("Last", () => _ = _album.AnimateScrollToItem(299)).TestId("gallery-carousel-last"),
                    Text(() => $"Item {_album.CurrentItem + 1} of {_album.ItemCount}").TestId("gallery-carousel-current"))
                    .Gap(8).AlignItems(Align.Center),
                MaterialUI.MultiBrowseCarousel(() => 300, i => Tile("Album", i + 1, 300), 186, "Album",
                        itemSpacing: 8, itemCornerRadius: 28, state: _album)
                    .TestId("gallery-carousel-album")).Gap(12)),
            Example("Uncontained", Column(
                Text("Whole items of one width, then one that is cut off; it scrolls freely and masks the items at the edges.").Wrap(),
                MaterialUI.UncontainedCarousel(Tiles("Free", 8), 180, "Free cards", itemSpacing: 8,
                        itemCornerRadius: 28)
                    .TestId("gallery-carousel-uncontained")).Gap(12)),
            Example("Narrow viewport", MaterialUI.HorizontalCarousel(Cards("Narrow", 4, 190), 190, "Narrow cards").Width(336).MinHeight(190)),
            Example("Mixed-aspect uncontained", Column(
                Text("Not one of the reference's carousels: a list whose items keep their own widths and take the reference's parallax scroll effect at the edges.").Wrap(),
                MaterialUI.UncontainedCarousel(
                    new[]
                    {
                        Card("Wide", 1, 4, 260), Card("Portrait", 2, 4, 110),
                        Card("Banner", 3, 4, 300), Card("Square", 4, 4, 150)
                    },
                    new[] { 260f, 110f, 300f, 150f }, "Mixed cards", 8).TestId("gallery-carousel-mixed")).Gap(12)),
            Example("Full-screen", Column(
                Text("Not one of the reference's carousels: edge-to-edge items that settle one at a time, with the guidelines' 16 dp gap.").Wrap(),
                MaterialUI.FullScreenCarousel(Enumerable.Range(1, 4)
                    .Select(i => Card("Full", i, 4, 0, sized: false)).ToArray(),
                    "Full cards", 16).TestId("gallery-carousel-full")).Gap(12)))
            .Gap(16);
    }
}

sealed partial class BottomSheetPage : Component
{
    [State] private partial string Result { get; set; } = "No sheet action yet.";
    [State] private partial bool StandardOpen { get; set; } = true;
    [State] private partial bool ConfiguredOpen { get; set; } = true;
    private readonly MaterialBottomSheetState _stopState = new(skipHiddenState: false);
    private readonly MaterialBottomSheetState _library = new();
    private readonly MaterialSnackbarHost _messages = new();
    [State] private partial string ReadNext { get; set; } = "The salt road";

    private Node Story(string title, string details, string id) =>
        MaterialUI.ListItem(Text(title), supporting: Text(details),
            leading: Icon(Icons.Description).Width(24).Height(24),
            trailing: MaterialUI.IconButton($"Read {title} next", Icons.Add, () =>
            {
                string previous = ReadNext;
                ReadNext = title;
                _messages.Dismiss();
                _ = _messages.Show("Queue updated", "Undo", () => ReadNext = previous, withDismissAction: true);
            }).TestId(id));

    [State] private partial string ConfiguredResult { get; set; } = "Nothing configured yet.";
    private MaterialSheetSession? _session;
    protected override Node Build() => Sections(
        Example("Standard bottom sheet", Column(
            Wrap(
                MaterialUI.OutlinedButton("Toggle standard sheet", () => StandardOpen = !StandardOpen).TestId("toggle-standard-sheet"),
                MaterialUI.TextButton("Peek", () => _stopState.PartialExpand()).TestId("sheet-value-peek"),
                MaterialUI.TextButton("Expanded", () => _stopState.Expand()).TestId("sheet-value-expanded"),
                MaterialUI.TextButton("Hide", () => _stopState.Hide()).TestId("sheet-value-hidden")).Gap(8, 8),
            Text("Drag the sheet between its peek height and its content's height: released, it settles on the nearer anchor once it has moved 56 dp. A click, Space or Enter on the handle steps to the next anchor. This one was given a hidden value, so the handle of the open sheet hides it; a standard sheet has none by default.").Wrap(),
            Dynamic(() =>
            {
                Node main = Column(Text("Primary content stays available above a standard bottom sheet.").Wrap(),
                    Text(() => Result).Wrap().TestId("standard-sheet-result")).Gap(8).Padding(16);
                if (!StandardOpen) return main;
                Node sheet = Column(Text("Standard sheet").TextStyle(MaterialTypography.TitleMedium),
                    Text("Secondary content that coexists with the page.").Wrap()).Gap(8).Padding(16);
                // The sheet's anchors are measured against the height it is given: without one it sits open under the page.
                Node content = Column(sheet,
                    MaterialUI.TextButton("Close standard sheet",
                        () => { StandardOpen = false; Result = "Standard sheet closed."; }).TestId("standard-sheet-close"))
                    .Gap(8).Padding(new Insets(16, 0, 16, 16));
                return MaterialUI.BottomSheet(main, content, _stopState).Height(360);
            })).Gap(12)),
        Example("Reading queue", MaterialUI.BottomSheetScaffold(
            padding => ScrollView(Column(
                Story("Trees in winter", "Nature · 6 min", "queue-trees"),
                Story("The night train", "Travel · 8 min", "queue-train"),
                Story("A warmer light", "Design · 4 min", "queue-light"),
                Story("The salt road", "History · 9 min", "queue-road"))
                .Padding(padding)),
            Column(
                Text("Up next").TextStyle(MaterialTypography.TitleMedium),
                Text(() => ReadNext).TextStyle(MaterialTypography.HeadlineSmall).Wrap().TestId("queue-title"),
                MaterialUI.TextButton("Close queue", _library.PartialExpand, Icons.ExpandMore))
                .Gap(12).AlignItems(Align.Start).Padding(new Insets(24, 0, 24, 80)),
            _library,
            topBar: MaterialUI.SmallAppBar(Text("Reading list"),
                actions: MaterialUI.IconButton("Open queue", Icons.Bookmark, _library.Expand).TestId("open-queue")),
            snackbarHost: _messages, metrics: new MaterialSheetMetrics(88))
            .Height(480).TestId("reading-scaffold"),
            "Choose a story with +, then open the queue. Watch where Undo moves.", edgeToEdge: true),
        Example("Modal bottom sheet", Column(
        MaterialUI.FilledButton("Open bottom sheet", () =>
        {
            Node content = Column(Enumerable.Range(1, 24).Select(i =>
                Text($"Scrollable result {i} with details for the selected item.").Wrap().Padding(12)).ToArray()).Gap(4);
            _session = MaterialUI.ModalBottomSheet(WindowHost.Current!, content, "Example bottom sheet", () => Result = "Bottom sheet dismissed.");
            Result = "Bottom sheet opened.";
        }).TestId("open-bottom-sheet"),
        Text("Swipe up to open the sheet and keep going to scroll its contents. Pull down past the first row to move the sheet back. A quick flick can move it one stop. Escape steps back and the scrim closes it.").Wrap(),
        MaterialUI.OutlinedButton("Open without the half stop", () =>
        {
            Node content = Column(Enumerable.Range(1, 24).Select(i =>
                Text($"Scrollable result {i} with details for the selected item.").Wrap().Padding(12)).ToArray()).Gap(4);
            _session = MaterialUI.ModalBottomSheet(WindowHost.Current!, content, "Fully open bottom sheet",
                () => Result = "Bottom sheet dismissed.", skipPartiallyExpanded: true);
            Result = "Bottom sheet opened fully.";
        }).TestId("open-full-bottom-sheet"),
        Text(() => Result).Wrap().TestId("bottom-sheet-result")).Gap(12)),
        Example("Sheet drawn as a shape", Column(
            Text("A sheet takes a polygon from the shape family instead of its rounded edge; nothing is drawn outside the "
                + "outline, so its content stays in the sheet's padding.").Wrap()
                .Foreground(MaterialColors.OnSurfaceVariant),
            MaterialUI.FilledButton("Open shaped sheet", () =>
            {
                MaterialUI.ModalBottomSheet(WindowHost.Current!, Column(
                        Text("Shaped sheet").TextStyle(MaterialTypography.TitleMedium),
                        Text("A soft boom for a sheet.")).Gap(8).Padding(24),
                    "Shaped sheet", shape: MaterialShapes.SoftBoom);
            }).TestId("open-shaped-sheet")).Gap(12)),
        Example("Taller peek", Column(
            Text("A standard sheet's peek height is a MaterialSheetMetrics: this one leaves 120 dp showing.").Wrap(),
            MaterialUI.OutlinedButton("Toggle configured sheet", () => ConfiguredOpen = !ConfiguredOpen).TestId("toggle-configured-sheet"),
            Dynamic(() =>
            {
                Node main = Column(Text("The page keeps its own space above the sheet.").Wrap(),
                    Text(() => ConfiguredResult).Wrap().TestId("configured-sheet-result")).Gap(8).Padding(16);
                if (!ConfiguredOpen) return main;
                Node body = Column(Text("Configured sheet").TextStyle(MaterialTypography.TitleMedium),
                    Text("Peek 120 dp; expanded, it is as tall as this content.").Wrap(),
                    Text("More of the sheet, below the fold of its peek height.").Wrap()).Gap(8).Padding(16);
                var metrics = new MaterialSheetMetrics(peekHeight: 120);
                Node content = Column(body,
                    MaterialUI.TextButton("Close configured sheet",
                        () => { ConfiguredOpen = false; ConfiguredResult = "Configured sheet closed."; }).TestId("configured-sheet-close"))
                    .Gap(8).Padding(new Insets(16, 0, 16, 16));
                return MaterialUI.BottomSheet(main, content, metrics: metrics).Height(360);
            })).Gap(12)));
}

sealed partial class SideSheetsPage : Component
{
    [State] private partial bool StandardOpen { get; set; } = true;
    [State] private partial bool RightToLeftOpen { get; set; } = false;
    [State] private partial string Result { get; set; } = "Nothing has happened yet.";
    private MaterialSheetSession? _modal;

    protected override Node Build() => Column(
        Example("Standard side sheet", Column(
            Wrap(
                MaterialUI.OutlinedButton("Toggle standard sheet", () => StandardOpen = !StandardOpen).TestId("toggle-standard-sheet"),
                MaterialUI.TextButton("Reset", () => Result = "Nothing has happened yet.").TestId("reset-side-result")).Gap(8),
            Text("A standard side sheet sits beside the page and takes at most half the window, up to 400 dp. It has no scrim, no drag handle and no close button of its own: the page keeps working, so the sheet's own actions close it.").Wrap(),
            Dynamic(() =>
            {
                Node page1 = Column(
                    Text("Primary content stays usable while the sheet is open.").Wrap(),
                    MaterialUI.FilledTonalButton("Update the page", () => Result = "The page was updated with the sheet open.").TestId("update-side-page"),
                    Text(() => Result).Wrap().TestId("side-sheet-result")).Gap(12).Padding(16);
                if (!StandardOpen) return page1;
                Node panel = Column(
                    Text("Filters").TextStyle(MaterialTypography.TitleMedium),
                    Text("The sheet's edge that faces the page is rounded; the edge on the window is square.").Wrap(),
                    Wrap(
                        MaterialUI.TextButton("Clear", () => Result = "Filters cleared.").TestId("side-clear"),
                        MaterialUI.FilledButton("Apply", () => { StandardOpen = false; Result = "Filters applied."; }).TestId("side-apply")).Gap(8))
                    .Gap(12).Padding(16);
                return MaterialUI.SideSheet(page1, panel).Height(320);
            }))),
        Example("Right-to-left", Column(
            Text("The same sheet on the other side of the page: a region set to right-to-left mirrors the panel, its rounded edge and the order of its actions.").Wrap(),
            MaterialUI.OutlinedButton("Toggle right-to-left sheet", () => RightToLeftOpen = !RightToLeftOpen).TestId("toggle-rtl-sheet"),
            Dynamic(() =>
            {
                Node page1 = Column(Text("Primary content beside a right-to-left sheet.").Wrap(),
                    Text(() => Result).Wrap().TestId("rtl-side-result")).Gap(12).Padding(16);
                Node body = RightToLeftOpen
                    ? MaterialUI.SideSheet(page1, Column(Text("مرشحات").TextStyle(MaterialTypography.TitleMedium),
                        MaterialUI.TextButton("إغلاق", () => RightToLeftOpen = false).TestId("rtl-side-close")).Gap(12).Padding(16),
                        rightToLeft: true).Height(260)
                    : page1;
                return body.Direction(LayoutDirection.RightToLeft);
            })).Gap(12)),
        Example("Modal side sheet", Column(
            MaterialUI.FilledButton("Open modal side sheet", () =>
            {
                Node content = Column(
                    Row(Text("Details").TextStyle(MaterialTypography.TitleMedium), Spacer(),
                        MaterialUI.TextButton("Close", () => _modal?.Close()).TestId("modal-side-close")).Gap(8),
                    Text("A modal side sheet dims the page behind it and owns focus until it closes. Escape and the scrim dismiss it too; a visible close action comes from the content, as here.").Wrap(),
                    Column(Enumerable.Range(1, 12).Select(i => Text($"Detail {i}: a row of the sheet's own content.").Wrap().Padding(8)).ToArray()).Gap(2))
                    .Gap(12).Padding(16);
                _modal = MaterialUI.ModalSideSheet(WindowHost.Current!, content, "Example modal side sheet",
                    () => Result = "Modal side sheet dismissed.");
                Result = "Modal side sheet opened.";
            }).TestId("open-modal-side-sheet"),
            Text("Escape, the scrim, or the content's own Close action dismisses it and returns focus to the opener.").Wrap(),
            Text(() => Result).Wrap().TestId("modal-side-result")).Gap(12))).Gap(16);
}

using Fuju;
using Fuju.Material;
using Fuju.Theming;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

sealed class CarouselPage : Component
{
    protected override Node Build()
    {
        Node[] Cards(string prefix, int count, float width) => Enumerable.Range(1, count).Select(i =>
            MaterialCard.Filled(Column(Text($"{prefix} {i}").TextStyle(MaterialTypography.TitleMedium),
                Text(new[] { "Amber · warm light", "Cobalt · deep blue", "Coral · vivid color", "Emerald · green", "Indigo · dusk", "Lilac · soft violet" }[(i - 1) % 6]),
                Text($"Distinct item {i} of {count}")).Gap(8).Padding(16)
                .Background(MaterialColors.SurfaceContainerHigh).CornerRadius(16)).MinHeight(160).Width(width)).ToArray();
        return Column(
            Example("Horizontal snap carousel", Column(
                Text("Equal-width cards snap to each item. Use the horizontal scroll area or arrow keys to reach the last card; the next card peeks into view when space allows."),
                MaterialCarousel.Horizontal(Cards("Collection", 6, 210), 210, "Gallery cards", 12).TestId("gallery-carousel")).Gap(12)),
            Example("Uncontained free scroll", Column(
                Text("Items keep their own offsets instead of snapping to a grid; keyboard reveal still brings a clipped card into view."),
                MaterialCarousel.HorizontalUncontained(Cards("Free", 6, 180), 180, "Free cards", 8)
                    .TestId("gallery-carousel-uncontained")).Gap(12)),
            Example("Multi-browse", Column(
                Text("One focal card with compact neighbours; the strip interpolates as it scrolls."),
                MaterialCarousel.HorizontalMultiBrowse(Cards("Browse", 6, 240), 240, 88, "Browse cards", 8)
                    .TestId("gallery-carousel-browse")).Gap(12)),
            Example("Centered hero", Column(
                Text("Each snapped card is centered with symmetric edge space, so the focal item is never clipped."),
                MaterialCarousel.HorizontalHero(Cards("Hero", 5, 260), 260, 96, "Hero cards", 8)
                    .TestId("gallery-carousel-hero")).Gap(12)),
            Example("Narrow viewport", MaterialCarousel.Horizontal(Cards("Narrow", 4, 190), 190, "Narrow cards").Width(336).MinHeight(190)))
            .Gap(16);
    }
}

sealed partial class BottomSheetPage : Component
{
    [State] private partial string Result { get; set; } = "No sheet action yet.";
    [State] private partial bool StandardOpen { get; set; } = true;
    [State] private partial bool ConfiguredOpen { get; set; } = true;
    private readonly MaterialBottomSheetState _stopState = new();
    [State] private partial string ConfiguredResult { get; set; } = "Nothing configured yet.";
    private MaterialSheetSession? _session;
    protected override Node Build() => Sections(
        Example("Standard bottom sheet", Column(
            Row(
                MaterialButton.Outlined("Toggle standard sheet", () => StandardOpen = !StandardOpen).TestId("toggle-standard-sheet"),
                MaterialButton.Text("Peek", () => _stopState.SetValue(MaterialSheetValue.PartiallyExpanded)).TestId("sheet-value-peek"),
                MaterialButton.Text("Expanded", () => _stopState.SetValue(MaterialSheetValue.Expanded)).TestId("sheet-value-expanded"),
                MaterialButton.Text("Hide", () => _stopState.SetValue(MaterialSheetValue.Hidden)).TestId("sheet-value-hidden")).Gap(8),
            Text("Drag the handle to resize the sheet: it stays at the height you leave it. A click, Space or Enter switches its stops.").Wrap(),
            Dynamic(() =>
            {
                Node main = Column(Text("Primary content stays available above a standard bottom sheet."),
                    Text(() => Result).TestId("standard-sheet-result")).Gap(8).Padding(16);
                if (!StandardOpen) return main;
                Node sheet = Column(Text("Standard sheet").TextStyle(MaterialTypography.TitleMedium),
                    Text("Secondary content that coexists with the page.")).Gap(8).Padding(16);
                // The sheet expands into the height it is given: without one it can only be as tall as its own content,
                // so a drag would have nowhere to go.
                Node content = Column(sheet,
                    MaterialButton.Text("Close standard sheet",
                        () => { StandardOpen = false; Result = "Standard sheet closed."; }).TestId("standard-sheet-close"))
                    .Gap(8).Padding(16);
                return MaterialBottomSheet.Standard(main, content, _stopState).Height(360);
            })).Gap(12)),
        Example("Modal bottom sheet", Column(
        MaterialButton.Filled("Open bottom sheet", () =>
        {
            Node content = Column(Enumerable.Range(1, 24).Select(i =>
                Text($"Scrollable result {i}: additional details for the selected item.").Padding(12)).ToArray()).Gap(4);
            _session = MaterialBottomSheet.Show(WindowHost.Current!, content, "Example bottom sheet", () => Result = "Bottom sheet dismissed.");
            Result = "Bottom sheet opened.";
        }).TestId("open-bottom-sheet"),
        Text("Drag the sheet down to rest it lower, or most of the way down to dismiss it. Escape and the scrim dismiss it too; a sheet that wants a visible close action puts one in its own content."),
        Text(() => Result).TestId("bottom-sheet-result")).Gap(12)),
        Example("Configured sheet", Column(
            Text("A sheet's measurements are a MaterialSheetMetrics: this one leaves 120 dp peeking, expands to 70 % of its height, and is thrown away once a drag retracts half of it."),
            MaterialButton.Outlined("Toggle configured sheet", () => ConfiguredOpen = !ConfiguredOpen).TestId("toggle-configured-sheet"),
            Dynamic(() =>
            {
                Node main = Column(Text("The page keeps its own space while the sheet rests part way open."),
                    Text(() => ConfiguredResult).TestId("configured-sheet-result")).Gap(8).Padding(16);
                if (!ConfiguredOpen) return main;
                Node body = Column(Text("Configured sheet").TextStyle(MaterialTypography.TitleMedium),
                    Text("Peek 120 dp, expanded 70 %, retract 50 %.")).Gap(8).Padding(16);
                var metrics = new MaterialSheetMetrics(peekHeight: 120, expandedShare: .7f, retractShare: .5f);
                Node content = Column(body,
                    MaterialButton.Text("Close configured sheet",
                        () => { ConfiguredOpen = false; ConfiguredResult = "Configured sheet closed."; }).TestId("configured-sheet-close"))
                    .Gap(8).Padding(16);
                return MaterialBottomSheet.Standard(main, content, metrics: metrics).Height(360);
            })).Gap(12)));
}

sealed partial class SideSheetsPage : Component
{
    [State] private partial bool StandardOpen { get; set; } = true;
    [State] private partial string Result { get; set; } = "Main content is ready.";
    protected override Node Build() => Column(
        Example("Standard side sheet", Column(
            MaterialButton.Outlined("Toggle standard sheet", () => StandardOpen = !StandardOpen).TestId("toggle-standard-sheet"),
            Dynamic(() =>
            {
                Node main = Column(Text("Primary content remains available beside the standard sheet."),
                    MaterialButton.FilledTonal("Update main content", () => Result = "Main content updated while sheet stayed open."),
                    Text(() => Result).TestId("side-sheet-result")).Gap(12).Padding(16);
                if (!StandardOpen) return main;
                Node panel = Column(Text("Standard sheet").TextStyle(MaterialTypography.TitleMedium),
                    MaterialButton.Text("Close standard sheet", () => { StandardOpen = false; Result = "Standard sheet closed."; }).TestId("standard-sheet-close"))
                    .Gap(12).Padding(16);
                return MaterialSideSheet.Standard(main, panel);
            })).Gap(12)),
        Example("Modal side sheet", Column(MaterialButton.Filled("Open modal side sheet", () =>
        {
            Node content = Column(Enumerable.Range(1, 16).Select(i => Text($"Modal sheet detail {i}").Padding(12)).ToArray()).Gap(4);
            MaterialSideSheet.ShowModal(WindowHost.Current!, content, "Example modal side sheet", () => Result = "Modal side sheet dismissed.");
            Result = "Modal side sheet opened.";
        }).TestId("open-modal-side-sheet"),
            Text("The modal sheet blocks background controls. Close it or press Escape to return focus."),
            Text(() => Result)).Gap(12))).Gap(16);
}

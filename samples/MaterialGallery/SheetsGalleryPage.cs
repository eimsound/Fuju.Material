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
            Example("Narrow viewport", MaterialCarousel.Horizontal(Cards("Narrow", 4, 190), 190, "Narrow cards").Width(336).MinHeight(190)))
            .Gap(16);
    }
}

sealed partial class BottomSheetPage : Component
{
    [State] private partial string Result { get; set; } = "No sheet action yet.";
    private MaterialSheetSession? _session;
    protected override Node Build() => Example("Modal bottom sheet", Column(
        MaterialButton.Filled("Open bottom sheet", () =>
        {
            Node content = Column(Enumerable.Range(1, 24).Select(i =>
                Text($"Scrollable result {i}: additional details for the selected item.").Padding(12)).ToArray()).Gap(4);
            _session = MaterialBottomSheet.Show(WindowHost.Current!, content, "Example bottom sheet", () => Result = "Bottom sheet dismissed.");
            Result = "Bottom sheet opened.";
        }).TestId("open-bottom-sheet"),
        Text("Escape, the Close button, or the scrim dismisses the sheet; reopen it to try again."),
        Text(() => Result).TestId("bottom-sheet-result")).Gap(12));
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
                return MaterialSideSheet.Standard(main, panel, () => { StandardOpen = false; Result = "Standard sheet closed."; });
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

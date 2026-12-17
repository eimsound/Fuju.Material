using Fuju;
using Fuju.Material;
using Icons = Fuju.MaterialIcons.Outlined;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

sealed partial class ScrollbarsPage : Component
{
    [State] private partial bool Rtl { get; set; }

    protected override Node Build()
    {
        var open = Gallery.OpenPage.Get();
        var pages = List(() => Gallery.Matches(""), static page => page.Id,
            page => MaterialUI.ListItem(Text(page.Title), leading: Icon(page.Icon()).Width(24).Height(24),
                trailing: Icon(() => Rtl ? Icons.ArrowBack : Icons.ArrowForward).Width(20).Height(20),
                onClick: () => open?.Invoke(page.Id))
                .AccessibleName(page.Title))
            .ScrollBars(false).TestId("scroll-pages");
        var palette = ScrollView(Row(FoundationsPage.ColourCards()).Gap(12), ScrollAxes.Horizontal)
            .ScrollBars(false).TestId("scroll-palette");

        return Sections(
            Example("Scroll position",
                Column(
                    Wrap(
                            Row(MaterialUI.Switch(() => Rtl, value => Rtl = value, "Right to left").TestId("scroll-rtl")),
                            MaterialUI.TextButton("Start", () => Jump(false)).TestId("scroll-start"),
                            MaterialUI.TextButton("End", () => Jump(true)).TestId("scroll-end"))
                        .Gap(8).AlignItems(Align.Center),
                    Stack(palette,
                            MaterialUI.NonInteractiveScrollbar(palette, Orientation.Horizontal,
                                thumbColor: MaterialColors.Primary, trackColor: MaterialColors.SurfaceContainerHighest,
                                isFadeEnabled: false))
                        .AlignItems(Align.Stretch).Height(124).Direction(ReadingDirection),
                    Stack(pages, MaterialUI.NonInteractiveScrollbar(pages, crossAxisTrackInset: 4))
                        .AlignItems(Align.Stretch).Height(224).Direction(ReadingDirection)
                        .Background(MaterialColors.Surface).CornerRadius(MaterialCorners.Large).Clip())
                    .Gap(16).AlignItems(Align.Stretch),
                "The palette keeps its bar visible. Scroll the list to reveal a fading bar. Start and End move both views."));

        LayoutDirection ReadingDirection() => Rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight;

        void Jump(bool end)
        {
            palette.ScrollTo(end ? palette.MaxScrollOffset : default);
            pages.ScrollTo(end ? pages.MaxScrollOffset : default);
        }
    }
}

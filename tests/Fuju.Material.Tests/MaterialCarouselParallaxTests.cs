using Fuju;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialCarouselParallaxTests
{
    [TestMethod]
    public void VisibleItemsKeepTheirWholeSizeAndDoNotMove()
    {
        MaterialCarouselParallaxInfo info = MaterialCarouselParallax.Calculate(40, 200, 100, 0, 400);

        Assert.AreEqual(0, info.MaskStart, 0.001f);
        Assert.AreEqual(200, info.MaskEnd, 0.001f, "a visible item keeps its whole main axis");
        Assert.AreEqual(0, info.Parallax, 0.001f);
        Assert.AreEqual(0, info.MaskProgress, 0.001f);
        Assert.AreEqual(200, info.Size, 0.001f);
    }

    [TestMethod]
    public void AnItemLeavingTheStartIsMaskedFromItsStartAndMovesTowardsTheEnd()
    {
        // 200 x 100 is twice as wide as tall, so half the item stays visible.
        MaterialCarouselParallaxInfo info = MaterialCarouselParallax.Calculate(-50, 200, 100, 0, 400);

        Assert.AreEqual(25, info.MaskStart, 0.001f, "a quarter of the way out, a quarter of the masked 100 px is cut away");
        Assert.AreEqual(200, info.MaskEnd, 0.001f);
        Assert.AreEqual(25, info.Parallax, 0.001f);
        Assert.AreEqual(.25f, info.MaskProgress, 0.001f);
        Assert.AreEqual(175, info.Size, 0.001f);
    }

    [TestMethod]
    public void AnItemEnteringTheEndIsMaskedFromItsEndAndMovesTowardsTheStart()
    {
        MaterialCarouselParallaxInfo info = MaterialCarouselParallax.Calculate(350, 200, 100, 0, 400);

        Assert.AreEqual(0, info.MaskStart, 0.001f);
        Assert.AreEqual(125, info.MaskEnd, 0.001f, "three quarters out, three quarters of the masked 100 px is cut away");
        Assert.AreEqual(-75, info.Parallax, 0.001f);
        Assert.AreEqual(.75f, info.MaskProgress, 0.001f);
    }

    [TestMethod]
    public void FullyOffscreenItemsAreClampedToTheViewportEdge()
    {
        MaterialCarouselParallaxInfo leading = MaterialCarouselParallax.Calculate(-300, 200, 100, 0, 400);
        MaterialCarouselParallaxInfo trailing = MaterialCarouselParallax.Calculate(800, 200, 100, 0, 400);

        Assert.AreEqual(1, leading.MaskProgress, 0.001f);
        Assert.AreEqual(100, leading.Size, 0.001f, "the mask keeps its intensity share of the item");
        Assert.AreEqual(100, leading.Parallax, 0.001f);
        Assert.AreEqual(1, trailing.MaskProgress, 0.001f);
        Assert.AreEqual(100, trailing.Size, 0.001f);
        Assert.AreEqual(-100, trailing.Parallax, 0.001f);
    }

    [TestMethod]
    public void TheMaskIntensityFollowsTheAspectRatio()
    {
        // 200 x 50 is wider than 16:9, so half is kept.
        Assert.AreEqual(100, MaskSize(200, 50), 0.01f);
        // 200 x 100 is 2:1, also wider than 16:9.
        Assert.AreEqual(100, MaskSize(200, 100), 0.01f);
        // 1:2 is taller than 9:16, so a quarter is kept.
        Assert.AreEqual(12.5f, MaskSize(50, 100), 0.01f, "a tall item keeps a quarter");
        // 16:9 exactly falls outside the source's open interpolation range and keeps a quarter.
        Assert.AreEqual(40, MaskSize(160, 90), 0.01f, "the source's boundary case");
        // Square keeps a quarter as well.
        Assert.AreEqual(25, MaskSize(100, 100), 0.01f, "square keeps a quarter");
    }

    [TestMethod]
    public void SquareAndIntermediateAspectsInterpolateBetweenTheStops()
    {
        // 3:2 sits a little under halfway from 1 to 16:9: 1/3 + (1/2 - 1/3) * (0.5 / (7/9)).
        float wide = 150 * (1f / 3 + (1f / 6) * (.5f / (7f / 9)));
        Assert.AreEqual(wide, MaskSize(150, 100), 0.01f);
        // 3:4 sits halfway from 9:16 to 1: 1/4 + (1/3 - 1/4) * ((3/4 - 9/16) / (1 - 9/16)).
        float tall = 75 * (.25f + (1f / 12) * ((.75f - (9f / 16)) / (1 - (9f / 16))));
        Assert.AreEqual(tall, MaskSize(75, 100), 0.01f);
    }

    [TestMethod]
    public void DegenerateSizesProduceNoNegativeMaskOrShift()
    {
        MaterialCarouselParallaxInfo zero = MaterialCarouselParallax.Calculate(0, 0, 100, 0, 400);
        MaterialCarouselParallaxInfo noHeight = MaterialCarouselParallax.Calculate(0, 100, 0, 0, 400);

        Assert.AreEqual(0, zero.Size, 0.001f);
        Assert.AreEqual(0, zero.Parallax, 0.001f);
        Assert.AreEqual(0, noHeight.Size, 0.001f);
        Assert.AreEqual(0, noHeight.Parallax, 0.001f);
    }

    [TestMethod]
    public void MixedWidthCarouselMovesAnItemsContentAsItLeavesTheViewport()
    {
        Color cardColor = MaterialTheme.Light.Get(MaterialColors.Primary);
        Color markerColor = MaterialTheme.Light.Get(MaterialColors.OnPrimary);
        Node[] cards = Enumerable.Range(0, 4).Select(i => Stack(
                Row(Stack().Width(80).Height(80), Stack().Width(20).Height(80).Background(markerColor)))
            .Height(80).Background(cardColor).AlignItems(Align.Start)).ToArray();
        Node carousel = MaterialUI.UncontainedCarousel(cards, [200f, 200f, 200f, 200f],
            accessibleName: "Parallax", itemSpacing: 8).Width(300);
        using var ui = UITest.Mount(() => Column(carousel).Padding(10), new Size(350, 120));
        var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode)!;
        scroll.ScrollTo(60, 0);
        ui.RunUntilIdle();

        // The first card sits 60 px outside the viewport and is 200 x 80, so half its width is its parallax distance
        // and a third of the way out moves its content by 30 px. Its 80 px marker therefore lands at 60..80 px on screen
        // rather than at 30..50 px.
        Rect bounds = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Group, "Parallax item 1 of 4").Node!);
        Image image = ui.Capture();
        int y = (int)(bounds.Y + (bounds.Height / 2));
        Pixel beforeMarker = image[(int)(bounds.X + 90), y];
        Pixel marker = image[(int)(bounds.X + 120), y];

        Assert.IsTrue(Pixel.Distance(beforeMarker, Pixel.Of(cardColor)) <= 1, "the content moved past the marker's rest");
        Assert.IsTrue(Pixel.Distance(marker, Pixel.Of(markerColor)) <= 1, "the marker moved towards the end by 30 px");
    }

    private static float MaskSize(float mainAxis, float crossAxis) =>
        MaterialCarouselParallax.Calculate(-1_000, mainAxis, crossAxis, 0, 100_000).Size;
}

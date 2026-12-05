using Fuju;
using Fuju.Accessibility;
using Fuju.Platform;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialCarouselFormsTests
{
    [TestMethod]
    public void MixedWidthsLayItemsOutAtTheirOwnWidthsAndStayFreeScrolling()
    {
        Node[] cards = Cards(60);
        float[] widths = [80, 120, 160];
        Node carousel = MaterialUI.UncontainedCarousel(cards, widths, "Mixed", 8).Width(300);
        using var ui = UITest.Mount(() => Column(carousel), new Size(320, 120));
        var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode)!;

        Rect first = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Group, "Mixed item 1 of 3").Node!);
        Rect second = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Group, "Mixed item 2 of 3").Node!);
        Rect third = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Group, "Mixed item 3 of 3").Node!);

        Assert.AreEqual(80, first.Width, 0.1f);
        Assert.AreEqual(120, second.Width, 0.1f);
        Assert.AreEqual(160, third.Width, 0.1f);
        Assert.AreEqual(first.Right + 8, second.X, 0.1f);
        Assert.AreEqual(second.Right + 8, third.X, 0.1f);

        scroll.ScrollTo(40, 0);
        ui.RunUntilIdle();
        Assert.AreEqual(40, scroll.ScrollOffset.X, 0.1f, "mixed widths stay between anchors");
        Assert.AreEqual(80, UITest.BoundsOf(ui.FindAccessible(SemanticRole.Group, "Mixed item 1 of 3").Node!).Width,
            0.1f, "scrolling does not resize the items");
    }

    [TestMethod]
    public void MixedWidthsMirrorInRtl()
    {
        Node carousel = MaterialUI.UncontainedCarousel(Cards(60), [80f, 120f, 160f], "Mirrored", 8)
            .Width(300).Direction(LayoutDirection.RightToLeft);
        using var ui = UITest.Mount(() => Column(carousel).AlignItems(Align.Stretch), new Size(320, 120));
        var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode)!;

        Rect first = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Group, "Mirrored item 1 of 3").Node!);
        Rect second = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Group, "Mirrored item 2 of 3").Node!);

        Assert.AreEqual(80, first.Width, 0.1f);
        Assert.AreEqual(scroll.Bounds.Right, first.Right, 0.5f, "the first item starts at the reading start");
        Assert.AreEqual(first.X, second.Right + 8, 0.1f, "the second item follows to the left");
    }

    [TestMethod]
    public void MixedWidthsValidateTheirLengthsAndValues()
    {
        Node[] cards = Cards(80);
        Assert.Throws<ArgumentNullException>(() => MaterialUI.UncontainedCarousel(cards, (float[])null!, "Mixed"));
        Assert.Throws<ArgumentException>(() => MaterialUI.UncontainedCarousel(cards, [80f, 90f], "Mixed"));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MaterialUI.UncontainedCarousel(cards, [80f, float.NaN, 90f], "Mixed"));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MaterialUI.UncontainedCarousel(cards, [80f, 0f, 90f], "Mixed"));
    }

    [TestMethod]
    public void FullScreenItemsFillTheViewportWithTheReferenceGapAndSnapOneAtATime()
    {
        Node[] cards = Cards(80);
        Node carousel = MaterialUI.FullScreenCarousel(cards, "Full", 16);
        using var ui = UITest.Mount(() => Column(carousel), new Size(320, 120));
        var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode)!;
        Node first = ui.FindAccessible(SemanticRole.Group, "Full item 1 of 3").Node!;

        Assert.AreEqual(320, UITest.BoundsOf(first).Width, 0.1f, "a full-screen item fills the carousel");
        Assert.AreEqual(0, UITest.BoundsOf(first).X, 0.1f, "there is no side inset");
        Assert.IsTrue(ui.Focus(first));
        Assert.IsTrue(ui.Press(Fuju.Key.ArrowRight));
        Assert.IsTrue(ui.Press(Fuju.Key.ArrowRight));
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.AreEqual(2 * (320 + 16), scroll.ScrollOffset.X, 1.1f, "each page is one item and the gap");

        ui.Window.Resize(new Size(420, 120), 1);
        ui.RunUntilIdle();
        Rect resized = UITest.BoundsOf(first);
        Assert.AreEqual(420, resized.Width, 0.1f, "a resized full-screen carousel re-measures its items");
        Assert.AreEqual(2 * (420 + 16), scroll.ScrollOffset.X, 1.1f, "the focused page stays aligned after the resize");
    }

    [TestMethod]
    public void FullScreenValidatesItsItemsAndSpacing()
    {
        Assert.Throws<ArgumentException>(() => MaterialUI.FullScreenCarousel([]));
        Assert.Throws<ArgumentOutOfRangeException>(() => MaterialUI.FullScreenCarousel(Cards(80), "Full", float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => MaterialUI.FullScreenCarousel(Cards(80), "Full", -1));
        Assert.Throws<ArgumentException>(() => MaterialUI.FullScreenCarousel(Cards(80), " "));
    }

    private static Node[] Cards(float height) =>
        Enumerable.Range(1, 3).Select(i => Stack(Text($"Card {i}")).Height(height)).ToArray();
}

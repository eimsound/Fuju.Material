using Fuju;
using Fuju.Theming;
using Fuju.Accessibility;
using Fuju.Testing;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialCarouselTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    [TestMethod]
    public void HorizontalKeyboardAdvancesToLogicalCardAnchors()
    {
        Node carousel = MaterialUI.HorizontalCarousel(
            Enumerable.Range(0, 5).Select(i => Stack(Text($"Card {i + 1}")).Height(120)).ToArray(),
            itemWidth: 180, accessibleName: "Featured", itemSpacing: 8).Width(220);
        using var ui = UITest.Mount(() => Column(carousel), new Size(240, 180));

        Assert.AreEqual("Featured", ui.FindAccessible(SemanticRole.Group, "Featured").Name);
        Node first = ui.FindAccessible(SemanticRole.Group, "Featured item 1 of 5").Node!;
        Assert.IsTrue(ui.Focus(first));
        Assert.IsTrue(ui.Press(Fuju.Key.ArrowRight));
        Assert.IsTrue(ui.Press(Fuju.Key.ArrowRight));
        var scroll = (Fuju.ScrollViewNode)first.Parent!.Parent!;
        float step = UITest.BoundsOf(first).Width + 8;
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.AreEqual(MathF.Min(step * 2, scroll.MaxScrollOffset.X), scroll.ScrollOffset.X, 1.1f);
    }

    [TestMethod]
    public void HorizontalValidatesEmptyAndNonFiniteDimensions()
    {
        Assert.Throws<ArgumentException>(() => MaterialUI.HorizontalCarousel([]));
        Node[] one = [Stack(Text("one"))];
        Assert.Throws<ArgumentOutOfRangeException>(() => MaterialUI.HorizontalCarousel(one, float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => MaterialUI.HorizontalCarousel(one, float.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>(() => MaterialUI.HorizontalCarousel(one, itemSpacing: float.PositiveInfinity));
    }

    [TestMethod]
    public void HorizontalCardsKeepEqualWidthsAndKeyboardReachesTheTerminalItem()
    {
        Node carousel = MaterialUI.HorizontalCarousel(
            Enumerable.Range(0, 5).Select(i => Stack(Text($"Equal {i + 1}")).Height(90)).ToArray(),
            itemWidth: 140, itemSpacing: 8).Width(190);
        using var ui = UITest.Mount(() => Column(carousel).AlignItems(Align.Stretch), new Size(210, 130));
        float[] widths = Enumerable.Range(1, 5).Select(i => UITest.BoundsOf(ui.FindAccessible(
            SemanticRole.Group, $"Carousel item {i} of 5").Node!).Width).ToArray();
        foreach (float width in widths) Assert.AreEqual(widths[0], width, 0.1f);
        Node first = ui.FindAccessible(SemanticRole.Group, "Carousel item 1 of 5").Node!;
        Assert.IsTrue(ui.Focus(first));
        for (int i = 0; i < 4; i++) Assert.IsTrue(ui.Press(Fuju.Key.ArrowRight));
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Group, "Carousel item 5 of 5").Node!.IsFocused);
        var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode)!;
        Assert.AreEqual(scroll.MaxScrollOffset.X, scroll.ScrollOffset.X, 1.1f,
            "the terminal card is reachable and the final anchor is the logical end");
    }

    [TestMethod]
    public void HorizontalCardsRemainEqualInNarrowViewportAndSnapWithReducedMotion()
    {
        AppTheme.ReducesMotion = true;
        Node carousel = MaterialUI.HorizontalCarousel(
            Enumerable.Range(0, 4).Select(i => Stack(Text($"Narrow {i}")).Height(80)).ToArray(),
            itemWidth: 140);
        using var ui = UITest.Mount(() => Column(carousel), new Size(170, 110));
        var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode)!;
        float extent = scroll.ContentSize.Width;
        float narrowWidth = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Group, "Carousel item 1 of 4").Node!).Width;
        Assert.AreEqual(130, narrowWidth, 0.1f);
        Assert.IsGreaterThanOrEqualTo(32, scroll.Bounds.Width - narrowWidth - 8, "narrow layout preserves the peek token");
        scroll.ScrollTo(37, 0);
        ui.Scroll(scroll, 24, 0);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(240));
        Assert.AreEqual(0, scroll.ScrollOffset.X, 1.1f, "reduced motion snaps to the nearest first anchor");
        Assert.AreEqual(extent, scroll.ContentSize.Width, 0.1f, "scroll animation does not change logical extent");
    }

    [TestMethod]
    public void HorizontalResizesViewportAndRecomputesLogicalExtent()
    {
        Node carousel = MaterialUI.HorizontalCarousel(
            Enumerable.Range(0, 4).Select(i => Stack(Text($"Resize {i}")).Height(80)).ToArray(), itemWidth: 140);
        using var ui = UITest.Mount(() => Column(carousel).AlignItems(Align.Stretch), new Size(170, 110));
        var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode)!;
        float narrowWidth = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Group, "Carousel item 1 of 4").Node!).Width;
        float narrowExtent = scroll.ContentSize.Width;
        Assert.AreEqual(130, narrowWidth, 0.1f);
        ui.Window.Resize(new Fuju.Size(260, 110), 1);
        ui.RunUntilIdle();
        float wideWidth = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Group, "Carousel item 1 of 4").Node!).Width;
        Assert.AreEqual(140, wideWidth, 0.1f);
        Assert.AreNotEqual(narrowExtent, scroll.ContentSize.Width);
        Assert.AreEqual(scroll.MaxScrollOffset.X, 3 * (wideWidth + 8), 1.1f,
            "resize recomputes the terminal logical anchor from the effective card width");
    }

    [TestMethod]
    public void WheelSettlesOnNearestAnchorInLtrAndRtlNarrowViewports()
    {
        foreach (LayoutDirection direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
        {
            Node carousel = MaterialUI.HorizontalCarousel(
                Enumerable.Range(0, 6).Select(i => Stack(Text($"Tile {i}")).Height(96)).ToArray(),
                itemWidth: 160, itemSpacing: 8).Width(180).Direction(direction);
            using var ui = UITest.Mount(() => Column(carousel), new Size(200, 130));
            var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode)!;
            scroll.ScrollTo(125, 0);
            float intermediate = scroll.ScrollOffset.X;
            Assert.AreEqual(125, intermediate, 0.1f);
            ui.Scroll(scroll, direction == LayoutDirection.RightToLeft ? -24 : 24, 0);
            float wheelOffset = scroll.ScrollOffset.X;
            Assert.IsTrue(MathF.Abs(wheelOffset - intermediate) > 0.5f, "horizontal wheel input must move the viewport");
            ui.AdvanceTime(TimeSpan.FromMilliseconds(240));
            float settled = scroll.ScrollOffset.X;
            Assert.IsTrue(MathF.Abs(settled - wheelOffset) > 0.5f, $"offset {wheelOffset} should settle to anchor");
            Node first = ui.FindAccessible(SemanticRole.Group, "Carousel item 1 of 6").Node!;
            float anchor = UITest.BoundsOf(first).Width + 8;
            Assert.IsTrue(MathF.Min(MathF.Abs(settled), MathF.Abs(settled - anchor)) < 1.1f,
                $"logical offset {settled} should align to measured leading anchor {anchor}");
            Assert.IsTrue(settled < scroll.MaxScrollOffset.X + 0.1f);
        }
    }

    [TestMethod]
    public void AWheelTurnedWhileTheCarouselSettlesStillMovesIt()
    {
        Node carousel = MaterialUI.HorizontalCarousel(
            Enumerable.Range(0, 6).Select(i => Stack(Text($"Tile {i}")).Height(96)).ToArray(),
            itemWidth: 160, itemSpacing: 8).Width(180);
        using var ui = UITest.Mount(() => Column(carousel), new Size(200, 130));
        var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode)!;
        Fuju.Point pointer = new(scroll.Bounds.X + 10, scroll.Bounds.Y + 10);
        ui.AdvanceTime(TimeSpan.FromSeconds(5));
        ui.Window.Scroll(new ScrollEvent(pointer, 60, 0) { IsPrecise = true });
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Assert.AreEqual(60f, scroll.ScrollOffset.X, .5f, "the first scroll after a pause gets the full quiet interval");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(60));
        float settling = scroll.ScrollOffset.X;
        Assert.IsTrue(settling is > 0 and < 60, "the carousel is on its way back to the first card");

        ui.Window.Scroll(new ScrollEvent(pointer, 120, 0));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Assert.IsGreaterThan(settling, scroll.ScrollOffset.X, "the notch moves the content on");
    }

    [TestMethod]
    public void TrackpadEndWithZeroDeltaSnapsAndVerticalPhaseDoesNotInterruptIt()
    {
        Node carousel = MaterialUI.HorizontalCarousel(
            Enumerable.Range(0, 5).Select(i => Stack(Text($"Phase {i}")).Height(90)).ToArray(), itemWidth: 120);
        using var ui = UITest.Mount(() => Column(carousel), new Size(210, 130));
        var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode)!;
        Fuju.Point pointer = new(scroll.Bounds.X + 10, scroll.Bounds.Y + 10);
        ui.Window.Scroll(new ScrollEvent(pointer, 0, 12) { IsPrecise = true, Phase = ScrollPhase.Began });
        ui.Window.Scroll(new ScrollEvent(pointer, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
        ui.AdvanceTime(TimeSpan.FromMilliseconds(240));
        Assert.AreEqual(0, scroll.ScrollOffset.X, 0.1f, "vertical-only phases move nothing");

        scroll.ScrollTo(27, 0);
        ui.Window.Scroll(new ScrollEvent(pointer, 12, 0) { IsPrecise = true, Phase = ScrollPhase.Began });
        ui.Window.Scroll(new ScrollEvent(pointer, 12, 0) { IsPrecise = true, Phase = ScrollPhase.Changed });
        float between = scroll.ScrollOffset.X;
        Assert.IsGreaterThan(0, between);
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.IsFalse(ui.Host.Clock.IsRunning, "holding the trackpad still requests no frames");
        Assert.AreEqual(between, scroll.ScrollOffset.X);
        ui.Window.Scroll(new ScrollEvent(pointer, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Assert.AreEqual(between, scroll.ScrollOffset.X, "the quiet interval begins on release");
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.AreEqual(0, scroll.ScrollOffset.X, 1.1f, "zero-delta horizontal Ended completes the observed gesture");
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ScrollingThePageOverACarouselMovesOnlyThePage(bool userScrollEnabled)
    {
        Node carousel = MaterialUI.HorizontalCarousel(
            Enumerable.Range(0, 5).Select(i => Stack(Text($"Page {i}")).Height(90)).ToArray(), itemWidth: 120,
            userScrollEnabled: () => userScrollEnabled);
        var page = ScrollView(Column(Stack().Height(100), carousel, Stack().Height(900)));
        using var ui = UITest.Mount(() => page, new Size(210, 300));
        var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode && node != page)!;
        Fuju.Point pointer = UITest.CenterOf(scroll);
        for (int i = 0; i < 6; i++)
            ui.Window.Scroll(new ScrollEvent(pointer, 4, 8) { IsPrecise = true });
        ui.RunAnimations();
        Assert.AreEqual(48, page.ScrollOffset.Y, .1f, "the page takes the vertical scroll");
        Assert.AreEqual(0, scroll.ScrollOffset.X, .1f, "its sideways noise does not move the carousel");
        ui.Window.Scroll(new ScrollEvent(UITest.CenterOf(scroll), 30, 4) { IsPrecise = true });
        Assert.AreEqual(userScrollEnabled ? 30 : 0, scroll.ScrollOffset.X, .1f, "a sideways scroll is the carousel's");
        Assert.AreEqual(48, page.ScrollOffset.Y, .1f);
    }

    [TestMethod]
    public void ACarouselWithoutUserScrollingTakesNoPartOfASlantingScroll()
    {
        Node carousel = MaterialUI.HorizontalCarousel(
            Enumerable.Range(0, 5).Select(i => Stack(Text($"Alone {i}")).Height(90)).ToArray(), itemWidth: 120,
            userScrollEnabled: () => false);
        using var ui = UITest.Mount(() => Column(carousel), new Size(210, 130));
        var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode)!;
        ui.Window.Scroll(new ScrollEvent(UITest.CenterOf(scroll), 10, 14) { IsPrecise = true });
        Assert.AreEqual(0, scroll.ScrollOffset.X, .1f);
    }
}

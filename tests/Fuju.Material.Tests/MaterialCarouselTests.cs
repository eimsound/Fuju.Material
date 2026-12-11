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
        ui.Window.Scroll(new ScrollEvent(pointer, 60, 0) { IsPrecise = true });
        ui.AdvanceTime(TimeSpan.FromMilliseconds(160));
        float settling = scroll.ScrollOffset.X;
        Assert.IsTrue(scroll.IsScrollAnimating && settling is > 0 and < 60, "the carousel is on its way back to the first card");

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
        scroll.ScrollTo(37, 0);
        Fuju.Point pointer = new(scroll.Bounds.X + 10, scroll.Bounds.Y + 10);
        ui.Window.Scroll(new ScrollEvent(pointer, 0, 12) { IsPrecise = true, Phase = ScrollPhase.Began });
        ui.Window.Scroll(new ScrollEvent(pointer, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
        ui.AdvanceTime(TimeSpan.FromMilliseconds(240));
        Assert.AreEqual(37, scroll.ScrollOffset.X, 0.1f, "vertical-only phases do not initiate snapping");

        scroll.ScrollTo(37, 0);
        ui.Window.Scroll(new ScrollEvent(pointer, 12, 0) { IsPrecise = true, Phase = ScrollPhase.Began });
        ui.Window.Scroll(new ScrollEvent(pointer, 12, 0) { IsPrecise = true, Phase = ScrollPhase.Changed });
        ui.Window.Scroll(new ScrollEvent(pointer, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
        float between = scroll.ScrollOffset.X;
        Assert.IsGreaterThan(0, between);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(240));
        Assert.AreEqual(0, scroll.ScrollOffset.X, 1.1f, "zero-delta horizontal Ended completes the observed gesture");
    }

    [TestMethod]
    public void HorizontalMultiBrowseInterpolatesCardBoundsWithoutOverlap()
    {
        Node carousel = MaterialUI.MultiBrowseCarousel(
            Enumerable.Range(0, 6).Select(i => Stack(Text($"Browse {i}")).Height(90)).ToArray(),
            itemWidth: 180, compactWidth: 96, itemSpacing: 8).Width(260);
        using var ui = UITest.Mount(() => Column(carousel), new Size(280, 130));
        var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode)!;
        Node first = ui.FindAccessible(SemanticRole.Group, "Carousel item 1 of 6").Node!;
        Node second = ui.FindAccessible(SemanticRole.Group, "Carousel item 2 of 6").Node!;
        Assert.AreEqual(180, UITest.BoundsOf(first).Width, 0.1f);
        Assert.AreEqual(96, UITest.BoundsOf(second).Width, 0.1f);
        scroll.ScrollTo(90, 0);
        ui.Scroll(scroll, 10, 0);
        ui.RunUntilIdle();
        float[] xs = Enumerable.Range(1, 6).Select(i => UITest.BoundsOf(ui.FindAccessible(
            SemanticRole.Group, $"Carousel item {i} of 6").Node!).X).ToArray();
        float[] widths = Enumerable.Range(1, 6).Select(i => UITest.BoundsOf(ui.FindAccessible(
            SemanticRole.Group, $"Carousel item {i} of 6").Node!).Width).ToArray();
        Assert.IsTrue(widths.Any(w => w > 96.1f && w < 179.9f), "intermediate frame has interpolated widths");
        for (int i = 0; i < xs.Length - 1; i++)
            Assert.IsTrue(xs[i] + widths[i] <= xs[i + 1] + 0.1f, $"cards {i} and {i + 1} overlap");
    }

    [TestMethod]
    public void MultiBrowseKeyboardAnchorsStayVisibleAndFocalAcrossDirectionAndResize()
    {
        foreach (LayoutDirection direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
        {
            AppTheme.ReducesMotion = false;
            Node carousel = MaterialUI.MultiBrowseCarousel(
                Enumerable.Range(0, 5).Select(i => Stack(Text($"Anchor {i}")).Height(80)).ToArray(),
                itemWidth: 180, compactWidth: 96).Width(170).Direction(direction);
            using var ui = UITest.Mount(() => Column(carousel).AlignItems(Align.Stretch), new Size(190, 120));
            var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode)!;
            Node firstCard = ui.FindAccessible(SemanticRole.Group, "Carousel item 1 of 5").Node!;
            Assert.IsTrue(ui.Focus(firstCard));
            for (int i = 0; i < 5; i++)
            {
                Node card = ui.FindAccessible(SemanticRole.Group, $"Carousel item {i + 1} of 5").Node!;
                if (i > 0) Assert.IsTrue(ui.Press(direction == LayoutDirection.LeftToRight ? Fuju.Key.ArrowRight : Fuju.Key.ArrowLeft));
                ui.AdvanceTime(TimeSpan.FromSeconds(2));
                ui.RunUntilIdle();
                Assert.IsTrue(card.IsFocused, $"focus lost at {direction} item {i}");
                float effectiveFocal = MathF.Min(180, scroll.Bounds.Width - 32 - 8);
                float expectedAnchor = i * (effectiveFocal + 8);
                Assert.AreEqual(expectedAnchor, scroll.ScrollOffset.X, 1.1f, $"anchor {direction} item {i}");
                var bounds = UITest.BoundsOf(card);
                Assert.IsTrue(bounds.X < scroll.Bounds.Right && bounds.Right > scroll.Bounds.X, $"item {i} clipped away");
                float logicalLeading = direction == LayoutDirection.LeftToRight ? scroll.Bounds.X : scroll.Bounds.Right - bounds.Width;
                Assert.AreEqual(logicalLeading, bounds.X, 1.1f, $"item {i} not aligned to logical leading edge");
                Assert.AreEqual(effectiveFocal, bounds.Width, 1.1f, $"item {i} is not focal width");
            }
            float beforeResize = scroll.MaxScrollOffset.X;
            ui.Window.Resize(new Fuju.Size(290, 120), 1);
            ui.RunUntilIdle();
            Assert.AreNotEqual(beforeResize, scroll.MaxScrollOffset.X, "same mounted carousel recomputes anchors on resize");
        }
    }

    [TestMethod]
    public void MultiBrowseReducedMotionAndWheelReachIntermediateAndTerminalAnchors()
    {
        AppTheme.ReducesMotion = true;
        Node carousel = MaterialUI.MultiBrowseCarousel(
            Enumerable.Range(0, 5).Select(i => Stack(Text($"Input {i}")).Height(80)).ToArray(),
            itemWidth: 170, compactWidth: 88).Width(230);
        using var ui = UITest.Mount(() => Column(carousel), new Size(250, 120));
        var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode)!;
        Node second = ui.FindAccessible(SemanticRole.Group, "Carousel item 2 of 5").Node!;
        Assert.IsTrue(ui.Focus(ui.FindAccessible(SemanticRole.Group, "Carousel item 1 of 5").Node!));
        Assert.IsTrue(ui.Press(Fuju.Key.ArrowRight));
        ui.RunUntilIdle();
        Assert.AreEqual(178, scroll.ScrollOffset.X, 1.1f, "reduced motion reaches the next anchor immediately");
        Assert.AreEqual(170, UITest.BoundsOf(second).Width, 0.1f);

        scroll.ScrollTo(120, 0);
        Fuju.Point pointer = new(scroll.Bounds.X + 12, scroll.Bounds.Y + 12);
        ui.Window.Scroll(new ScrollEvent(pointer, 18, 0) { IsPrecise = true, Phase = ScrollPhase.Began });
        ui.Window.Scroll(new ScrollEvent(pointer, 18, 0) { IsPrecise = true, Phase = ScrollPhase.Changed });
        ui.Window.Scroll(new ScrollEvent(pointer, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
        ui.AdvanceTime(TimeSpan.FromMilliseconds(240));
        float expected = MathF.Round(scroll.ScrollOffset.X / 178) * 178;
        Assert.AreEqual(expected, scroll.ScrollOffset.X, 1.1f, "wheel settles on a logical anchor");
        pointer = new Fuju.Point(scroll.Bounds.X + 12, scroll.Bounds.Y + 12);
        ui.Window.Scroll(new ScrollEvent(pointer, 10000, 0) { IsPrecise = true, Phase = ScrollPhase.Began });
        ui.Window.Scroll(new ScrollEvent(pointer, 10000, 0) { IsPrecise = true, Phase = ScrollPhase.Changed });
        ui.Window.Scroll(new ScrollEvent(pointer, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
        ui.AdvanceTime(TimeSpan.FromMilliseconds(240));
        Node last = ui.FindAccessible(SemanticRole.Group, "Carousel item 5 of 5").Node!;
        Assert.AreEqual(scroll.MaxScrollOffset.X, scroll.ScrollOffset.X, 1.1f, "wheel can settle on terminal anchor");
        Assert.AreEqual(170, UITest.BoundsOf(last).Width, 0.1f, "terminal wheel anchor gives last card focal width");
    }

    [TestMethod]
    public void MultiBrowseVeryNarrowViewportDropsPeekInsteadOfCollapsingCard()
    {
        Node carousel = MaterialUI.MultiBrowseCarousel(
            Enumerable.Range(0, 3).Select(i => Stack(Text($"Tiny {i}")).Height(60)).ToArray(),
            itemWidth: 180, compactWidth: 96, itemSpacing: 16).Width(36);
        using var ui = UITest.Mount(() => Column(carousel).AlignItems(Align.Stretch), new Size(40, 90));
        var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode)!;
        Node first = ui.FindAccessible(SemanticRole.Group, "Carousel item 1 of 3").Node!;
        float width = UITest.BoundsOf(first).Width;
        Assert.AreEqual(scroll.Bounds.Width, width, 0.1f, "when minimum card plus peek cannot fit, retain the complete narrow card");
        Assert.IsGreaterThanOrEqualTo(0, scroll.Bounds.Width - width);
        Assert.AreEqual(0, scroll.ScrollOffset.X, 0.1f);
    }
    [TestMethod]
    public void UncontainedWheelRemainsFreeAndKeyboardOnlyRevealsClippedCardsInLtrAndRtl()
    {
        foreach (LayoutDirection direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
        {
            Node carousel = MaterialUI.UncontainedCarousel(
                Enumerable.Range(0, 6).Select(i => Stack(Text($"Free {i}")).Height(80)).ToArray(),
                itemWidth: 80, accessibleName: "Free", itemSpacing: 8).Width(190).Direction(direction);
            using var ui = UITest.Mount(() => Column(carousel), new Size(210, 120));
            var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode)!;
            scroll.ScrollTo(37, 0);
            Fuju.Point pointer = new(scroll.Bounds.X + 12, scroll.Bounds.Y + 12);
            float delta = direction == LayoutDirection.LeftToRight ? 19 : -19;
            ui.Window.Scroll(new ScrollEvent(pointer, delta, 0) { IsPrecise = true, Phase = ScrollPhase.Began });
            ui.Window.Scroll(new ScrollEvent(pointer, delta, 0) { IsPrecise = true, Phase = ScrollPhase.Changed });
            ui.Window.Scroll(new ScrollEvent(pointer, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
            float freeOffset = scroll.ScrollOffset.X;
            Assert.AreNotEqual(37, freeOffset, 0.1f, "wheel/trackpad input moves the strip");
            ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
            Assert.AreEqual(freeOffset, scroll.ScrollOffset.X, 0.1f, "Uncontained stays between anchors");

            Node first = ui.FindAccessible(SemanticRole.Group, "Free item 1 of 6").Node!;
            Node second = ui.FindAccessible(SemanticRole.Group, "Free item 2 of 6").Node!;
            Assert.IsTrue(ui.Focus(first));
            float beforeVisibleMove = scroll.ScrollOffset.X;
            Assert.IsTrue(ui.Press(direction == LayoutDirection.LeftToRight ? Fuju.Key.ArrowRight : Fuju.Key.ArrowLeft));
            Assert.AreEqual(beforeVisibleMove, scroll.ScrollOffset.X, 0.1f, "visible next card does not page");
            Assert.IsTrue(second.IsFocused);
            for (int i = 0; i < 3; i++) Assert.IsTrue(ui.Press(direction == LayoutDirection.LeftToRight ? Fuju.Key.ArrowRight : Fuju.Key.ArrowLeft));
            Node fifth = ui.FindAccessible(SemanticRole.Group, "Free item 5 of 6").Node!;
            var bounds = UITest.BoundsOf(fifth);
            Assert.IsTrue(bounds.X < scroll.Bounds.Right && bounds.Right > scroll.Bounds.X, "keyboard reveal keeps target visible");
        }
    }

    [TestMethod]
    public void HeroCentersSnappedFocalCardsWithPreviewsInBothDirections()
    {
        foreach (LayoutDirection direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
        {
            AppTheme.ReducesMotion = false;
            Node carousel = MaterialUI.HeroCarousel(
                Enumerable.Range(0, 5).Select(i => Stack(Text($"Hero {i}")).Height(84)).ToArray(),
                itemWidth: 150, compactWidth: 54, accessibleName: "Hero", itemSpacing: 8)
                .Direction(direction);
            using var ui = UITest.Mount(() => Column(carousel).AlignItems(Align.Stretch), new Size(300, 130));
            var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode)!;
            Node Card(int i) => ui.FindAccessible(SemanticRole.Group, $"Hero item {i + 1} of 5").Node!;
            float center = scroll.Bounds.X + scroll.Bounds.Width / 2;
            Assert.IsTrue(ui.Focus(Card(0)));
            foreach (int i in new[] { 0, 1, 4 })
            {
                for (int key = 0; !Card(i).IsFocused && key < 5; key++)
                    Assert.IsTrue(ui.Press(direction == LayoutDirection.LeftToRight ? Fuju.Key.ArrowRight : Fuju.Key.ArrowLeft));
                Assert.IsTrue(Card(i).IsFocused, $"bounded keyboard movement reaches {i}");
                ui.AdvanceTime(TimeSpan.FromSeconds(2));
                var bounds = UITest.BoundsOf(Card(i));
                Assert.AreEqual(center, bounds.X + bounds.Width / 2, 1.1f, $"Hero {direction} card {i} centers");
                Assert.IsTrue(bounds.X >= scroll.Bounds.X - .1f && bounds.Right <= scroll.Bounds.Right + .1f);
                if (i == 1)
                {
                    var positions = Enumerable.Range(0, 5).Select(j => UITest.BoundsOf(Card(j)))
                        .OrderBy(b => b.X).ToArray();
                    for (int j = 0; j < 4; j++) Assert.IsTrue(positions[j].Right <= positions[j + 1].X + .1f, "physical previews do not overlap");
                    scroll.ScrollTo(scroll.ScrollOffset.X + 10, 0, animate: true);
                    ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
                    var moving = Enumerable.Range(0, 5).Select(j => UITest.BoundsOf(Card(j))).OrderBy(b => b.X).ToArray();
                    for (int j = 0; j < 4; j++) Assert.IsTrue(moving[j].Right <= moving[j + 1].X + .1f, "intermediate frame has no overlap");
                    float[] widths = moving.Select(b => b.Width).ToArray();
                    Assert.IsTrue(widths.Any(w => w > 54.1f && w < 149.9f), "motion-enabled intermediate frame interpolates widths");
                    ui.AdvanceTime(TimeSpan.FromSeconds(2));
                }
            }
            AppTheme.ReducesMotion = true;
            Assert.IsTrue(ui.Focus(Card(1)));
            Assert.IsTrue(ui.Press(direction == LayoutDirection.LeftToRight ? Fuju.Key.ArrowRight : Fuju.Key.ArrowLeft));
            ui.RunUntilIdle();
            var reducedMotionBounds = UITest.BoundsOf(Card(2));
            Assert.AreEqual(scroll.Bounds.X + scroll.Bounds.Width / 2,
                reducedMotionBounds.X + reducedMotionBounds.Width / 2, 1.1f, "reduced motion jumps directly to next Hero anchor");
            Node focused = Card(2);
            ui.Window.Resize(new Fuju.Size(220, 130), 1);
            ui.RunUntilIdle();
            var resized = UITest.BoundsOf(focused);
            Assert.AreEqual(scroll.Bounds.X + scroll.Bounds.Width / 2, resized.X + resized.Width / 2, 1.1f,
                "mounted Hero keeps focused focal card centered after resize");
        }
    }

    [TestMethod]
    public void HeroKeepsPositiveAnchorStrideWhenPreviewsCollapseAndDoesNotScrollSingleItem()
    {
        Node[] three = Enumerable.Range(0, 3).Select(i => Stack(Text($"Tiny Hero {i}")).Height(50)).ToArray();
        using (var ui = UITest.Mount(() => Column(MaterialUI.HeroCarousel(
            three, itemWidth: 150, compactWidth: 40, itemSpacing: 20).Width(30)), new Size(40, 80)))
        {
            var scroll = (Fuju.ScrollViewNode)ui.Find<Node>(node => node is Fuju.ScrollViewNode)!;
            Node last = ui.FindAccessible(SemanticRole.Group, "Carousel item 3 of 3").Node!;
            Assert.IsTrue(ui.Focus(last));
            ui.RunUntilIdle();
            var bounds = UITest.BoundsOf(last);
            Assert.AreEqual(scroll.Bounds.X + scroll.Bounds.Width / 2, bounds.X + bounds.Width / 2, 1.1f);
            Assert.IsGreaterThan(0, scroll.MaxScrollOffset.X, "collapsed previews use a positive focal stride");
        }
        using var single = UITest.Mount(() => Column(MaterialUI.HeroCarousel(
            [Stack(Text("Only Hero")).Height(50)], itemWidth: 150, compactWidth: 40, itemSpacing: 20).Width(30)),
            new Size(40, 80));
        var oneScroll = (Fuju.ScrollViewNode)single.Find<Node>(node => node is Fuju.ScrollViewNode)!;
        Assert.AreEqual(0, oneScroll.MaxScrollOffset.X, 0.1f, "a single focal card has no phantom terminal scroll");
    }
}

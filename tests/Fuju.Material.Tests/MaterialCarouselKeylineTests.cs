using Fuju;
using Fuju.Accessibility;
using Fuju.Platform;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>The keyline carousels against carousel/Keylines.kt, Arrangement.kt, Strategy.kt and Carousel.kt.</summary>
[TestClass]
public sealed class MaterialCarouselKeylineTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    private static Node[] Items(int count) =>
        Enumerable.Range(0, count).Select(i => (Node)Stack(Text($"Item {i + 1}")).Height(100)).ToArray();

    /// <summary>The mask of an item: its cell, in the carousel's own coordinates.</summary>
    private static Rect Mask(Node carousel, Node item)
    {
        Rect origin = UITest.BoundsOf(carousel);
        Rect mask = UITest.BoundsOf(item.Parent!);
        return new Rect(mask.X - origin.X, mask.Y - origin.Y, mask.Width, mask.Height);
    }

    private static ScrollViewNode ScrollOf(UITest ui) => (ScrollViewNode)ui.Find<Node>(node => node is ScrollViewNode)!;

    [TestMethod]
    public void MultiBrowseFitsTwoLargeItemsAndASmallOneAndMeasuresEveryItemAtTheLargeSize()
    {
        // Source: Keylines.kt multiBrowseKeylineList and Arrangement.fit for 412 wide, 186 preferred: three large
        // items cost 83, two with a medium 122, two with a small 0, so the last wins: 186 + 186 + 40.
        Node[] items = Items(6);
        Node carousel = MaterialUI.MultiBrowseCarousel(items, preferredItemWidth: 186).Width(412);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));

        Rect first = Mask(carousel, items[0]);
        Rect second = Mask(carousel, items[1]);
        Rect third = Mask(carousel, items[2]);
        Assert.AreEqual(0, first.X, .1f);
        Assert.AreEqual(186, first.Width, .1f);
        Assert.AreEqual(186, second.X, .1f, "the default spacing is zero");
        Assert.AreEqual(186, second.Width, .1f);
        Assert.AreEqual(372, third.X, .1f);
        Assert.AreEqual(40, third.Width, .1f, "186 / 3 is clamped to the small item's 40 to 56 and shrunk to fit");
        // Source: Carousel.kt Modifier.carouselItem: an item beyond the last keyline has the anchor's 10.
        Assert.AreEqual(10, Mask(carousel, items[3]).Width, .1f);
        Assert.IsTrue(Mask(carousel, items[3]).X >= 412 - .1f, "the anchor is outside the container");

        foreach (Node item in items)
        {
            Assert.AreEqual(186, UITest.BoundsOf(item).Width, .1f, "every item is measured at the large size");
        }

        // The small item shows the middle of its content.
        Assert.AreEqual(UITest.BoundsOf(items[2].Parent!).X - 73, UITest.BoundsOf(items[2]).X, .1f);
    }

    [TestMethod]
    public void MultiBrowseMasksTileTheContainerWhileItScrollsAndTheLastItemRestsAtTheEnd()
    {
        Node[] items = Items(6);
        Node carousel = MaterialUI.MultiBrowseCarousel(items, preferredItemWidth: 186,
            fling: MaterialCarouselFling.None).Width(412);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);
        Assert.AreEqual((6 * 186) - 412, scroll.MaxScrollOffset.X, .1f,
            "the items scroll as if each kept the large size");

        foreach (float offset in new[] { 50f, 93f, 186f, 300f, 512f, 650f, 704f })
        {
            scroll.ScrollTo(offset, 0);
            ui.RunUntilIdle();
            float edge = float.NaN;
            float covered = 0;
            for (int i = 0; i < items.Length; i++)
            {
                Rect mask = Mask(carousel, items[i]);
                Assert.AreEqual(186, UITest.BoundsOf(items[i]).Width, .1f, $"item {i} is not measured again at {offset}");
                if (mask.Right <= .05f || mask.X >= 412 - .05f)
                {
                    continue;
                }

                if (!float.IsNaN(edge))
                {
                    Assert.AreEqual(edge, mask.X, .6f, $"item {i} starts where the one before ends at {offset}");
                }

                edge = mask.Right;
                covered += MathF.Min(mask.Right, 412) - MathF.Max(mask.X, 0);
            }

            Assert.AreEqual(412, covered, 1.5f, $"the masks fill the container at {offset}");
        }

        Rect last = Mask(carousel, items[5]);
        Assert.AreEqual(412, last.Right, .1f, "the last item rests against the end");
        Assert.AreEqual(186, last.Width, .1f, "and is whole there");
        Assert.AreEqual(40, Mask(carousel, items[3]).Width, .1f, "the small item is on the leading side at the end");
    }

    [TestMethod]
    public void CenteredHeroPutsOneLargeItemBetweenTwoSmallOnesAndAlignsTheEndsToTheEdges()
    {
        // Source: Keylines.kt heroKeylineList for 400 wide and five items: two small items shrunk to 40 around
        // one large item of 320.
        Node[] items = Items(5);
        Node carousel = MaterialUI.HeroCarousel(items, fling: MaterialCarouselFling.None).Width(400);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);

        // Source: Strategy.kt getStartKeylineSteps: at the start the large item moves to the edge.
        Rect first = Mask(carousel, items[0]);
        Assert.AreEqual(0, first.X, .1f, "the first item has no empty band before it");
        Assert.AreEqual(320, first.Width, .1f);
        Assert.AreEqual(40, Mask(carousel, items[1]).Width, .1f);
        Assert.AreEqual(40, Mask(carousel, items[2]).Width, .1f);
        Assert.AreEqual(400, Mask(carousel, items[2]).Right, .1f);

        // Source: KeylineSnapPosition.kt getSnapPositionOffset: the second item rests 40 from the start.
        scroll.ScrollTo(280, 0);
        ui.RunUntilIdle();
        Assert.AreEqual(40, Mask(carousel, items[0]).Width, .1f);
        Assert.AreEqual(40, Mask(carousel, items[1]).X, .1f, "the large item is centred");
        Assert.AreEqual(320, Mask(carousel, items[1]).Width, .1f);
        Assert.AreEqual(360, Mask(carousel, items[2]).X, .1f);

        scroll.ScrollTo(float.MaxValue, 0);
        ui.RunUntilIdle();
        Assert.AreEqual(1200, scroll.ScrollOffset.X, .1f);
        Rect last = Mask(carousel, items[4]);
        Assert.AreEqual(400, last.Right, .1f, "the last item has no empty band after it");
        Assert.AreEqual(320, last.Width, .1f);
    }

    [TestMethod]
    public void HeroWithFewerThanThreeItemsStartsAtTheLeadingEdge()
    {
        // Source: Keylines.kt heroKeylineList: fewer than three items cannot be centred.
        Node[] items = Items(2);
        Node carousel = MaterialUI.HeroCarousel(items).Width(400);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        Assert.AreEqual(0, Mask(carousel, items[0]).X, .1f);
        Assert.AreEqual(360, Mask(carousel, items[0]).Width, .1f, "one small item, shrunk to 40, is left of 400");
        Assert.AreEqual(360, Mask(carousel, items[1]).X, .1f);
        Assert.AreEqual(40, Mask(carousel, items[1]).Width, .1f);
    }

    [TestMethod]
    public void UncontainedShowsWholeItemsThenACutOffOneAndScrollsFreely()
    {
        // Source: Keylines.kt uncontainedKeylineList for 400 wide and 150 items: two whole items leave 100, and
        // the cut-off item is 0.85 of the large size.
        Node[] items = Items(6);
        Node carousel = MaterialUI.UncontainedCarousel(items, itemWidth: 150).Width(400);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);
        Assert.AreEqual(150, Mask(carousel, items[0]).Width, .1f);
        Assert.AreEqual(150, Mask(carousel, items[1]).X, .1f);
        Rect cut = Mask(carousel, items[2]);
        Assert.AreEqual(300, cut.X, .1f);
        Assert.AreEqual(127.5f, cut.Width, .6f);
        Assert.AreEqual(150, UITest.BoundsOf(items[2]).Width, .1f);

        // Source: Carousel.kt, HorizontalUncontainedCarousel: noSnapFlingBehavior.
        Point pointer = new(scroll.Bounds.X + 12, scroll.Bounds.Y + 12);
        ui.Window.Scroll(new ScrollEvent(pointer, 37, 0) { IsPrecise = true, Phase = ScrollPhase.Began });
        ui.Window.Scroll(new ScrollEvent(pointer, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(37, scroll.ScrollOffset.X, .1f, "an uncontained carousel stays where it is left");
    }

    [TestMethod]
    public void ContentPaddingInsetsTheFirstItemAtTheStartAndTheLastAtTheEnd()
    {
        // Source: Strategy.kt createShiftedKeylineListForContentPadding.
        Node[] items = Items(6);
        Node carousel = MaterialUI.MultiBrowseCarousel(items, preferredItemWidth: 186,
            contentPadding: new Insets(16, 4, 24, 8), fling: MaterialCarouselFling.None).Width(412);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 180));
        ScrollViewNode scroll = ScrollOf(ui);
        Assert.AreEqual(16, Mask(carousel, items[0]).X, .1f);
        Assert.AreEqual(4, Mask(carousel, items[0]).Y, .1f, "the padding across the axis is around the items");
        Assert.AreEqual(112, UITest.BoundsOf(carousel).Height, .1f);
        scroll.ScrollTo(float.MaxValue, 0);
        ui.RunUntilIdle();
        Assert.AreEqual(412 - 24, Mask(carousel, items[5]).Right, .1f);
    }

    [TestMethod]
    public void RightToLeftMirrorsTheKeylines()
    {
        Node[] items = Items(6);
        Node carousel = MaterialUI.MultiBrowseCarousel(items, preferredItemWidth: 186).Width(412)
            .Direction(LayoutDirection.RightToLeft);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        Assert.AreEqual(412, Mask(carousel, items[0]).Right, .1f);
        Assert.AreEqual(186, Mask(carousel, items[0]).Width, .1f);
        Assert.AreEqual(0, Mask(carousel, items[2]).X, .1f);
        Assert.AreEqual(40, Mask(carousel, items[2]).Width, .1f);
    }

    [TestMethod]
    public void AClickOnASmallItemsMaskReachesThatItem()
    {
        int clicked = -1;
        Node[] items = Enumerable.Range(0, 6).Select(i =>
            (Node)Stack(Text($"Item {i + 1}")).Height(100).Clickable(() => clicked = i)).ToArray();
        Node carousel = MaterialUI.MultiBrowseCarousel(items, preferredItemWidth: 186).Width(412);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        Rect origin = UITest.BoundsOf(carousel);
        ui.Window.Click(new Point(origin.X + 392, origin.Y + 50));
        ui.RunUntilIdle();
        Assert.AreEqual(2, clicked, "the mask is the item's hit area");
        ui.Window.Click(new Point(origin.X + 360, origin.Y + 50));
        ui.RunUntilIdle();
        Assert.AreEqual(1, clicked);
    }

    [TestMethod]
    public void ADragShortOfHalfAnItemReturnsAndTheSettlingIsTheSourcesSpring()
    {
        Node[] items = Items(6);
        Node carousel = MaterialUI.MultiBrowseCarousel(items, preferredItemWidth: 186).Width(412);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);
        Point pointer = new(scroll.Bounds.X + 12, scroll.Bounds.Y + 12);
        ui.Window.Scroll(new ScrollEvent(pointer, 40, 0) { IsPrecise = true, Phase = ScrollPhase.Began });
        ui.Window.Scroll(new ScrollEvent(pointer, 40, 0) { IsPrecise = true, Phase = ScrollPhase.Changed });
        ui.Window.Scroll(new ScrollEvent(pointer, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
        Assert.AreEqual(80, scroll.ScrollOffset.X, .1f);

        // Ours: the end of scrolling is 120 ms without movement.
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Assert.AreEqual(80, scroll.ScrollOffset.X, .1f, "the carousel waits for the scroll to end");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(40));
        float started = scroll.ScrollOffset.X;
        // Source: CarouselDefaults.singleAdvanceFlingBehavior: spring(stiffness = 400) with damping ratio 1, so
        // 100 ms on the distance left is e^-2 * (1 + 2) = 0.406 of what it was.
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        float later = scroll.ScrollOffset.X;
        Assert.IsTrue(started is > 40 and <= 80, $"the settling has begun from 80, at {started}");
        Assert.AreEqual(.406f, later / started, .08f, $"{started} to {later} in 100 ms");
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.AreEqual(0, scroll.ScrollOffset.X, .05f, "80 of 186 is short of half an item: the first item returns");
    }

    [TestMethod]
    public void ADragPastHalfAnItemAdvancesToTheNextItem()
    {
        Node[] items = Items(6);
        Node carousel = MaterialUI.MultiBrowseCarousel(items, preferredItemWidth: 186).Width(412);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);
        Point pointer = new(scroll.Bounds.X + 12, scroll.Bounds.Y + 12);
        ui.Window.Scroll(new ScrollEvent(pointer, 60, 0) { IsPrecise = true, Phase = ScrollPhase.Began });
        ui.Window.Scroll(new ScrollEvent(pointer, 60, 0) { IsPrecise = true, Phase = ScrollPhase.Changed });
        ui.Window.Scroll(new ScrollEvent(pointer, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.AreEqual(186, scroll.ScrollOffset.X, .05f);
        Assert.AreEqual(0, Mask(carousel, items[1]).X, .1f);
    }

    [TestMethod]
    public void HoldingACardDoesNotSettleItWhileTheFingerIsStillDown()
    {
        Node carousel = MaterialUI.MultiBrowseCarousel(Items(6), preferredItemWidth: 186).Width(412);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);
        Point p = UITest.CenterOf(scroll);
        ui.Window.TouchDown(p);
        ui.Window.TouchMove(p.Offset(-80, 0));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(620));
        Assert.AreEqual(80f, scroll.ScrollOffset.X, .1f, "only the wheel uses an idle timer");
        ui.Window.TouchUp(p.Offset(-80, 0));
        ui.RunAnimations();
        Assert.AreEqual(0f, scroll.ScrollOffset.X, .1f);
        Assert.IsFalse(ui.Window.FramePending);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void SingleAdvanceMeasuresTheFlickInReadingOrderEvenWithReducedMotion(bool mirrored)
    {
        AppTheme.ReducesMotion = true;
        Node carousel = MaterialUI.MultiBrowseCarousel(Items(6), preferredItemWidth: 186).Width(412)
            .Direction(mirrored ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);
        Point p = UITest.CenterOf(scroll);
        int forward = mirrored ? 1 : -1;
        void Flick(int dx, int ms, bool cancel = false)
        {
            var end = p.Offset(dx * forward, 0);
            ui.Window.TouchDown(p);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(ms));
            ui.Window.TouchMove(end);
            if (cancel)
                ui.Window.TouchCancel(end);
            else
                ui.Window.TouchUp(end);
            ui.RunAnimations();
        }

        Flick(30, 100);
        Assert.AreEqual(0f, scroll.ScrollOffset.X, .1f, "300 pixels per second is below the fling threshold");
        Flick(32, 16, cancel: true);
        Assert.AreEqual(0f, scroll.ScrollOffset.X, .1f, "cancellation cannot advance from a flick");
        Flick(32, 16);
        Assert.AreEqual(186f, scroll.ScrollOffset.X, .1f, "a fast release advances one page");
        Flick(-20, 50);
        Assert.AreEqual(0f, scroll.ScrollOffset.X, .1f, "400 pixels per second counts as a fling");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ASnapStartsAtTheReleaseSpeedAndStopsAtItsItem(bool mirrored)
    {
        // Source: SnapFlingBehavior.kt, performFling and animateWithTarget: the snap spring takes the velocity the
        // release (or the approach) left, and coerceToTarget stops it at the item.
        Node carousel = MaterialUI.MultiBrowseCarousel(Items(6), preferredItemWidth: 186).Width(412)
            .Direction(mirrored ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);
        Point p = UITest.CenterOf(scroll);
        int forward = mirrored ? 1 : -1;

        (float first, float furthest) Release(bool flick)
        {
            scroll.ScrollTo(0, 0);
            ui.RunAnimations();
            ui.Window.TouchDown(p);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            ui.Window.TouchMove(p.Offset(10 * forward, 0));
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            ui.Window.TouchMove(p.Offset(100 * forward, 0));
            ui.AdvanceTime(TimeSpan.FromMilliseconds(flick ? 16 : 350));
            ui.Window.TouchUp(p.Offset(100 * forward, 0));
            float released = scroll.ScrollOffset.X;
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            float first = scroll.ScrollOffset.X - released;
            float furthest = scroll.ScrollOffset.X;
            for (int i = 0; i < 60; i++)
            {
                ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
                furthest = MathF.Max(furthest, scroll.ScrollOffset.X);
            }
            Assert.AreEqual(186f, scroll.ScrollOffset.X, .1f);
            return (first, furthest);
        }

        (float atRest, _) = Release(flick: false);
        (float flicked, float furthest) = Release(flick: true);
        Assert.IsGreaterThan(atRest * 2, flicked, $"a flick carries its speed into the snap ({flicked} px against {atRest} px)");
        Assert.IsLessThanOrEqualTo(186.05f, furthest, "and the snap stops at the item");
    }

    [TestMethod]
    public void ALongFlingCoastsAcrossWholePagesAndSnapsTheLastOne()
    {
        Node carousel = MaterialUI.MultiBrowseCarousel(Items(12), preferredItemWidth: 186,
            fling: MaterialCarouselFling.MultiBrowse).Width(412);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);
        Point p = UITest.CenterOf(scroll);
        ui.Window.TouchDown(p);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.Window.TouchMove(p.Offset(-40, 0));
        ui.Window.TouchUp(p.Offset(-40, 0));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(96));
        Assert.IsTrue(scroll.ScrollOffset.X is > 40 and < 930, "the approach takes time");
        ui.RunAnimations();
        // Source: FlingCalculator.kt and PagerSnapLayoutInfoProvider.kt. At 2500 dp/s the
        // projected 953.7 dp spans five pages of 186 dp. Approach four, then snap forward.
        Assert.AreEqual(930f, scroll.ScrollOffset.X, .1f);
        Assert.IsFalse(ui.Window.FramePending);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void TheLastSnapOfALongFlingCarriesOnAtTheApproachsSpeed(bool mirrored)
    {
        // Source: SnapFlingBehavior.kt, performFling: animateWithTarget takes the approach's animation state, velocity
        // and all, so the content does not slow down where the approach hands over to the snap.
        Node carousel = MaterialUI.MultiBrowseCarousel(Items(12), preferredItemWidth: 186,
            fling: MaterialCarouselFling.MultiBrowse).Width(412)
            .Direction(mirrored ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);
        Point p = UITest.CenterOf(scroll);
        int forward = mirrored ? 1 : -1;
        ui.Window.TouchDown(p);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.Window.TouchMove(p.Offset(40 * forward, 0));
        ui.Window.TouchUp(p.Offset(40 * forward, 0));
        var offsets = new List<float> { scroll.ScrollOffset.X };
        for (int i = 0; i < 60; i++)
        {
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            offsets.Add(scroll.ScrollOffset.X);
        }
        // The approach coasts four pages from where the drag let go, 40 + 4 × 186, then snaps to the fifth.
        int handover = offsets.FindIndex(x => x >= 783.95f);
        Assert.IsGreaterThan(2, handover);
        float before = offsets[handover - 1] - offsets[handover - 2];
        float after = offsets[handover + 1] - offsets[handover];
        Assert.IsGreaterThan(before * .75f, after, $"the snap goes on at the approach's speed ({after} px a frame after {before})");
        Assert.AreEqual(930f, offsets[^1], .1f);
    }

    [TestMethod]
    public void AFlingAdvancesOneItemAndItsMomentumIsNotApplied()
    {
        Node[] items = Items(6);
        Node carousel = MaterialUI.MultiBrowseCarousel(items, preferredItemWidth: 186).Width(412);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);
        Point pointer = new(scroll.Bounds.X + 12, scroll.Bounds.Y + 12);
        ui.Window.Scroll(new ScrollEvent(pointer, 20, 0) { IsPrecise = true, Phase = ScrollPhase.Began });
        ui.Window.Scroll(new ScrollEvent(pointer, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
        // The system's momentum after the fingers lift: a fling. A list would run on by 900.
        for (int i = 0; i < 9; i++)
        {
            ui.Window.Scroll(new ScrollEvent(pointer, 100, 0)
            {
                IsPrecise = true, IsMomentum = true, Phase = i == 0 ? ScrollPhase.Began : ScrollPhase.Changed,
            });
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            Assert.IsTrue(scroll.ScrollOffset.X <= 186.05f, $"the momentum does not carry the carousel: {scroll.ScrollOffset.X}");
        }

        ui.Window.Scroll(new ScrollEvent(pointer, 0, 0) { IsPrecise = true, IsMomentum = true, Phase = ScrollPhase.Ended });
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.AreEqual(186, scroll.ScrollOffset.X, .05f, "a fling short of half an item still advances, by one item");

        // A fling back returns to the first item.
        ui.Window.Scroll(new ScrollEvent(pointer, -10, 0) { IsPrecise = true, Phase = ScrollPhase.Began });
        ui.Window.Scroll(new ScrollEvent(pointer, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
        ui.Window.Scroll(new ScrollEvent(pointer, -100, 0) { IsPrecise = true, IsMomentum = true, Phase = ScrollPhase.Began });
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.AreEqual(0, scroll.ScrollOffset.X, .05f);
    }

    [TestMethod]
    public void MultiBrowseFlingLetsTheMomentumRunAndThenSettlesOnAnItem()
    {
        Node[] items = Items(6);
        Node carousel = MaterialUI.MultiBrowseCarousel(items, preferredItemWidth: 186,
            fling: MaterialCarouselFling.MultiBrowse).Width(412);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);
        Point pointer = new(scroll.Bounds.X + 12, scroll.Bounds.Y + 12);
        ui.Window.Scroll(new ScrollEvent(pointer, 20, 0) { IsPrecise = true, Phase = ScrollPhase.Began });
        ui.Window.Scroll(new ScrollEvent(pointer, 0, 0) { IsPrecise = true, Phase = ScrollPhase.Ended });
        for (int i = 0; i < 4; i++)
        {
            ui.Window.Scroll(new ScrollEvent(pointer, 100, 0)
            {
                IsPrecise = true, IsMomentum = true, Phase = i == 0 ? ScrollPhase.Began : ScrollPhase.Changed,
            });
        }

        Assert.AreEqual(420, scroll.ScrollOffset.X, .1f, "the momentum moves the carousel");
        ui.Window.Scroll(new ScrollEvent(pointer, 0, 0) { IsPrecise = true, IsMomentum = true, Phase = ScrollPhase.Ended });
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.AreEqual(372, scroll.ScrollOffset.X, .05f, "420 is 0.26 of an item past the third: it settles there");
    }

    [TestMethod]
    public void TheWheelSettlesOnAnItemAndTheArrowKeysMoveOneItem()
    {
        AppTheme.ReducesMotion = true;
        Node[] items = Items(5);
        Node carousel = MaterialUI.HeroCarousel(items, accessibleName: "Hero").Width(400);
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);
        ui.Scroll(scroll, 200, 0);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
        Assert.AreEqual(280, scroll.ScrollOffset.X, .05f, "200 is past half of 320: the second item is centred");

        Node second = ui.FindAccessible(SemanticRole.Group, "Hero item 2 of 5").Node!;
        Assert.IsTrue(ui.Focus(second));
        Assert.IsTrue(ui.Press(Key.ArrowRight));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Group, "Hero item 3 of 5").Node!.IsFocused);
        Assert.AreEqual(600, scroll.ScrollOffset.X, .05f);
        for (int i = 0; i < 3; i++)
        {
            ui.Press(Key.ArrowRight);
        }

        ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
        Assert.AreEqual(1200, scroll.ScrollOffset.X, .05f, "the last item rests at the end");
    }

    [TestMethod]
    public void TheRestingItemStaysAtRestWhenTheCarouselIsResized()
    {
        AppTheme.ReducesMotion = true;
        Signal<float> width = new(400);
        Node[] items = Items(5);
        Node carousel = MaterialUI.HeroCarousel(items, accessibleName: "Hero").Width(() => width.Value);
        using var ui = UITest.Mount(() => Column(carousel), new Size(700, 160));
        ScrollViewNode scroll = ScrollOf(ui);
        Assert.IsTrue(ui.Focus(ui.FindAccessible(SemanticRole.Group, "Hero item 1 of 5").Node!));
        ui.Press(Key.ArrowRight);
        ui.Press(Key.ArrowRight);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
        Assert.AreEqual(600, scroll.ScrollOffset.X, .05f);
        width.Value = 600;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
        // 600 wide: the small items are still shrunk to 40 and the large item is 520; the third rests 40 from the start.
        Assert.AreEqual((2 * 520) - 40, scroll.ScrollOffset.X, .1f);
        Assert.AreEqual(40, Mask(carousel, items[2]).X, .1f);
        Assert.AreEqual(520, Mask(carousel, items[2]).Width, .1f);
    }

    [TestMethod]
    public void ValidatesItsArguments()
    {
        Node[] one = [Stack(Text("one"))];
        Assert.Throws<ArgumentException>(() => MaterialUI.MultiBrowseCarousel([], 100));
        Assert.Throws<ArgumentOutOfRangeException>(() => MaterialUI.MultiBrowseCarousel(one, float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => MaterialUI.MultiBrowseCarousel(one, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => MaterialUI.MultiBrowseCarousel(one, 100, itemSpacing: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MaterialUI.MultiBrowseCarousel(one, 100, minSmallItemWidth: 60, maxSmallItemWidth: 50));
        Assert.Throws<ArgumentOutOfRangeException>(() => MaterialUI.HeroCarousel(one, preferredItemWidth: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => MaterialUI.UncontainedCarousel(one, 100, itemCornerRadius: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MaterialUI.HeroCarousel(one, contentPadding: new Insets(-1, 0, 0, 0)));
    }
}

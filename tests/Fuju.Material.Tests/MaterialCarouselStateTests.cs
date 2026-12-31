using Fuju;
using Fuju.Accessibility;
using Fuju.Platform;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>The carousel's state against carousel/CarouselState.kt and its user scrolling against Carousel.kt.</summary>
[TestClass]
public sealed class MaterialCarouselStateTests
{
    /// <summary>A container that asks for its child's size under another width first, as a dialog hugging its content does.</summary>
    private sealed class TrialLayout : Layout
    {
        private readonly float _width;

        public TrialLayout(Node content, float width)
        {
            _width = width;
            AddChild(content);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            children[0].MeasureTrial(new Constraints(0, _width, 0, float.PositiveInfinity));
            Size size = children[0].Measure(constraints);
            children[0].Place(0, 0);
            return size;
        }
    }

    [TestMethod]
    [DataRow(true, 400f)]
    [DataRow(false, 400f)]
    [DataRow(false, 700f)]
    [DataRow(false, float.PositiveInfinity)]
    public void ACarouselMeasuredOnTrialStillStartsAtItsStatesItem(bool snaps, float trialWidth)
    {
        MaterialCarouselState state = new(currentItem: 4);
        using var ui = UITest.Mount(() => new TrialLayout(snaps
            ? MaterialUI.MultiBrowseCarousel(Items(10), 186, state: state)
            : MaterialUI.UncontainedCarousel(Items(10), itemWidth: 186, state: state), trialWidth), new Size(400, 200));
        ui.RunUntilIdle();
        Assert.AreEqual(4, state.CurrentItem);
        Assert.IsGreaterThan(700f, ui.Find<ScrollViewNode>().ScrollOffset.X, "four items in");
    }

    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    private static Node[] Items(int count) =>
        Enumerable.Range(0, count).Select(i => (Node)Stack(Text($"Item {i + 1}")).Height(100)).ToArray();

    private static ScrollViewNode ScrollOf(UITest ui) => (ScrollViewNode)ui.Find<Node>(node => node is ScrollViewNode)!;

    // A hero carousel 400 wide over five items rests its items at 0, 280, 600, 920 and 1200.
    private static Node Hero(MaterialCarouselState state, Func<bool>? userScrollEnabled = null) =>
        MaterialUI.HeroCarousel(Items(5), accessibleName: "Hero", state: state, userScrollEnabled: userScrollEnabled)
            .Width(400);

    [TestMethod]
    public void TheStateStartsOnItsItemAndJumpsAndAnimatesToAnother()
    {
        MaterialCarouselState state = new(currentItem: 2);
        Assert.AreEqual(0, state.ItemCount, "a state not yet shown has no items");
        state.ScrollToItem(2);
        using var ui = UITest.Mount(() => Column(Hero(state)), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);
        Assert.AreEqual(600, scroll.ScrollOffset.X, .05f, "the carousel starts on the state's item");
        Assert.AreEqual(2, state.CurrentItem);
        Assert.AreEqual(5, state.ItemCount);

        state.ScrollToItem(4);
        Assert.AreEqual(1200, scroll.ScrollOffset.X, .05f, "a jump is at once");
        Assert.AreEqual(4, state.CurrentItem);
        state.ScrollToItem(40);
        Assert.AreEqual(1200, scroll.ScrollOffset.X, .05f, "an item past the last is the last");

        Task<bool> moved = state.AnimateScrollToItem(3);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        float early = scroll.ScrollOffset.X;
        Assert.IsTrue(early is < 1200 and > 920, $"the scroll is animated, at {early}");
        Assert.IsFalse(moved.IsCompleted);
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.AreEqual(920, scroll.ScrollOffset.X, .05f);
        Assert.IsTrue(moved.IsCompletedSuccessfully && moved.Result, "the task reports reaching the item");
        Assert.AreEqual(3, state.CurrentItem);
    }

    [TestMethod]
    public void AnAnimatedScrollEndsFalseWhenSomethingElseStopsIt()
    {
        MaterialCarouselState state = new();
        Signal<bool> shown = new(true);
        using var ui = UITest.Mount(() => Column(Show(() => shown.Value, () => Hero(state))), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);

        Task<bool> first = state.AnimateScrollToItem(2);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Task<bool> second = state.AnimateScrollToItem(1);
        Assert.IsTrue(first.IsCompleted && !first.Result, "another scroll replaces the first");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Point pointer = UITest.CenterOf(scroll);
        ui.Window.TouchDown(pointer);
        ui.Window.TouchMove(pointer.Offset(-40, 0));
        Assert.IsTrue(second.IsCompleted && !second.Result, "a finger catches the carousel");
        ui.Window.TouchUp(pointer.Offset(-40, 0));
        ui.AdvanceTime(TimeSpan.FromSeconds(2));

        Task<bool> third = state.AnimateScrollToItem(4);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        shown.Value = false;
        ui.RunUntilIdle();
        Assert.IsTrue(third.IsCompleted && !third.Result, "the carousel is gone");
    }

    [TestMethod]
    public void AWheelStopsAnAnimatedScrollOnACarouselThatDoesNotSnap()
    {
        MaterialCarouselState state = new();
        using var ui = UITest.Mount(() => Column(MaterialUI.UncontainedCarousel(Items(8), itemWidth: 150,
            accessibleName: "Free", state: state).Width(400)), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);
        Task<bool> moved = state.AnimateScrollToItem(6);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        float caught = scroll.ScrollOffset.X;
        Assert.IsTrue(caught > 0, $"the scroll is under way, at {caught}");
        ui.Scroll(scroll, -20, 0);
        Assert.IsTrue(moved.IsCompleted && !moved.Result, "the wheel takes over and the task reports it");
        float after = scroll.ScrollOffset.X;
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.AreEqual(after, scroll.ScrollOffset.X, .05f, "the animation no longer moves the carousel");
    }

    [TestMethod]
    public void AScrollStartedWhenAnotherEndsIsNotLost()
    {
        MaterialCarouselState state = new();
        using var ui = UITest.Mount(() => Column(Hero(state)), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);
        Task<bool> first = state.AnimateScrollToItem(4);
        Task<bool>? chained = null;
        async Task AfterFirst()
        {
            await first;
            chained = state.AnimateScrollToItem(1);
        }
        // As in an application's handlers: the continuation resumes on the window's thread, and the scroll that
        // replaces the first is started there too.
        var handlers = new Scope(null, scroll);
        Task after = handlers.Run(AfterFirst);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Task<bool> second = handlers.Run(() => state.AnimateScrollToItem(3));
        ui.RunUntilIdle();
        Assert.IsTrue(after.IsCompleted, "the continuation ran");
        Assert.IsTrue(second.IsCompleted && !second.Result, "the scroll started after it replaces it");
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.IsTrue(chained!.IsCompleted && chained.Result, "the chained scroll is not lost");
        Assert.AreEqual(280, scroll.ScrollOffset.X, .05f);
    }

    [TestMethod]
    public void TheCurrentItemFollowsAScrollBeforeItSettles()
    {
        MaterialCarouselState state = new();
        using var ui = UITest.Mount(() => Column(Hero(state)), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);
        ui.Scroll(scroll, 200, 0);
        Assert.AreEqual(200, scroll.ScrollOffset.X, .05f, "the carousel has not settled yet");
        Assert.AreEqual(1, state.CurrentItem, "200 is nearer the second item's 280 than the first's 0");
    }

    [TestMethod]
    public void AStateGivenToACarouselBeforeItIsShownTakesEffectWhenItIs()
    {
        AppTheme.ReducesMotion = true;
        MaterialCarouselState state = new();
        Node carousel = Hero(state);
        state.ScrollToItem(3);
        Assert.AreEqual(3, state.CurrentItem);
        Assert.IsTrue(state.AnimateScrollToItem(1).Result, "before it is shown, an animated scroll is a jump");
        using var ui = UITest.Mount(() => Column(carousel), new Size(500, 160));
        Assert.AreEqual(280, ScrollOf(ui).ScrollOffset.X, .05f);
        Assert.AreEqual(1, state.CurrentItem);
    }

    [TestMethod]
    public void WithoutUserScrollingOnlyTheStateAndTheFocusMoveTheCarousel()
    {
        AppTheme.ReducesMotion = true;
        Signal<bool> enabled = new(false);
        MaterialCarouselState state = new();
        using var ui = UITest.Mount(() => Column(Hero(state, () => enabled.Value)), new Size(500, 160));
        ScrollViewNode scroll = ScrollOf(ui);

        ui.Scroll(scroll, 200, 0);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
        Assert.AreEqual(0, scroll.ScrollOffset.X, .05f, "the wheel does not scroll it");

        Assert.IsTrue(ui.Focus(ui.FindAccessible(SemanticRole.Group, "Hero item 1 of 5").Node!));
        ui.Press(Key.ArrowRight);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
        Assert.AreEqual(280, scroll.ScrollOffset.X, .05f, "the focus still brings its item into view");

        state.ScrollToItem(3);
        Assert.AreEqual(920, scroll.ScrollOffset.X, .05f, "the state still moves it");

        enabled.Value = false;
        enabled.Value = true;
        ui.RunUntilIdle();
        ui.Scroll(scroll, 200, 0);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
        Assert.AreEqual(1200, scroll.ScrollOffset.X, .05f, "scrolling is allowed again");
    }
}

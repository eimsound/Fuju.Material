using Fuju.Accessibility;
using Fuju.Platform;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialPullToRefreshTests
{
    [TestInitialize]
    public void Setup() => AppTheme.ReducesMotion = true;

    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    [TestMethod]
    public void ADownwardPullAtTheStartRefreshesExactlyOnceAndOnlyOnReleasePastTheThreshold()
    {
        // Source: PullToRefresh.kt, DragMultiplier, PositionalThreshold and onRelease's strict >.
        int requests = 0;
        var busy = new Signal<bool>(false);
        var list = ScrollView(Stack().Height(1200));
        var box = MaterialUI.PullToRefreshBox(() => busy.Value, () => { requests++; busy.Value = true; }, list);
        using var ui = UITest.Mount(() => box, new Size(320, 600));
        Assert.AreEqual(80, box.Threshold);
        Assert.AreEqual(0, box.State.DistanceFraction);

        ui.Window.TouchDown(new Point(100, 20));
        ui.Window.TouchMove(new Point(100, 100));
        Assert.AreEqual(.5f, box.State.DistanceFraction, .0001f);
        ui.Window.TouchMove(new Point(100, 180));
        Assert.AreEqual(1, box.State.DistanceFraction, .0001f);
        ui.Window.TouchUp(new Point(100, 180));
        ui.RunUntilIdle();
        Assert.AreEqual(0, requests, "reaching 80 is not past it");
        Assert.AreEqual(0, box.State.DistanceFraction);

        ui.Window.TouchDown(new Point(100, 20));
        ui.Window.TouchMove(new Point(100, 181));
        ui.RunUntilIdle();
        Assert.AreEqual(0, requests, "the finger is still down");
        ui.Window.TouchUp(new Point(100, 181));
        ui.RunUntilIdle();
        Assert.AreEqual(1, requests);
        Assert.IsTrue(box.State.IsRefreshing);
        Assert.AreEqual(1, box.State.DistanceFraction);

        ui.Window.TouchDown(new Point(80, 10));
        ui.Window.TouchMove(new Point(80, 300));
        ui.Window.TouchUp(new Point(80, 300));
        ui.RunUntilIdle();
        Assert.AreEqual(1, requests, "a refresh is already running");
        Assert.AreEqual(0, list.ScrollOffset.Y);
        busy.Value = false;
        ui.RunUntilIdle();
        Assert.IsFalse(box.State.IsRefreshing);
        Assert.AreEqual(0, box.State.DistanceFraction);
        Assert.IsFalse(ui.Window.FramePending);
    }

    [TestMethod]
    public void ResistanceLimitsOvershootAndReversalAndCancellationWithdrawTheRequest()
    {
        // Source: PullToRefresh.kt, calculateVerticalOffset. Twice the threshold adds 3/4, three
        // times or more adds one. Pulling back consumes the accumulated distance first.
        int requests = 0;
        var box = MaterialUI.PullToRefreshBox(() => false, () => requests++, ScrollView(Stack().Height(900)),
            threshold: 40);
        using var ui = UITest.Mount(() => box, new Size(320, 600));
        ui.Window.TouchDown(new Point(100, 20));
        ui.Window.TouchMove(new Point(100, 180));
        Assert.AreEqual(1.75f, box.State.DistanceFraction, .0001f);
        ui.Window.TouchMove(new Point(100, 380));
        Assert.AreEqual(2, box.State.DistanceFraction, .0001f);
        ui.Window.TouchMove(new Point(100, 60));
        Assert.AreEqual(.5f, box.State.DistanceFraction, .0001f);
        ui.Window.TouchUp(new Point(100, 60));
        ui.RunUntilIdle();
        Assert.AreEqual(0, box.State.DistanceFraction);
        ui.Window.TouchDown(new Point(100, 40));
        ui.Window.TouchMove(new Point(100, 250));
        ui.Window.TouchCancel(new Point(100, 250));
        ui.RunUntilIdle();
        Assert.AreEqual(0, requests);
        Assert.AreEqual(0, box.State.DistanceFraction);
    }

    [TestMethod]
    public void OnePullCanReachTheTopAndRefreshOrReverseIntoTheList()
    {
        int requests = 0;
        var list = ScrollView(Stack().Height(1000));
        var box = MaterialUI.PullToRefreshBox(() => false, () => requests++, list);
        var page = ScrollView(Column(box.Height(340), Stack().Height(700)).AlignItems(Align.Stretch));
        using var ui = UITest.Mount(() => page, new Size(320, 400));
        page.ScrollTo(0, 40);
        list.ScrollTo(0, 60);
        ui.RunUntilIdle();

        ui.Window.TouchDown(new Point(80, 30));
        ui.Window.TouchMove(new Point(80, 70));
        ui.Window.TouchMove(new Point(80, 170));
        Assert.AreEqual(0f, list.ScrollOffset.Y);
        Assert.AreEqual(.5f, box.State.DistanceFraction, .001f, "only the 80 pixels left after scrolling count");
        Assert.AreEqual(40f, page.ScrollOffset.Y);
        ui.Window.TouchMove(new Point(80, 130));
        Assert.AreEqual(.25f, box.State.DistanceFraction, .001f);
        Assert.AreEqual(0f, list.ScrollOffset.Y, "a reversal hides the indicator before the list moves");
        ui.Window.TouchMove(new Point(80, 65));
        Assert.AreEqual(0f, box.State.DistanceFraction);
        Assert.AreEqual(25f, list.ScrollOffset.Y);
        ui.Window.TouchMove(new Point(80, 255));
        Assert.IsGreaterThan(1f, box.State.DistanceFraction);
        Assert.AreEqual(0, requests);
        ui.Window.TouchUp(new Point(80, 255));
        ui.RunUntilIdle();
        Assert.AreEqual(1, requests);
        Assert.AreEqual(40f, page.ScrollOffset.Y, "the outer page did not also take the pull");
    }

    [TestMethod]
    public void ACancelledPenPullAndAListFlingThroughTheTopLeaveNoRefreshPending()
    {
        AppTheme.ReducesMotion = false;
        int requests = 0;
        var list = ScrollView(Stack().Height(1000));
        var box = MaterialUI.PullToRefreshBox(() => false, () => requests++, list);
        using var ui = UITest.Mount(() => box, new Size(320, 400));
        list.ScrollTo(0, 40);
        ui.RunUntilIdle();
        void Pen(PointerEventKind kind, float y) =>
            ui.Window.Pointer(new PointerEvent(kind, new Point(80, y), kind == PointerEventKind.Move ? PointerButton.None : PointerButton.Primary)
                { PointerType = PointerType.Pen, PointerId = 5 });

        Pen(PointerEventKind.Down, 40);
        Pen(PointerEventKind.Move, 80);
        Pen(PointerEventKind.Move, 270);
        Assert.IsGreaterThan(1f, box.State.DistanceFraction);
        Pen(PointerEventKind.Cancel, 270);
        ui.RunAnimations();
        Assert.AreEqual(0, requests);
        Assert.AreEqual(0f, box.State.DistanceFraction);

        list.ScrollTo(0, 120);
        ui.RunUntilIdle();
        ui.Swipe(list, 0, 80, steps: 3);
        Assert.IsGreaterThan(0f, list.ScrollOffset.Y, "the finger lifted before reaching the top");
        ui.RunAnimations();
        Assert.AreEqual(0f, list.ScrollOffset.Y);
        Assert.AreEqual(0f, box.State.DistanceFraction, "only a direct drag can pull the indicator");
        Assert.AreEqual(0, requests);
    }

    [TestMethod]
    public void ASwipeRowListAndRefreshBoxEachTakeOnlyTheirOwnDrag()
    {
        var swipe = new MaterialSwipeToDismissBoxState();
        var row = MaterialUI.SwipeToDismissBox(swipe, Stack().Height(140));
        var list = ScrollView(Column(row, Stack().Height(800)).AlignItems(Align.Stretch));
        int requests = 0;
        var box = MaterialUI.PullToRefreshBox(() => false, () => requests++, list);
        using var ui = UITest.Mount(() => box, new Size(320, 400));

        ui.Window.TouchDown(new Point(80, 90));
        ui.Window.TouchMove(new Point(80, 30));
        ui.Window.TouchUp(new Point(80, 30));
        ui.RunUntilIdle();
        Assert.AreEqual(60, list.ScrollOffset.Y, .1f);
        ui.Window.TouchDown(new Point(80, 30));
        ui.Window.TouchMove(new Point(80, 60));
        ui.Window.TouchUp(new Point(80, 60));
        ui.RunUntilIdle();
        Assert.AreEqual(30, list.ScrollOffset.Y, .1f);
        Assert.AreEqual(0, box.State.DistanceFraction);

        list.ScrollTo(0, 0);
        ui.RunUntilIdle();
        ui.Window.TouchDown(new Point(80, 30));
        ui.Window.TouchMove(new Point(80, 210));
        Assert.IsGreaterThan(1, box.State.DistanceFraction);
        ui.Window.TouchUp(new Point(80, 210));
        ui.RunUntilIdle();
        Assert.AreEqual(1, requests);
        Assert.AreEqual(0, box.State.DistanceFraction, "the caller did not start a refresh");
        Assert.AreEqual(MaterialSwipeToDismissBoxValue.Settled, swipe.SettledValue);

        ui.Window.TouchDown(new Point(20, 50));
        ui.Window.TouchMove(new Point(240, 52));
        ui.Window.TouchUp(new Point(240, 52));
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialSwipeToDismissBoxValue.StartToEnd, swipe.SettledValue);
        Assert.AreEqual(1, requests);
    }

    [TestMethod]
    public void DisabledGesturesStillAllowScrollingAndAnExternalRefresh()
    {
        int requests = 0;
        var busy = new Signal<bool>(false);
        var list = ScrollView(Stack().Height(960));
        var box = MaterialUI.PullToRefreshBox(() => busy.Value, () => requests++, list, enabled: false);
        using var ui = UITest.Mount(() => box, new Size(320, 400));
        ui.Window.TouchDown(new Point(60, 20));
        ui.Window.TouchMove(new Point(60, 230));
        ui.Window.TouchUp(new Point(60, 230));
        ui.Scroll(list, 0, 80);
        Assert.IsGreaterThan(0, list.ScrollOffset.Y);
        Assert.AreEqual(0, requests);
        Assert.AreEqual(0, box.State.DistanceFraction);
        busy.Value = true;
        ui.RunUntilIdle();
        Assert.AreEqual(1, box.State.DistanceFraction);
        Assert.AreEqual(0, requests);
    }

    [TestMethod]
    [DataRow(false, 40f)]
    [DataRow(true, 48f)]
    public void OnlyOneLocalisedIndicatorIsVisibleAndItsBottomTracksThePull(bool expressive, float side)
    {
        // Source: PullToRefreshDefaults.IndicatorBox, Indicator and LoadingIndicator.
        var busy = new Signal<bool>(false);
        int clicks = 0;
        var page = Stack().Clickable(() => clicks++);
        var box = MaterialUI.PullToRefreshBox(() => busy.Value, () => busy.Value = true, page,
            indicator: expressive ? MaterialPullToRefreshDefaults.LoadingIndicator : null);
        using var ui = UITest.Mount(() => box.Theme(MaterialTheme.Light), new Size(280, 320));
        ui.Platform.Locale = new UiLocale("en", "en-US");
        ui.RunUntilIdle();
        Assert.AreEqual(0, Count());
        box.State.SnapTo(.75f);
        ui.RunUntilIdle();

        Assert.AreEqual(1, Count());
        var indicator = ui.FindAccessible(SemanticRole.ProgressIndicator, "Loading");
        Assert.AreEqual(.75, indicator.Number, .001);
        Rect bounds = UITest.BoundsOf(indicator.Node!);
        Assert.AreEqual(new Size(side, side), bounds.Size);
        Assert.AreEqual(140, bounds.X + side / 2, .1f);
        Assert.AreEqual(60, bounds.Bottom, .1f);
        Assert.AreEqual(new Rect(0, 0, 280, 320), UITest.BoundsOf(page));

        ui.Platform.Locale = new UiLocale("zh-Hans", "zh-CN");
        box.State.SnapTo(1.75f);
        ui.RunUntilIdle();
        Assert.AreEqual(1, ui.FindAccessible(SemanticRole.ProgressIndicator, "正在加载").Number, .001);
        busy.Value = true;
        ui.RunUntilIdle();
        Assert.AreEqual(1, Count());
        var refreshing = ui.FindAccessible(SemanticRole.ProgressIndicator, "正在加载");
        Assert.IsTrue(double.IsNaN(refreshing.Number));
        Assert.AreEqual(80, UITest.BoundsOf(refreshing.Node!).Bottom, .1f);

        var center = UITest.CenterOf(refreshing.Node!);
        ui.Window.Down(center);
        ui.Window.Up(center);
        ui.RunUntilIdle();
        Assert.AreEqual(1, clicks, "the indicator never intercepts a click on the page");
        busy.Value = false;
        ui.RunUntilIdle();
        Assert.AreEqual(0, Count());

        int Count() => ui.Accessibility.DescendantsAndSelf().Count(n => n.Role == SemanticRole.ProgressIndicator);
    }

    [TestMethod]
    public void AnExternalRefreshReversesTheSpringWithoutRebuildingTheContent()
    {
        AppTheme.ReducesMotion = false;
        var busy = new Signal<bool>(true);
        var state = new MaterialPullToRefreshState();
        var content = ScrollView(Stack().Height(1000));
        int builds = 0;
        var box = MaterialUI.PullToRefreshBox(() => busy.Value, () => Assert.Fail("no pull"), content, state,
            indicator: _ => { builds++; return Stack().Width(32).Height(24).TestId("custom-indicator"); },
            threshold: 50, maxDistance: 92);
        using var ui = UITest.Mount(() => box, new Size(320, 380));
        Assert.AreSame(state, box.State);
        Assert.AreSame(content, box.Content);
        Assert.AreEqual(1, state.DistanceFraction);
        Assert.IsFalse(state.IsAnimating);
        Assert.AreEqual(92, UITest.BoundsOf(ui.FindByTestId("custom-indicator")).Bottom, .1f);
        content.ScrollTo(0, 60);
        busy.Value = false;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(40));
        float before = state.DistanceFraction;
        Assert.IsTrue(state.IsAnimating && before is > 0 and < 1);
        busy.Value = true;
        ui.RunUntilIdle();
        Assert.AreEqual(before, state.DistanceFraction, .001f);
        ui.RunAnimations();
        Assert.AreEqual(1, state.DistanceFraction);
        Assert.AreEqual(1, builds);
        Assert.AreEqual(60, content.ScrollOffset.Y);
        busy.Value = false;
        ui.RunAnimations();
        Assert.AreEqual(0, state.DistanceFraction);
        Assert.IsFalse(state.IsAnimating);
        Assert.IsFalse(ui.Window.FramePending);
    }

    [TestMethod]
    public void AConditionalPageKeepsItsIndicatorEvenWhenTheContentIsEmpty()
    {
        var visible = new Signal<bool>(false);
        var box = MaterialUI.PullToRefreshBox(() => true, static () => { },
            Show(() => visible.Value, () => Text("Hello")));
        using var ui = UITest.Mount(() => box, new Size(300, 240));
        visible.Value = true;
        ui.RunUntilIdle();
        Assert.AreEqual("Hello", ui.FindByText("Hello").Content);
        visible.Value = false;
        ui.RunUntilIdle();
        Assert.AreEqual(80, UITest.BoundsOf(ui.FindAccessible(SemanticRole.ProgressIndicator, "Loading").Node!).Bottom, .1f);
    }

    [TestMethod]
    public void AnInterruptedPullAndALaterMountHaveIndependentClocks()
    {
        AppTheme.ReducesMotion = false;
        var state = new MaterialPullToRefreshState();
        var shown = new Signal<bool>(true);
        var busy = new Signal<bool>(false);
        int requests = 0;
        using var ui = UITest.Mount(() => Stack(Show(() => shown.Value, () =>
            MaterialUI.PullToRefreshBox(() => busy.Value, () => requests++, ScrollView(Stack().Height(980)), state)))
            .AlignItems(Align.Stretch), new Size(300, 380));
        ui.Window.TouchDown(new Point(30, 40));
        ui.Window.TouchMove(new Point(30, 270));
        Assert.IsGreaterThan(1, state.DistanceFraction);
        shown.Value = false;
        ui.RunUntilIdle();
        ui.Window.TouchUp(new Point(30, 270));
        Assert.AreEqual(0, requests);
        Assert.IsFalse(state.IsAnimating);
        Assert.AreEqual(0, state.DistanceFraction);

        busy.Value = true;
        shown.Value = true;
        ui.RunUntilIdle();
        Assert.IsTrue(state.IsRefreshing);
        Assert.AreEqual(1, state.DistanceFraction);
        busy.Value = false;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.IsTrue(state.IsAnimating);
        shown.Value = false;
        ui.RunUntilIdle();
        Assert.IsFalse(state.IsAnimating);
        Assert.AreEqual(0, state.DistanceFraction);
        Assert.IsFalse(ui.Window.FramePending);
    }

    [TestMethod]
    public void AnExternalRefreshEndsTheCurrentPullButLeavesTheNextGestureAvailable()
    {
        int requests = 0;
        var busy = new Signal<bool>(false);
        var box = MaterialUI.PullToRefreshBox(() => busy.Value, () => requests++, ScrollView(Stack().Height(800)));
        using var ui = UITest.Mount(() => box, new Size(320, 380));
        ui.Window.TouchDown(new Point(80, 40));
        ui.Window.TouchMove(new Point(80, 240));
        busy.Value = true;
        ui.RunUntilIdle();
        Assert.AreEqual(1, box.State.DistanceFraction);
        busy.Value = false;
        ui.RunUntilIdle();
        ui.Window.TouchMove(new Point(80, 420));
        ui.Window.TouchUp(new Point(80, 420));
        ui.RunUntilIdle();
        Assert.AreEqual(0, requests);
        Assert.AreEqual(0, box.State.DistanceFraction);
        ui.Window.Down(new Point(60, 40));
        ui.Window.Move(new Point(60, 220));
        ui.Window.Up(new Point(60, 220));
        ui.RunUntilIdle();
        Assert.AreEqual(1, requests, "a new mouse drag works");
    }

    [TestMethod]
    public void AMousePullChecksTheScrolledPaneUnderThePressInsideTheBox()
    {
        int requests = 0;
        var list = ScrollView(Stack().Height(1000)).Height(160);
        var box = MaterialUI.PullToRefreshBox(() => false, () => requests++,
            Column(list, Stack().Grow()).AlignItems(Align.Stretch)).Height(400);
        var page = ScrollView(Column(box, Stack().Height(700)).AlignItems(Align.Stretch));
        using var ui = UITest.Mount(() => page, new Size(320, 400));
        page.ScrollTo(0, 40);
        list.ScrollTo(0, 60);
        ui.RunUntilIdle();

        // The first move already leaves the list. Use the press, not the new pointer position.
        void Pull()
        {
            ui.Window.Down(new Point(80, 30));
            ui.Window.Move(new Point(80, 240));
            ui.Window.Up(new Point(80, 240));
            ui.RunUntilIdle();
        }

        Pull();
        Assert.AreEqual(0, requests, "the wrapped list is away from its start");
        Assert.AreEqual(60f, list.ScrollOffset.Y);
        list.ScrollTo(0, 0);
        ui.RunUntilIdle();
        Pull();
        Assert.AreEqual(1, requests, "the scrolled page outside the box must not block a refresh");
        Assert.AreEqual(40f, page.ScrollOffset.Y);
    }

    [TestMethod]
    public void TheIndicatorCanBeDrivenIndependentlyOfTheRefreshHandler()
    {
        var state = new MaterialPullToRefreshState();
        state.SnapTo(1.25f);
        Assert.AreEqual(1.25f, state.DistanceFraction);
        state.AnimateToHidden();
        Assert.AreEqual(0, state.DistanceFraction);
        int requests = 0;
        using var ui = UITest.Mount(() => MaterialUI.PullToRefreshBox(() => false, () => requests++, Stack(), state),
            new Size(300, 320));
        state.AnimateToThreshold();
        ui.RunUntilIdle();
        Assert.AreEqual(1, state.DistanceFraction);
        Assert.IsFalse(state.IsRefreshing);
        Assert.IsFalse(state.IsAnimating);
        state.AnimateToHidden();
        ui.RunUntilIdle();
        Assert.AreEqual(0, state.DistanceFraction);
        Assert.AreEqual(0, requests);
    }

    [TestMethod]
    [DataRow(-1f)]
    [DataRow(float.NaN)]
    [DataRow(float.PositiveInfinity)]
    public void InvalidDistancesNeverReachTheLayout(float value)
    {
        var state = new MaterialPullToRefreshState();
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => state.SnapTo(value));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            MaterialUI.PullToRefreshBox(() => false, static () => { }, Stack(), threshold: value));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            MaterialUI.PullToRefreshBox(() => false, static () => { }, Stack(), maxDistance: value));
        Assert.AreEqual(0, state.DistanceFraction);
    }

    [TestMethod]
    public void AZeroThresholdCannotTurnATapIntoARefresh()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            MaterialUI.PullToRefreshBox(() => false, static () => { }, Stack(), threshold: 0));
    }
}

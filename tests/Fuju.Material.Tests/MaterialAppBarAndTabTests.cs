using Fuju.Theming;
using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialAppBarAndTabTests
{
    [TestMethod]
    public void StandardAppBarsUseTheHeadlineRolesAndCollapseToOneSmallTitle()
    {
        foreach (bool large in new[] { false, true })
        {
            var behavior = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
            int calls = 0;
            Node Title() => Text("Archive").TestId("copy-" + ++calls);
            Node bar = large
                ? MaterialUI.LargeAppBar(Title, scrollBehavior: behavior)
                : MaterialUI.MediumAppBar(Title, scrollBehavior: behavior);
            var list = behavior.Bind(ScrollView(Stack().Height(700)));
            using var ui = UITest.Mount(() => Column(bar, list.Height(136)).AlignItems(Align.Stretch), new Size(320, 320));
            float height = large ? 152 : 112;
            Assert.AreEqual(height, UITest.BoundsOf(bar).Height);
            Assert.AreEqual(64 - height, behavior.HeightOffsetLimit);
            Node expanded = ui.FindByTestId("copy-1");
            Node compact = ui.FindByTestId("copy-2");
            Assert.AreEqual(large ? 36 : 32, UITest.BoundsOf(expanded).Height, .1f);
            Assert.AreEqual(28, UITest.BoundsOf(compact).Height, .1f);
            Assert.AreEqual("Archive", ui.FindAccessible(SemanticRole.Label).Value);
            Assert.AreSame(expanded, ui.FindAccessible(SemanticRole.Label).Node);
            ui.Scroll(list, 0, height);
            Assert.AreEqual(64, UITest.BoundsOf(bar).Height);
            Assert.AreSame(compact, ui.FindAccessible(SemanticRole.Label).Node);
            Assert.AreEqual(2, calls, "scrolling must reuse the two title nodes");
        }
    }

    [TestMethod]
    public void CustomAppBarAlignsBothRowsAndKeepsTheCompactTitleClearOfActions()
    {
        foreach (LayoutDirection direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
        foreach (Align alignment in new[] { Align.Center, Align.End })
        {
            var behavior = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
            Node expanded = Text("Saved"), compact = Text("List"), subtitle = Text("12 books");
            Node actions = Stack().Width(68).Height(48);
            Node bar = MaterialUI.TwoRowsAppBar(expanded, compact, actions: actions, subtitle: subtitle,
                compactSubtitle: Text("Today"), titleAlignment: alignment, collapsedHeight: 72, expandedHeight: 168,
                scrollBehavior: behavior);
            var list = behavior.Bind(ScrollView(Stack().Height(700)));
            using var ui = UITest.Mount(() => Column(bar, list.Height(136)).AlignItems(Align.Stretch).Direction(direction),
                new Size(340, 340));
            Assert.AreEqual(168, UITest.BoundsOf(bar).Height);
            Assert.AreEqual(-96, behavior.HeightOffsetLimit);
            Assert.AreEqual(UITest.BoundsOf(bar).Bottom, UITest.BoundsOf(subtitle).Bottom, .1f);
            bool rtl = direction == LayoutDirection.RightToLeft;
            float Position(Rect rect) => alignment == Align.Center ? rect.X + (rect.Width / 2) : rtl ? rect.X : rect.Right;
            Assert.AreEqual(alignment == Align.Center ? 170 : rtl ? 8 : 332, Position(UITest.BoundsOf(expanded)), .5f);
            Assert.AreEqual(Position(UITest.BoundsOf(expanded)), Position(UITest.BoundsOf(subtitle)), .5f);
            ui.Scroll(list, 0, 96);
            Assert.AreEqual(72, UITest.BoundsOf(bar).Height);
            Assert.AreEqual(alignment == Align.Center ? 170 : rtl ? 76 : 264, Position(UITest.BoundsOf(compact)), .5f);
        }
    }

    [TestMethod]
    public void AppBarVariantsExposeNamedSlotsAndStayWithinNarrowLayout()
    {
        var behavior = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
        using UITest ui = UITest.Mount(() => Column(
                MaterialUI.SmallAppBar(Text("Inbox"), Text("Navigation"), Text("Actions"), Text("Inline search")),
                MaterialUI.MediumFlexibleAppBar(Text("Library"), subtitle: Text("Your collection"), scrollBehavior: behavior, accessibleName: "Medium bar"),
                MaterialUI.LargeFlexibleAppBar(Text("Explore"), subtitle: Text("Browse topics"), accessibleName: "Large bar"),
                MaterialUI.SearchAppBar(Text("Search field")))
            .Width(280), new Size(300, 520));
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Toolbar, "App bar"));
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Toolbar, "Search app bar"));
        Assert.IsNotNull(ui.FindByText("Inline search"));
        Assert.AreEqual(152f, UITest.BoundsOf(ui.FindAccessible(SemanticRole.Toolbar, "Large bar").Node!).Height);
        Assert.IsLessThanOrEqualTo(300f, UITest.BoundsOf(ui.FindByText("Explore")).Right);
    }

    [TestMethod]
    public void TabsSelectByPointerAndArrowKeysAndExposeTabSemanticsInRtl()
    {
        Signal<int> selected = new(0);
        using UITest ui = UITest.Mount(() => MaterialUI.TabRow(() => selected.Value, value => selected.Value = value,
                [new MaterialTab("Overview"), new MaterialTab("Details"), new MaterialTab("Disabled", IsEnabled: false)],
                MaterialTabKind.Secondary, MaterialTabLayout.Fixed)
            .Direction(LayoutDirection.RightToLeft).Width(190).Theme(MaterialTheme.Light), new Size(210, 100));
        Node overview = ui.FindAccessible(SemanticRole.Tab, "Overview").Node!;
        Assert.IsTrue(ui.Focus(overview));
        Assert.IsTrue(ui.Press(Key.ArrowLeft));
        Assert.AreEqual(1, selected.Value);
        ui.AdvanceTime(TimeSpan.FromSeconds(1));
        Rect details = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Tab, "Details").Node!);
        Rect rtlIndicator = UITest.BoundsOf(ui.FindByTestId("material-tab-indicator"));
        Assert.AreEqual(details.X + (details.Width - rtlIndicator.Width) / 2, rtlIndicator.X, 0.1f,
            "the shared indicator follows the selected tab's RTL geometry");
        Assert.IsTrue(ui.Press(Key.ArrowRight));
        Assert.AreEqual(0, selected.Value, "arrow navigation skips disabled tabs and wraps");
        Node detailsTab = ui.FindAccessible(SemanticRole.Tab, "Details").Node!;
        ui.Click(detailsTab);
        Assert.AreEqual(1, selected.Value, "pointer activation selects a tab");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Disabled").IsDisabled);
        Assert.IsTrue(overview.IsRightToLeft);
        Rect listBounds = UITest.BoundsOf(ui.FindAccessible(SemanticRole.TabList, "Tabs").Node!);
        Assert.IsTrue(UITest.BoundsOf(overview).Right <= listBounds.Right);
    }

    [TestMethod]
    public void ScrollableTabsStayClippedAtNarrowWidths()
    {
        int selected = 0;
        using UITest ui = UITest.Mount(() => MaterialUI.TabRow(() => selected, value => selected = value,
                [new MaterialTab("One"), new MaterialTab("Two"), new MaterialTab("A much longer third tab"), new MaterialTab("Four")],
                MaterialTabKind.Primary, MaterialTabLayout.Scrollable)
            .Width(150), new Size(170, 80));
        Node last = ui.FindAccessible(SemanticRole.Tab, "Four").Node!;
        Assert.IsTrue(UITest.BoundsOf(last).Right > 150, "later tabs occupy scrollable content beyond the viewport");
        Node list = ui.FindAccessible(SemanticRole.TabList, "Tabs").Node!;
        Assert.IsTrue(list.Parent is Fuju.ScrollViewNode viewport && UITest.BoundsOf(viewport).Right <= 170,
            "the viewport remains clipped to the narrow host");
    }

    [TestMethod]
    public void OnlyAScrollOfTheTabRowStopsItsWayToTheSelectedTab()
    {
        float Offset(float deltaX, float deltaY)
        {
            var selected = new Signal<int>(0);
            var page = ScrollView(Column(MaterialUI.TabRow(() => selected.Value, value => selected.Value = value,
                Enumerable.Range(0, 12).Select(i => new MaterialTab("Section " + i)).ToArray(),
                MaterialTabKind.Primary, MaterialTabLayout.Scrollable), Stack().Height(900)).AlignItems(Align.Stretch));
            using UITest ui = UITest.Mount(() => page, new Size(300, 400));
            ui.RunAnimations();
            ui.Host.Clock.ReducesMotion = false;
            var row = (ScrollViewNode)ui.FindAccessible(SemanticRole.TabList, "Tabs").Node!.Parent!;
            selected.Value = 8;
            for (int i = 0; i < 4; i++)
                ui.Window.Frame(TimeSpan.FromMilliseconds(16));
            Assert.IsGreaterThan(0f, row.ScrollOffset.X, "the row is on its way");
            ui.Window.Scroll(new ScrollEvent(UITest.CenterOf(row), deltaX, deltaY) { IsPrecise = true });
            ui.RunAnimations();
            Assert.AreEqual(deltaY, page.ScrollOffset.Y, 0.1f);
            return row.ScrollOffset.X;
        }

        float centred = Offset(0, 0);
        Assert.AreEqual(centred, Offset(3, 8), 0.5f, "the page's scroll leaves the row going to the tab");
        Assert.IsLessThan(centred - 20, Offset(5, 0), "the row's own scroll takes it over");
    }

    private static (Node Bar, ScrollViewNode Scroll) BarOverList(UITest? _, Func<MaterialAppBarScrollBehavior, Node> bar,
        MaterialAppBarScrollBehavior behavior, out Func<Node> build)
    {
        Node barNode = null!;
        ScrollViewNode scroll = null!;
        Node[] lines = Enumerable.Range(0, 40).Select(i => Text("Scrollable content " + i)).ToArray();
        barNode = bar(behavior);
        scroll = behavior.Bind(ScrollView(Column(lines), ScrollAxes.Vertical));
        build = () => Column(barNode, scroll.Grow()).AlignItems(Align.Stretch);
        return (barNode, scroll);
    }

    [TestMethod]
    public void AnExitUntilCollapsedBarCollapsesBeforeTheContentScrollsAndExpandsOnlyAtItsStart()
    {
        var behavior = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
        (Node bar, ScrollViewNode scroll) = BarOverList(null,
            b => MaterialUI.MediumFlexibleAppBar(Text("Library"), scrollBehavior: b), behavior, out Func<Node> build);
        using UITest ui = UITest.Mount(build, new Size(360, 360));
        Assert.AreEqual(112f, UITest.BoundsOf(bar).Height);
        Assert.AreEqual(-48f, behavior.HeightOffsetLimit, "the limit is the lower row's height");

        ui.Scroll(scroll, 0, 30);
        Assert.AreEqual(-30f, behavior.HeightOffset, 0.01f, "the bar takes the scroll first");
        Assert.AreEqual(0f, scroll.ScrollOffset.Y, "and consumes it: the content has not moved");
        Assert.AreEqual(82f, UITest.BoundsOf(bar).Height, 0.5f);

        ui.Scroll(scroll, 0, 30);
        Assert.AreEqual(1f, behavior.CollapsedFraction, "the bar stops at its limit");
        Assert.AreEqual(0f, scroll.ScrollOffset.Y, "a scroll the bar moved by is consumed whole, as onPreScroll does");
        Assert.AreEqual(MaterialAppBarTokens.SmallHeight, UITest.BoundsOf(bar).Height);

        ui.Scroll(scroll, 0, 100);
        Assert.AreEqual(100f, scroll.ScrollOffset.Y, 0.01f, "a collapsed bar leaves the scroll to the content");

        ui.Scroll(scroll, 0, -60);
        Assert.AreEqual(40f, scroll.ScrollOffset.Y, 0.01f);
        Assert.AreEqual(1f, behavior.CollapsedFraction, "scrolling back does not expand the bar while content is above it");

        ui.Scroll(scroll, 0, -60);
        Assert.AreEqual(0f, scroll.ScrollOffset.Y, 0.01f);
        Assert.AreEqual(-28f, behavior.HeightOffset, 0.01f, "the 20 pixels the content could not take expand the bar");
        ui.AdvanceTime(TimeSpan.FromSeconds(1));
        Assert.AreEqual(-48f, behavior.HeightOffset, 0.01f, "and the partial bar settles to the nearer end after the pause");
        ui.Scroll(scroll, 0, -48);
        Assert.AreEqual(0f, behavior.CollapsedFraction, "at the content's start the scroll expands the bar");
        Assert.AreEqual(112f, UITest.BoundsOf(bar).Height);
    }

    [TestMethod]
    public void ADragCollapsesTheHeaderFirstAndReturnsWhatTheListLeavesAtTheTop()
    {
        var behavior = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
        (Node bar, ScrollViewNode scroll) = BarOverList(null,
            b => MaterialUI.MediumFlexibleAppBar(Text("Library"), scrollBehavior: b), behavior, out Func<Node> build);
        using UITest ui = UITest.Mount(build, new Size(360, 360));
        ui.Window.TouchDown(new Point(120, 270));
        ui.Window.TouchMove(new Point(120, 246));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
        Assert.AreEqual(88f, UITest.BoundsOf(bar).Height, .5f, "holding the drag cannot trigger the wheel settle timer");
        Assert.AreEqual(0f, scroll.ScrollOffset.Y);
        ui.Window.TouchMove(new Point(120, 222));
        ui.Window.TouchMove(new Point(120, 152));
        Assert.AreEqual(-48f, behavior.HeightOffset);
        Assert.AreEqual(70f, scroll.ScrollOffset.Y);
        ui.Window.TouchMove(new Point(120, 192));
        Assert.AreEqual(-48f, behavior.HeightOffset);
        ui.Window.TouchMove(new Point(120, 254));
        Assert.AreEqual(0f, scroll.ScrollOffset.Y);
        Assert.AreEqual(-16f, behavior.HeightOffset, "the last 32 pixels of this move expand the header");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(200));
        ui.Window.TouchUp(new Point(120, 254));
        ui.RunAnimations();
        Assert.AreEqual(0f, behavior.HeightOffset);
    }

    [TestMethod]
    public void ABarLeftPartlyCollapsedSettlesToTheNearerEndOnceScrollingStops()
    {
        foreach ((float scrolled, float settled) in new[] { (10f, 0f), (40f, 1f) })
        {
            var behavior = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
            (Node bar, ScrollViewNode scroll) = BarOverList(null,
                b => MaterialUI.MediumFlexibleAppBar(Text("Library"), scrollBehavior: b), behavior, out Func<Node> build);
            using UITest ui = UITest.Mount(build, new Size(360, 360));
            ui.AdvanceTime(TimeSpan.FromSeconds(5));
            ui.Scroll(scroll, 0, scrolled);
            Assert.AreEqual(scrolled / 48f, behavior.CollapsedFraction, 0.01f);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
            Assert.AreEqual(scrolled / 48f, behavior.CollapsedFraction, 0.01f, "it waits for the scrolling to stop");
            ui.AdvanceTime(TimeSpan.FromSeconds(1));
            Assert.AreEqual(settled, behavior.CollapsedFraction, 0.001f,
                $"a bar {scrolled} dp into its 48 settles as settleAppBar does, below or above one half");
            Assert.AreEqual(settled == 0 ? 112f : 64f, UITest.BoundsOf(bar).Height, 0.5f);
        }
    }

    [TestMethod]
    public void EnterAlwaysTakesTheFirstReversedMoveEvenInTheMiddleOfAList()
    {
        var behavior = MaterialAppBarScrollBehavior.EnterAlways();
        (_, ScrollViewNode scroll) = BarOverList(null, b => MaterialUI.SmallAppBar(Text("Inbox"), scrollBehavior: b),
            behavior, out Func<Node> build);
        using var ui = UITest.Mount(build, new Size(360, 360));
        ui.Window.TouchDown(new Point(120, 260));
        ui.Window.TouchMove(new Point(120, 196));
        ui.Window.TouchMove(new Point(120, 146));
        ui.Window.TouchMove(new Point(120, 186));
        Assert.AreEqual(-24f, behavior.HeightOffset);
        Assert.AreEqual(50f, scroll.ScrollOffset.Y, "the content has yet to turn");
        ui.Window.TouchCancel(new Point(120, 186));
        ui.RunAnimations();
        Assert.AreEqual(0f, behavior.HeightOffset);
    }

    [TestMethod]
    public void AContinuousDragReturnsTheVirtualListThenTheTitleThenPullsToRefresh()
    {
        int requests = 0;
        int[] rows = Enumerable.Range(0, 40).ToArray();
        var behavior = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
        ListNode list = behavior.Bind(List(() => rows, static i => i, static _ => Stack().Height(40)));
        var box = MaterialUI.PullToRefreshBox(() => false, () => requests++, list);
        Node bar = MaterialUI.MediumFlexibleAppBar(Text("Inbox"), scrollBehavior: behavior);
        using var ui = UITest.Mount(() => Column(bar, box.Grow()).AlignItems(Align.Stretch), new Size(340, 520));

        ui.Window.TouchDown(new Point(120, 240));
        ui.Window.TouchMove(new Point(120, 192));
        ui.Window.TouchMove(new Point(120, 132));
        ui.RunUntilIdle();
        Assert.AreEqual(-48f, behavior.HeightOffset);
        Assert.AreEqual(-60f, behavior.ContentOffset);
        ui.Window.TouchMove(new Point(120, 152));
        ui.Window.TouchMove(new Point(120, 320));
        ui.RunUntilIdle();
        Assert.AreEqual(0f, list.ScrollOffset.Y);
        Assert.AreEqual(0f, behavior.ContentOffset);
        Assert.AreEqual(0f, behavior.HeightOffset);
        Assert.AreEqual(.5f, box.State.DistanceFraction, .001f, "188 pixels pay back 60 of list and 48 of bar first");
        ui.Window.TouchMove(new Point(120, 408));
        Assert.IsGreaterThan(1f, box.State.DistanceFraction);
        Assert.AreEqual(0, requests);
        ui.Window.TouchUp(new Point(120, 408));
        ui.RunAnimations();
        Assert.AreEqual(1, requests);
        Assert.AreEqual(0f, box.State.DistanceFraction);
        Assert.IsFalse(ui.Window.FramePending);
    }

    [TestMethod]
    public void ReturningToABoundPageKeepsItsOwnNestedOffsetAndCountsEachMoveOnce()
    {
        var behavior = MaterialAppBarScrollBehavior.Pinned();
        var inner = ScrollView(Stack().Height(900)).Height(200);
        var first = behavior.Bind(ScrollView(Column(inner, Stack().Height(600)).AlignItems(Align.Stretch)));
        var second = ScrollView(Stack().Height(700));
        Node bar = MaterialUI.SmallAppBar(Text("Inbox"), scrollBehavior: behavior);
        using var ui = UITest.Mount(() => Column(bar, first.Grow()).AlignItems(Align.Stretch), new Size(320, 400));

        void Scroll()
        {
            ui.Window.TouchDown(new Point(100, 180));
            ui.Window.TouchMove(new Point(100, 150));
            ui.Window.TouchUp(new Point(100, 150));
            ui.RunUntilIdle();
        }

        Scroll();
        Assert.AreEqual(-30f, behavior.ContentOffset);
        behavior.Bind(second);
        Assert.AreEqual(0f, behavior.ContentOffset);
        behavior.Bind(first);
        Assert.AreEqual(-30f, behavior.ContentOffset, "the first page kept its nested offset");
        Scroll();
        Assert.AreEqual(60f, inner.ScrollOffset.Y);
        Assert.AreEqual(-60f, behavior.ContentOffset);
        Scroll();
        Assert.AreEqual(-90f, behavior.ContentOffset, "returning must not install a second observer");
    }

    [TestMethod]
    public void APreviousPagesFlingCannotTakeTheAppBarBack()
    {
        var behavior = MaterialAppBarScrollBehavior.Pinned();
        var first = behavior.Bind(ScrollView(Stack().Height(2000)));
        var second = ScrollView(Stack().Height(1200));
        Node bar = MaterialUI.SmallAppBar(Text("Inbox"), scrollBehavior: behavior);
        using var ui = UITest.Mount(() => Column(bar, Row(first.Grow(), second.Grow()).Grow().AlignItems(Align.Stretch))
            .AlignItems(Align.Stretch), new Size(400, 360));
        ui.Swipe(first, 0, -80, steps: 3);
        float atLift = first.ScrollOffset.Y;
        behavior.Bind(second);
        second.ScrollTo(0, 15);
        ui.RunAnimations();

        Assert.IsGreaterThan(atLift, first.ScrollOffset.Y, "the first pane coasted");
        Assert.AreEqual(-15f, behavior.ContentOffset);
        var point = UITest.CenterOf(first);
        ui.Window.Scroll(new ScrollEvent(point, 0, 32) { IsPrecise = true, IsMomentum = true, Phase = ScrollPhase.Began });
        ui.Window.Scroll(new ScrollEvent(point, 0, 0) { IsPrecise = true, IsMomentum = true, Phase = ScrollPhase.Ended });
        Assert.AreEqual(-15f, behavior.ContentOffset, "old trackpad momentum must not switch the active page either");
        ui.Scroll(first, 0, 20);
        Assert.AreEqual(-first.ScrollOffset.Y, behavior.ContentOffset, "a new user scroll selects the pane again");
    }

    [TestMethod]
    public void SwitchingPagesSettlesAPartialTrackpadScrollWithoutItsEndEvent()
    {
        var behavior = MaterialAppBarScrollBehavior.EnterAlways();
        var first = behavior.Bind(ScrollView(Stack().Height(1000)));
        var second = ScrollView(Stack().Height(1000));
        Node bar = MaterialUI.SmallAppBar(Text("Inbox"), scrollBehavior: behavior);
        using var ui = UITest.Mount(() => Column(bar, first.Grow()).AlignItems(Align.Stretch), new Size(320, 400));
        ui.Window.Scroll(new ScrollEvent(UITest.CenterOf(first), 0, 18) { IsPrecise = true, Phase = ScrollPhase.Began });
        Assert.AreEqual(-18f, behavior.HeightOffset);
        behavior.Bind(second);
        ui.RunAnimations();
        Assert.AreEqual(0f, behavior.HeightOffset);
        Assert.IsFalse(ui.Window.FramePending);
    }

    [TestMethod]
    public void ChangingDirectionUnderACollapsingHeaderAllocatesNothingWhenWarm()
    {
        var behavior = MaterialAppBarScrollBehavior.EnterAlways();
        var list = behavior.Bind(ScrollView(Stack().Height(900)));
        Node bar = MaterialUI.SmallAppBar(Text("Inbox"), scrollBehavior: behavior);
        using var ui = UITest.Mount(() => Column(bar, list.Grow()).AlignItems(Align.Stretch), new Size(320, 400));
        ui.Window.TouchDown(new Point(100, 200));
        ui.Window.TouchMove(new Point(100, 170));
        ui.RunUntilIdle();
        Allocations.AssertNone(8, _ =>
        {
            ui.Window.TouchMove(new Point(100, 160));
            ui.Window.TouchMove(new Point(100, 170));
            ui.RunUntilIdle();
        }, "nested app bar drag");
        Assert.AreEqual(-30f, behavior.HeightOffset);
        ui.Window.TouchCancel(new Point(100, 170));
        ui.RunAnimations();
        Assert.AreEqual(0f, behavior.HeightOffset);
    }

    [TestMethod]
    public void ABarOverShortContentUsesTheSpeedTheListCannotTake()
    {
        var behavior = MaterialAppBarScrollBehavior.EnterAlways();
        var list = behavior.Bind(ScrollView(Stack().Height(30)));
        Node bar = MaterialUI.SmallAppBar(Text("Inbox"), scrollBehavior: behavior);
        using var ui = UITest.Mount(() => Column(bar, list.Grow()).AlignItems(Align.Stretch), new Size(320, 400));
        ui.Window.TouchDown(new Point(100, 190));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.Window.TouchMove(new Point(100, 172));
        ui.Window.TouchUp(new Point(100, 172));
        Assert.AreEqual(-18f, behavior.HeightOffset);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        Assert.IsLessThan(-18f, behavior.HeightOffset, "the bar carries on with the fling before snapping");
        ui.RunAnimations();
        Assert.AreEqual(1f, behavior.CollapsedFraction);
        Assert.AreEqual(0f, list.ScrollOffset.Y);
    }

    [TestMethod]
    public void ReducedMotionKeepsTheFlingDestinationWithoutAnimating()
    {
        var behavior = MaterialAppBarScrollBehavior.EnterAlways();
        var list = behavior.Bind(ScrollView(Stack().Height(30)));
        Node bar = MaterialUI.SmallAppBar(Text("Inbox"), scrollBehavior: behavior);
        using var ui = UITest.Mount(() => Column(bar, list.Grow()).AlignItems(Align.Stretch), new Size(320, 400));
        ui.Host.Clock.ReducesMotion = true;
        var start = new Point(100, 190);
        ui.Window.TouchDown(start);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.Window.TouchMove(start.Offset(0, -18));
        ui.Window.TouchUp(start.Offset(0, -18));
        ui.RunUntilIdle();
        Assert.AreEqual(1f, behavior.CollapsedFraction);
        Assert.IsFalse(ui.Window.FramePending);
    }

    [TestMethod]
    public void AnEnterAlwaysBarLeavesWithTheScrollAndReturnsAsSoonAsItTurns()
    {
        var behavior = MaterialAppBarScrollBehavior.EnterAlways();
        (Node bar, ScrollViewNode scroll) = BarOverList(null,
            b => MaterialUI.SmallAppBar(Text("Inbox"), scrollBehavior: b), behavior, out Func<Node> build);
        using UITest ui = UITest.Mount(build, new Size(360, 360));
        Assert.AreEqual(64f, UITest.BoundsOf(bar).Height);
        Assert.AreEqual(-64f, behavior.HeightOffsetLimit, "a single-row bar leaves by its whole height");

        ui.Scroll(scroll, 0, 64);
        Assert.AreEqual(0f, UITest.BoundsOf(bar).Height, 0.5f, "the bar has left");
        Assert.AreEqual(0f, scroll.ScrollOffset.Y, "and took the scroll that moved it");
        ui.Scroll(scroll, 0, 200);
        Assert.AreEqual(200f, scroll.ScrollOffset.Y, 0.01f);

        ui.Scroll(scroll, 0, -64);
        Assert.AreEqual(64f, UITest.BoundsOf(bar).Height, 0.5f, "it returns on the first scroll back, wherever the content is");
        Assert.AreEqual(200f, scroll.ScrollOffset.Y, 0.01f);
    }

    [TestMethod]
    public void ASearchAppBarCentresItsBarBetweenTheReferenceWidthsWithItsPadding()
    {
        Node? shortBar = null, wideBar = null, narrowBar = null;
        using UITest ui = UITest.Mount(() => Column(
                MaterialUI.SearchAppBar(shortBar = Stack().Height(56), accessibleName: "Short"),
                MaterialUI.SearchAppBar(wideBar = Stack().Width(2000).Height(56).TestId("wide"), accessibleName: "Wide"),
                MaterialUI.SearchAppBar(narrowBar = Stack().Height(56).TestId("narrow"), Stack().Width(48).Height(48),
                    Stack().Width(48).Height(48), "Narrow").Width(300))
            .Width(1000), new Size(1000, 400));
        Rect wide = UITest.BoundsOf(wideBar!);
        Rect wideRow = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Toolbar, "Wide").Node!);
        Assert.AreEqual(64f, wideRow.Height, "a 56 bar with 4 above and below");
        Assert.AreEqual(720f, wide.Width, "SearchBarMaxWidth caps a bar that asks for more");
        // Source: SearchBar.kt, InputField: sizeIn(minWidth = SearchBarMinWidth), and no fillMaxWidth.
        Assert.AreEqual(360f, UITest.BoundsOf(shortBar!).Width, "SearchBarMinWidth holds a bar that asks for less");
        Assert.AreEqual(wideRow.X + ((wideRow.Width - 720f) / 2), wide.X, 0.5f, "centred in the weighted box");
        Assert.AreEqual(4f, wide.Y - wideRow.Y, 0.5f);

        Rect narrow = UITest.BoundsOf(narrowBar!);
        Rect narrowRow = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Toolbar, "Narrow").Node!);
        // 300 less a 48 icon 4 from each end leaves 196, less 8 at each side of the bar.
        Assert.AreEqual(180f, narrow.Width, 0.5f, "the minimum width gives way to the room there is");
        Assert.AreEqual(narrowRow.X + 4 + 48 + 8, narrow.X, 0.5f);
    }

    [TestMethod]
    public void AnEnterAlwaysSearchAppBarLeavesWithTheScrollAndReturnsAsSoonAsItTurns()
    {
        var behavior = MaterialAppBarScrollBehavior.EnterAlways();
        (Node bar, ScrollViewNode scroll) = BarOverList(null,
            b => MaterialUI.SearchAppBar(Stack().Height(56), scrollBehavior: b), behavior, out Func<Node> build);
        using UITest ui = UITest.Mount(build, new Size(400, 360));
        Assert.AreEqual(64f, UITest.BoundsOf(bar).Height);
        Assert.AreEqual(-64f, behavior.HeightOffsetLimit, "searchBarScrollBehaviorModifier: the limit is minus the height");

        ui.Scroll(scroll, 0, 24);
        Assert.AreEqual(40f, UITest.BoundsOf(bar).Height, 0.5f, "the bar is as tall as what has not scrolled away");
        ui.Scroll(scroll, 0, 100);
        Assert.AreEqual(0f, UITest.BoundsOf(bar).Height, 0.5f);
        ui.Scroll(scroll, 0, -64);
        Assert.AreEqual(64f, UITest.BoundsOf(bar).Height, 0.5f);
    }

    [TestMethod]
    public void APinnedBarKeepsItsHeightAndTakesTheScrolledColourOnceContentIsUnderIt()
    {
        var behavior = MaterialAppBarScrollBehavior.Pinned();
        (Node bar, ScrollViewNode scroll) = BarOverList(null,
            b => MaterialUI.SmallAppBar(Text("Inbox"), scrollBehavior: b), behavior, out Func<Node> build);
        using UITest ui = UITest.Mount(() => build().Theme(MaterialTheme.Light), new Size(360, 360));
        ui.RunAnimations();
        Pixel surface = ui.Capture()[300, 32];
        Assert.AreEqual(0f, behavior.OverlappedFraction);

        ui.Scroll(scroll, 0, 20);
        ui.RunAnimations();
        Assert.AreEqual(20f, scroll.ScrollOffset.Y, 0.01f, "a pinned bar consumes nothing");
        Assert.AreEqual(64f, UITest.BoundsOf(bar).Height);
        Assert.IsGreaterThan(0.01f, behavior.OverlappedFraction);
        Pixel scrolled = ui.Capture()[300, 32];
        Assert.AreNotEqual(surface, scrolled, "the container is SurfaceContainer while content is under the bar");

        ui.Scroll(scroll, 0, -20);
        ui.RunAnimations();
        Assert.AreEqual(surface, ui.Capture()[300, 32], "and Surface again at the content's start");
    }

    [TestMethod]
    public void AWheelNotchGlidesTheBarAndAPressOnAnActionStillClicks()
    {
        var behavior = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
        int clicks = 0;
        (Node bar, ScrollViewNode scroll) = BarOverList(null,
            b => MaterialUI.LargeFlexibleAppBar(Text("Explore"),
                actions: MaterialUI.IconButton("More", Glyphs.More, () => clicks++), scrollBehavior: b),
            behavior, out Func<Node> build);
        using UITest ui = UITest.Mount(build, new Size(360, 360));
        ui.Click(ui.FindAccessible(SemanticRole.Button, "More").Node!);
        Assert.AreEqual(1, clicks, "the bar's own drag starts only past its threshold");

        Rect bounds = UITest.BoundsOf(scroll);
        ui.Window.Scroll(new Point(bounds.X + 20, bounds.Y + 20), 0, 120, precise: false);
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        Assert.IsTrue(behavior.CollapsedFraction > 0 && behavior.CollapsedFraction < 1,
            "a notch is not applied in one frame: the bar glides over it");
        ui.AdvanceTime(TimeSpan.FromSeconds(1));
        Assert.AreEqual(1f, behavior.CollapsedFraction);
        Assert.AreEqual(0f, scroll.ScrollOffset.Y, "the notch the bar took is consumed");
    }

    [TestMethod]
    public void TopAppBarSlotsSitWhereTopAppBarLayoutPutsThem()
    {
        Node navigation = Stack().Width(48).Height(48);
        Node actions = Stack().Width(96).Height(48);
        Node bar = MaterialUI.SmallAppBar(Text("Inbox"), navigation, actions, subtitle: Text("3 new"));
        Node bare = MaterialUI.SmallAppBar(Text("Plain"));
        using UITest ui = UITest.Mount(() => Column(bar, bare).Width(400).AlignItems(Align.Stretch), new Size(400, 200));
        Rect bounds = UITest.BoundsOf(bar);
        Assert.AreEqual(64f, bounds.Height);
        Assert.AreEqual(4f, UITest.BoundsOf(navigation).X, "the navigation icon is 4 dp from the start");
        Assert.AreEqual(396f, UITest.BoundsOf(actions).Right, "the actions end 4 dp from the end");
        Rect title = UITest.BoundsOf(ui.FindByText("Inbox"));
        Rect subtitle = UITest.BoundsOf(ui.FindByText("3 new"));
        Assert.AreEqual(56f, title.X, "the title follows the navigation icon's box by its own 4 dp");
        Assert.AreEqual(28f, title.Height, 0.5f, "the title inherits TitleLarge, 22/28");
        Assert.AreEqual(16f, subtitle.Height, 0.5f, "and the subtitle LabelMedium, 12/16");
        Assert.AreEqual(title.Bottom, subtitle.Y, 0.5f);
        Assert.AreEqual(32f, (title.Y + subtitle.Bottom) / 2, 0.5f, "the pair is centred in the bar");
        Assert.AreEqual(16f, UITest.BoundsOf(ui.FindByText("Plain")).X, "without a navigation icon the title starts at 16 dp");
    }

    [TestMethod]
    public void ACentredTitleMovesClearOfActionsItWouldReachUnder()
    {
        Node actions = Stack().Width(260).Height(48).TestId("actions");
        Node bar = MaterialUI.CenterAlignedSmallAppBar(Text("A centred title"), actions: actions);
        using UITest ui = UITest.Mount(() => Column(bar).Width(480).AlignItems(Align.Stretch), new Size(480, 100));
        Rect title = UITest.BoundsOf(ui.FindByText("A centred title"));
        Rect slot = UITest.BoundsOf(actions);
        Assert.IsLessThanOrEqualTo(slot.X, title.Right, "the title ends where the actions' box starts");
        Assert.IsGreaterThan(200f, title.Right, "and is otherwise as near the centre as the actions allow");
    }

    [TestMethod]
    public void TheExpandedTitlesBaselineSitsItsPaddingAboveTheBarsBottomEdge()
    {
        foreach ((bool large, float padding) in new[] { (false, 24f), (true, 28f) })
        {
            Node expanded = Text("Expanded");
            Node bar = large
                ? MaterialUI.LargeFlexibleAppBarWithTitles(expanded, Text("Compact"))
                : MaterialUI.MediumFlexibleAppBarWithTitles(expanded, Text("Compact"));
            using UITest ui = UITest.Mount(() => Column(bar).Width(400).AlignItems(Align.Stretch), new Size(400, 200));
            Rect bounds = UITest.BoundsOf(bar);
            Rect title = UITest.BoundsOf(expanded);
            Assert.AreEqual(large ? 120f : 112f, bounds.Height);
            Assert.AreEqual(large ? 44f : 36f, title.Height, 0.5f, "the expanded title inherits the flexible bar's title font");
            // Source: AppBar.kt, placeTopAppBar: the padding is measured from the baseline and gives way to the row's height.
            float descent = title.Height - expanded.FirstLine.Baseline;
            float lowerRow = bounds.Height - 64;
            float fromBottom = MathF.Max(0, MathF.Min(padding - descent, lowerRow - title.Height));
            Assert.IsGreaterThan(0f, fromBottom);
            Assert.AreEqual(fromBottom + descent, bounds.Bottom - (title.Y + expanded.FirstLine.Baseline), 1f,
                "Medium/LargeTitleBottomPadding is measured from the title's baseline, less what the row cannot hold");
            Assert.AreEqual(16f, title.X, "the large title starts at 16 dp");
        }
    }

    [TestMethod]
    public void ASingleTravellingTitleTakesBothSizesFromTheThemeItIsShownIn()
    {
        foreach (bool large in new[] { false, true })
        {
            var behavior = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
            TextStyleToken expandedRole = large ? MaterialTypography.DisplaySmall : MaterialTypography.HeadlineMedium;
            Theme theme = MaterialTheme.Light.With(b => b
                .Set(expandedRole, MaterialTheme.Light.Get(expandedRole) with { Size = 33, LineHeight = 40 })
                .Set(MaterialTypography.TitleLarge, MaterialTheme.Light.Get(MaterialTypography.TitleLarge) with { Size = 18 })
                .Set(MaterialTypography.TitleMedium, MaterialTheme.Light.Get(MaterialTypography.TitleMedium) with { Size = 15 })
                .Set(MaterialTypography.LabelMedium, MaterialTheme.Light.Get(MaterialTypography.LabelMedium) with { Size = 10 }));
            var themed = new Signal<bool>(true);
            Node scrollHost = null!;
            Node[] lines = Enumerable.Range(0, 30).Select(i => Text("Line " + i)).ToArray();
            using UITest ui = UITest.Mount(() => Column(
                    large
                        ? MaterialUI.LargeFlexibleAppBar(Text("Inbox"), subtitle: Text("12 unread"), scrollBehavior: behavior)
                        : MaterialUI.MediumFlexibleAppBar(Text("Inbox"), subtitle: Text("12 unread"), scrollBehavior: behavior),
                    scrollHost = behavior.Bind(ScrollView(Column(lines), ScrollAxes.Vertical)).Height(200))
                .AlignItems(Align.Stretch).Theme(() => themed.Value ? theme : MaterialTheme.Light), new Size(400, 360));
            TextNode title = ui.FindByText("Inbox");
            TextNode subtitle = ui.FindByText("12 unread");
            float expandedSubtitle = MaterialTheme.Light.Get(large ? MaterialTypography.TitleMedium : MaterialTypography.LabelLarge).Size;
            Assert.AreEqual(33f, title.ResolveInheritedFont(ui.Host.TextSystem).Size, 0.01f, $"expanded, large={large}");
            if (large)
                Assert.AreEqual(15f, subtitle.ResolveInheritedFont(ui.Host.TextSystem).Size, 0.01f);
            for (int i = 0; i < 20 && behavior.CollapsedFraction < 1; i++)
            {
                ui.Scroll(scrollHost, 0, 120);
                ui.RunUntilIdle();
            }
            Assert.AreEqual(1f, behavior.CollapsedFraction, 0.001f);
            Assert.AreEqual(18f, title.ResolveInheritedFont(ui.Host.TextSystem).Size, 0.01f, "collapsed: the theme's TitleLarge");
            Assert.AreEqual(10f, subtitle.ResolveInheritedFont(ui.Host.TextSystem).Size, 0.01f, "collapsed: the theme's LabelMedium");

            themed.Value = false;
            ui.RunUntilIdle();
            Assert.AreEqual(22f, title.ResolveInheritedFont(ui.Host.TextSystem).Size, 0.01f, "a new theme is read again");
            for (int i = 0; i < 40 && behavior.CollapsedFraction > 0; i++)
            {
                ui.Scroll(scrollHost, 0, -120);
                ui.RunUntilIdle();
            }
            Assert.AreEqual(0f, behavior.CollapsedFraction, 0.001f);
            Assert.AreEqual(MaterialTheme.Light.Get(expandedRole).Size, title.ResolveInheritedFont(ui.Host.TextSystem).Size, 0.01f);
            Assert.AreEqual(expandedSubtitle, subtitle.ResolveInheritedFont(ui.Host.TextSystem).Size, 0.01f);
        }
    }

    [TestMethod]
    public void NarrowFlexibleAppBarKeepsTitleOutOfTheSlotsAndDropsItsSubtitleWhileCollapsing()
    {
        var behavior = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
        Node bar = null!;
        Node scrollHost = null!;
        Node[] contentLines = Enumerable.Range(0, 24).Select(i => Text("Scrollable content " + i)).ToArray();
        using UITest ui = UITest.Mount(() => Column(
                bar = MaterialUI.MediumFlexibleAppBar(Text("Library collection"), navigation: Text("Nav"),
                    actions: Text("Actions"), subtitle: Text("Your collection"), scrollBehavior: behavior,
                    accessibleName: "Narrow bar"),
                scrollHost = behavior.Bind(ScrollView(Column(contentLines), ScrollAxes.Vertical)).Height(160))
            .AlignItems(Align.Stretch), new Size(220, 320));

        TextNode title = ui.FindByText("Library collection");
        TextNode subtitle = ui.FindByText("Your collection");
        Rect navigation = UITest.BoundsOf(ui.FindByText("Nav"));
        Rect actions = UITest.BoundsOf(ui.FindByText("Actions"));

        foreach (float offset in new[] { 0f, 8f, 24f, 48f, 60f, 66f, 72f })
        {
            ui.Scroll(scrollHost, 0, -400);
            ui.RunUntilIdle();
            if (offset > 0)
            {
                ui.Scroll(scrollHost, 0, offset);
                ui.RunUntilIdle();
            }
            float progress = behavior.CollapsedFraction;
            Rect bounds = UITest.BoundsOf(bar);
            Rect titleBounds = UITest.BoundsOf(title);
            Rect subtitleBounds = UITest.BoundsOf(subtitle);
            string stage = $"offset={offset}, progress={progress}";

            Assert.IsGreaterThanOrEqualTo(bounds.X, titleBounds.X, $"{stage}: the title starts inside the bar");
            Assert.IsLessThanOrEqualTo(bounds.Right, titleBounds.Right, $"{stage}: the title ends inside the bar");
            Assert.IsFalse(Overlaps(titleBounds, navigation), $"{stage}: the title never reaches the navigation slot");
            Assert.IsFalse(Overlaps(titleBounds, actions), $"{stage}: the title never reaches the actions slot");
            Assert.IsLessThanOrEqualTo(bounds.Right, subtitleBounds.Right, $"{stage}: the subtitle stays inside the bar");

            if (progress == 0)
            {
                Assert.IsGreaterThanOrEqualTo(titleBounds.Bottom - 0.01f, subtitleBounds.Y,
                    $"{stage}: the expanded subtitle sits under the title");
                Assert.IsLessThan(bounds.Bottom, subtitleBounds.Bottom, $"{stage}: the expanded subtitle is visible");
            }
        }

        Assert.AreEqual(1f, behavior.CollapsedFraction, "the narrow bar reaches the compact row");
        ui.Scroll(scrollHost, 0, -400);
        ui.RunUntilIdle();
        Assert.AreEqual(0f, behavior.CollapsedFraction);
        Rect restored = UITest.BoundsOf(subtitle);
        Rect restoredBar = UITest.BoundsOf(bar);
        Assert.IsLessThan(restoredBar.Bottom, restored.Bottom, "expanding again brings the subtitle back");
    }

    [TestMethod]
    public void DualTitleAppBarKeepsSlotsSeparateAndSwitchesOneAccessibleTitleAtHalfCollapse()
    {
        foreach (float width in new[] { 240f, 280f })
        foreach (LayoutDirection direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
        {
            var behavior = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
            Node bar = null!;
            Node scrollHost = null!;
            using UITest ui = UITest.Mount(() => Column(
                    bar = MaterialUI.MediumFlexibleAppBarWithTitles(
                        Text("A very long expanded library title").TextStyle(MaterialTypography.HeadlineSmall).AccessibleName("Expanded title"),
                        Text("Library").TextStyle(MaterialTypography.TitleLarge).AccessibleName("Compact title"),
                        navigation: Text("Nav"), actions: Text("Actions"),
                        subtitle: Text("Long descriptive subtitle").AccessibleName("Subtitle"), scrollBehavior: behavior),
                    scrollHost = behavior.Bind(ScrollView(Column(Enumerable.Range(0, 20).Select(i => Text($"Row {i}")).ToArray()))).Height(120)
                ).AlignItems(Align.Stretch).Direction(direction), new Size(width, 300));

            Node expandedTitle = ui.FindByText("A very long expanded library title");
            Node compactTitle = ui.FindByText("Library");
            Node subtitle = ui.FindByText("Long descriptive subtitle");
            Node navigation = ui.FindByText("Nav");
            Node actions = ui.FindByText("Actions");
            Assert.IsNotNull(ui.FindAccessible(SemanticRole.Label, "Expanded title"));
            Assert.IsTrue(HasAccessible(ui, "Subtitle"), "the expanded title group initially exposes its subtitle");
            Assert.IsFalse(HasAccessible(ui, "Compact title"));
            int step = 0;
            foreach (float delta in new[] { 18f, 18f, 18f, 18f })
            {
                ui.Scroll(scrollHost, 0, delta);
                ui.RunUntilIdle();
                step++;
                Assert.AreEqual(step * 0.25f, behavior.CollapsedFraction, 0.02f, $"collapse fraction at step {step}");
                Assert.IsTrue(UITest.BoundsOf(bar).Height <= 136.01f);
                Rect compact = UITest.BoundsOf(compactTitle);
                Rect nav = UITest.BoundsOf(navigation);
                Rect action = UITest.BoundsOf(actions);
                Assert.IsFalse(Overlaps(compact, nav) || Overlaps(compact, action), $"compact title overlaps slots at {width}px, {direction}");
                if (step == 3)
                {
                    Rect expanded = UITest.BoundsOf(expandedTitle);
                    Rect subtitleBounds = UITest.BoundsOf(subtitle);
                    Rect lowerViewport = UITest.BoundsOf(ui.FindByTestId("appbar-expanded-title-viewport"));
                    Assert.IsTrue(lowerViewport.Y >= nav.Bottom - 0.01f, "expanded content is clipped to the lower row below navigation/actions");
                    Assert.IsLessThan(lowerViewport.Bottom, subtitleBounds.Y,
                        "the subtitle stays in the lower row's column, arranged to its bottom edge");
                    Assert.IsLessThanOrEqualTo(subtitleBounds.Y + 0.01f, expanded.Bottom, "with the title above it");
                    Assert.AreEqual(18f, lowerViewport.Height, 0.5f, "the lower row is what is left of its 72 dp");
                }
                Assert.AreEqual(step < 2, HasAccessible(ui, "Expanded title"), "the compact/expanded title semantics switch at 0.5");
                Assert.AreEqual(step < 2, HasAccessible(ui, "Subtitle"), "subtitle semantics follow the expanded title row");
                Assert.AreEqual(step >= 2, HasAccessible(ui, "Compact title"), "only one title remains in the semantic tree");
            }
            Assert.IsTrue(behavior.CollapsedFraction >= 0.5f);
            Assert.IsFalse(HasAccessible(ui, "Expanded title"));
            Assert.IsTrue(HasAccessible(ui, "Compact title"));
            Assert.IsNotNull(expandedTitle);
        }
    }

    private static bool Overlaps(Rect a, Rect b) =>
        a.X < b.Right - 0.01f && b.X < a.Right - 0.01f && a.Y < b.Bottom - 0.01f && b.Y < a.Bottom - 0.01f;

    private static bool HasAccessible(UITest ui, string name)
    {
        try { _ = ui.FindAccessible(SemanticRole.Label, name); return true; }
        catch (UITestException) { return false; }
    }

    [TestMethod]
    public void ScrollableSecondaryIndicatorAnimatesItsPositionAndWidthAndHonorsReducedMotion()
    {
        Signal<int> selected = new(0);
        using UITest ui = UITest.Mount(() => MaterialUI.TabRow(() => selected.Value, value => selected.Value = value,
                [new MaterialTab("A"), new MaterialTab("Settings and preferences"), new MaterialTab("Done")],
                MaterialTabKind.Secondary, MaterialTabLayout.Scrollable).Width(700),
            new Size(740, 90));
        Node indicator = ui.FindByTestId("material-tab-indicator");
        Rect start = UITest.BoundsOf(indicator);

        selected.Value = 1;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        Rect middle = UITest.BoundsOf(indicator);
        Assert.IsTrue(middle.X > start.X, "indicator begins moving toward the newly selected tab");
        Assert.IsTrue(middle.Width > start.Width, "indicator width is animated with its target tab");

        ui.AdvanceTime(TimeSpan.FromSeconds(1));
        Rect settled = UITest.BoundsOf(indicator);
        Assert.IsTrue(settled.X > middle.X);
        Assert.IsTrue(settled.Width > middle.Width);

        SystemAppearance previousAppearance = ui.Appearance;
        try
        {
            ui.Appearance = new SystemAppearance(false, ReducesMotion: true);
            selected.Value = 2;
            ui.RunUntilIdle();
            Rect reducedMotion = UITest.BoundsOf(indicator);
            Rect done = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Tab, "Done").Node!);
            Assert.AreEqual(done.X, reducedMotion.X, 0.1f);
            Assert.AreEqual(done.Width, reducedMotion.Width, 0.1f);
        }
        finally
        {
            ui.Appearance = previousAppearance;
        }
    }

    [TestMethod]
    public void KeyboardSelectionBringsScrollableTabIntoView()
    {
        Signal<int> selected = new(0);
        using UITest ui = UITest.Mount(() => MaterialUI.TabRow(() => selected.Value, value => selected.Value = value,
                [new MaterialTab("One"), new MaterialTab("Two"), new MaterialTab("Three"), new MaterialTab("Four")],
                MaterialTabKind.Primary, MaterialTabLayout.Scrollable).Width(160),
            new Size(180, 90));
        Node first = ui.FindAccessible(SemanticRole.Tab, "One").Node!;
        Assert.IsTrue(ui.Focus(first));
        Assert.IsTrue(ui.Press(Key.ArrowRight));
        Assert.IsTrue(ui.Press(Key.ArrowRight));
        Assert.IsTrue(ui.Press(Key.ArrowRight));
        Assert.AreEqual(3, selected.Value);
        Assert.IsTrue(first.Parent?.Parent is Fuju.ScrollViewNode scroll && scroll.ScrollOffset.X > 0,
            "arrow selection explicitly reveals the selected item through Scroller.BringIntoView");
    }


    [TestMethod]
    public void TheCentredAppBarsTitleKeepsItsCentreWhateverTheSlotsWeigh()
    {
        foreach (float navigationWidth in new[] { 48f, 120f })
        {
            Node navigation = Stack().Width(navigationWidth).Height(48).TestId("navigation");
            Node actions = Stack().Width(96).Height(48).TestId("actions");
            Node bar = MaterialUI.CenterAlignedSmallAppBar(Text("Title"), navigation, actions).TestId("bar");
            using UITest ui = UITest.Mount(() => Column(bar).Width(600).Theme(MaterialTheme.Light), new Size(600, 140));
            ui.RunUntilIdle();

            Rect bounds = UITest.BoundsOf(bar);
            Rect title = UITest.BoundsOf(ui.FindByText("Title"));
            Assert.AreEqual(bounds.X + (bounds.Width / 2), title.X + (title.Width / 2), 1f,
                $"a title is centred in the bar whatever the navigation slot's {navigationWidth} dp costs");
            Assert.AreEqual(bounds.X + MaterialAppBar.HorizontalPadding, UITest.BoundsOf(navigation).X, 1f,
                "and the navigation slot sits at the bar's own padding");
            Assert.AreEqual(bounds.Right - MaterialAppBar.HorizontalPadding, UITest.BoundsOf(actions).Right, 1f,
                "with the actions at the other end");
        }
    }

    [TestMethod]
    public void TheCentredAppBarMirrorsItsSlotsInRightToLeftLayout()
    {
        Node navigation = Stack().Width(48).Height(48).TestId("navigation");
        Node actions = Stack().Width(96).Height(48).TestId("actions");
        Node bar = MaterialUI.CenterAlignedSmallAppBar(Text("Title"), navigation, actions).TestId("bar");
        using UITest ui = UITest.Mount(
            () => Column(bar.Direction(LayoutDirection.RightToLeft)).Width(600).Theme(MaterialTheme.Light),
            new Size(600, 140));
        ui.RunUntilIdle();

        Rect bounds = UITest.BoundsOf(bar);
        Rect title = UITest.BoundsOf(ui.FindByText("Title"));
        Assert.AreEqual(bounds.X + (bounds.Width / 2), title.X + (title.Width / 2), 1f, "the title stays centred");
        Assert.AreEqual(bounds.Right - MaterialAppBar.HorizontalPadding, UITest.BoundsOf(navigation).Right, 1f,
            "and the navigation slot moves to the mirrored start, on the right");
    }

    [TestMethod]
    public void AnAppBarRowKeepsItsActionsWhileTheyFitAndOverflowsTheRest()
    {
        var clicked = new List<string>();
        MaterialAppBarItem[] Items() =>
        [
            MaterialAppBarItem.Action("One", Glyphs.More, () => clicked.Add("one")),
            MaterialAppBarItem.Action("Two", Glyphs.More, () => clicked.Add("two")),
            MaterialAppBarItem.Action("Three", Glyphs.More, () => clicked.Add("three")),
        ];

        using (UITest ui = UITest.Mount(() => Column(MaterialUI.AppBarRow(Items()).TestId("row")), new Size(400, 80)))
        {
            ui.RunUntilIdle();
            Assert.IsFalse(ui.FindByTestId("app-bar-overflow").IsEffectivelyEnabled, "three actions fit a 400 dp row");
            ui.Click(ui.FindAccessible(SemanticRole.Button, "Two").Node!);
            CollectionAssert.AreEqual(new[] { "two" }, clicked);
        }

        clicked.Clear();
        using (UITest ui = UITest.Mount(() => Column(MaterialUI.AppBarRow(Items()).Width(96).TestId("row")), new Size(200, 80)))
        {
            ui.RunUntilIdle();
            Node overflow = ui.FindByTestId("app-bar-overflow");
            Assert.IsTrue(overflow.IsEffectivelyEnabled, "a 96 dp row keeps one action and gathers the rest");
            ui.Click(overflow);
            ui.RunAnimations();
            Node entry = ui.FindAccessible(SemanticRole.MenuItem, "Three").Node!;
            ui.Click(entry);
            ui.RunAnimations();
            CollectionAssert.AreEqual(new[] { "three" }, clicked, "the overflow menu offers the action the row could not show");
        }
    }

    [TestMethod]
    public void AnAppBarRowFollowsItsWidthAndTakesWhatDoesNotFitOutOfReach()
    {
        var width = new Signal<float>(400);
        bool muted = false;
        Node wide = MaterialUI.FilledButton("A wide custom item", static () => { });
        MaterialAppBarItem[] items =
        [
            MaterialAppBarItem.Custom("Wide", wide, static () => { }),
            MaterialAppBarItem.Action("Two", Glyphs.More, static () => { }),
            MaterialAppBarItem.Toggle("Mute", Glyphs.More, () => muted, value => muted = value),
        ];
        Node row = MaterialUI.AppBarRow(items);
        using UITest ui = UITest.Mount(() => Column(Column(row).AlignItems(Align.Start).Width(() => width.Value)).AlignItems(Align.Start), new Size(600, 80));
        Node overflow = ui.FindByTestId("app-bar-overflow");
        float wideWidth = UITest.BoundsOf(wide).Width;
        Assert.IsGreaterThan(48f, wideWidth, "an item keeps its own width");
        Assert.AreEqual(wideWidth + 96, UITest.BoundsOf(row).Width, .01f, "nothing is kept for an indicator that is not shown");
        Assert.IsFalse(overflow.IsEffectivelyEnabled);
        ui.Click(ui.FindAccessible(SemanticRole.CheckBox, "Mute").Node!);
        Assert.IsTrue(muted, "a toggle item is a toggle button in the bar");

        // The last item may take the indicator's room when everything then fits.
        width.Value = wideWidth + 96;
        ui.RunUntilIdle();
        Assert.IsFalse(overflow.IsEffectivelyEnabled);
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.CheckBox, "Mute").Node);

        width.Value = wideWidth + 95;
        ui.RunUntilIdle();
        Assert.IsTrue(overflow.IsEffectivelyEnabled, "one pixel less and the indicator needs its room");
        Assert.AreEqual(UITest.BoundsOf(wide).Right, UITest.BoundsOf(overflow).X, .01f, "only the wide item fits beside it");
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.Button, "Two"));
        Assert.Throws<UITestException>(() => ui.FindAccessible(SemanticRole.CheckBox, "Mute"));
        ui.Focus(wide);
        ui.Tab();
        Assert.IsTrue(overflow.IsAncestorOrSelf(ui.Host.FocusedNode!) || ReferenceEquals(overflow, ui.Host.FocusedNode),
            "Tab goes from the last item shown to the indicator");

        ui.Press(Key.Enter);
        ui.RunAnimations();
        Node entry = ui.FindAccessible(SemanticRole.MenuItem, "Mute").Node!;
        Assert.IsNull(ui.Within(ui.FindAccessible(SemanticRole.MenuItem, "Two").Node!).TryFind(static node => node is IconNode),
            "an action's menu entry is its label alone");
        ui.Click(entry);
        ui.RunAnimations();
        Assert.IsFalse(muted, "the menu entry of a toggle item asks for the other state");

        width.Value = 400;
        ui.RunUntilIdle();
        Assert.IsFalse(overflow.IsEffectivelyEnabled, "the row takes its items back when it grows");
        Assert.AreEqual(UITest.BoundsOf(wide).Right, UITest.BoundsOf(ui.FindAccessible(SemanticRole.Button, "Two").Node!).X, .01f);
    }

    [TestMethod]
    public void AnAppBarRowAndColumnHonourTheirItemLimit()
    {
        MaterialAppBarItem[] Items() =>
        [
            MaterialAppBarItem.Action("One", Glyphs.More, static () => { }),
            MaterialAppBarItem.Action("Two", Glyphs.More, static () => { }),
            MaterialAppBarItem.Action("Three", Glyphs.More, static () => { }),
        ];

        using (UITest ui = UITest.Mount(
            () => Column(MaterialUI.AppBarRow(Items(), maxItems: 2).Width(400).TestId("row")), new Size(400, 80)))
        {
            ui.RunUntilIdle();
            Assert.IsTrue(ui.FindByTestId("app-bar-overflow").IsEffectivelyEnabled,
                "a limit of two keeps one action and gives the other place to the indicator");
        }

        using (UITest ui = UITest.Mount(
            () => Column(MaterialUI.AppBarColumn(Items(), maxItems: 2).TestId("column")), new Size(200, 400)))
        {
            ui.RunUntilIdle();
            Rect column = UITest.BoundsOf(ui.FindByTestId("column"));
            Assert.AreEqual(MaterialAppBarRow.ItemSize, column.Width, 0.5f, "a column is one item wide");
            Assert.IsGreaterThan(MaterialAppBarRow.ItemSize, column.Height, "and grows down the axis");
        }
    }

    [TestMethod]
    public void TabIndicatorsLabelsAndDividerFollowTabRowDefaults()
    {
        Signal<int> selected = new(0);
        MaterialTab[] tabs = [new("Overview"), new("A"), new("Details")];
        using UITest ui = UITest.Mount(() => Column(
                MaterialUI.TabRow(() => selected.Value, v => selected.Value = v, tabs).TestId("primary"),
                MaterialUI.TabRow(() => selected.Value, v => selected.Value = v, tabs, MaterialTabKind.Secondary).TestId("secondary"))
            .Width(600).AlignItems(Align.Stretch).Theme(MaterialTheme.Light), new Size(600, 200));
        Node primary = ui.FindByTestId("primary"), secondary = ui.FindByTestId("secondary");
        Node label = ui.Within(primary).FindByText("Overview");
        Rect text = UITest.BoundsOf(label);
        Assert.AreEqual(20f, text.Height, 0.5f, "a tab's label is TitleSmall, 14/20");
        Rect indicator = UITest.BoundsOf(ui.Within(primary).FindByTestId("material-tab-indicator"));
        Assert.AreEqual(text.Width, indicator.Width, 1f, "the primary indicator is as wide as the tab's content");
        Assert.AreEqual(text.X, indicator.X, 1f, "and sits under it");
        Assert.AreEqual(3f, indicator.Height);
        Assert.AreEqual(UITest.BoundsOf(primary).Bottom, indicator.Bottom, 0.01f);

        Rect bar = UITest.BoundsOf(ui.Within(secondary).FindByTestId("material-tab-indicator"));
        Assert.AreEqual(200f, bar.Width, 0.5f, "the secondary indicator spans its tab");
        Assert.AreEqual(3f, bar.Height, "and is PrimaryNavigationTabTokens.ActiveIndicatorHeight tall");
        ui.Expect(ui.Within(secondary).FindByTestId("material-tab-indicator")).HasBackground(MaterialColors.Primary);

        Rect divider = UITest.BoundsOf(ui.Within(primary).FindByTestId("material-tab-divider"));
        Assert.AreEqual(600f, divider.Width, 0.5f, "a divider runs under the whole row");
        Assert.AreEqual(1f, divider.Height);
        Assert.AreEqual(UITest.BoundsOf(primary).Bottom, divider.Bottom, 0.01f);

        selected.Value = 1;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.AreEqual(24f, UITest.BoundsOf(ui.Within(primary).FindByTestId("material-tab-indicator")).Width, 0.5f,
            "a primary indicator is never narrower than 24 dp");

        // Tab.kt: unselectedContentColor defaults to selectedContentColor, the row's content colour.
        ui.Expect(ui.Within(primary).FindByText("Details")).HasForeground(MaterialColors.Primary);
        ui.Expect(ui.Within(secondary).FindByText("Details")).HasForeground(MaterialColors.OnSurface);
    }

    [TestMethod]
    public void AnUnselectedContentColourCanBeGivenToATabRow()
    {
        using UITest ui = UITest.Mount(() => MaterialUI.TabRow(() => 0, _ => { }, [new("One"), new("Two")],
                unselectedContentColor: MaterialColors.OnSurfaceVariant).Width(300).Theme(MaterialTheme.Light),
            new Size(300, 80));
        ui.RunAnimations();
        ui.Expect(ui.FindByText("One")).HasForeground(MaterialColors.Primary);
        ui.Expect(ui.FindByText("Two")).HasForeground(MaterialColors.OnSurfaceVariant);
    }

    [TestMethod]
    public void AScrollableRowPadsItsEndsAndCentresTheSelectedTabWheneverSelectionChanges()
    {
        Signal<int> selected = new(0);
        MaterialTab[] tabs = Enumerable.Range(0, 10).Select(i => new MaterialTab("Tab number " + i)).ToArray();
        using UITest ui = UITest.Mount(() => MaterialUI.TabRow(() => selected.Value, v => selected.Value = v, tabs,
                MaterialTabKind.Primary, MaterialTabLayout.Scrollable).Width(400), new Size(400, 80));
        ui.RunAnimations();
        Node first = ui.FindAccessible(SemanticRole.Tab, "Tab number 0").Node!;
        Rect firstBounds = UITest.BoundsOf(first);
        Assert.AreEqual(52f, firstBounds.X, 0.5f, "the row starts after ScrollableTabRowEdgeStartPadding");
        Rect text = UITest.BoundsOf(ui.FindByText("Tab number 0"));
        Assert.AreEqual(MathF.Max(90, text.Width + 32), firstBounds.Width, 1f, "a tab is its text and 16 dp at each side");
        var scroller = (ScrollViewNode)first.Parent!.Parent!;

        selected.Value = 5;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(64));
        Assert.IsGreaterThan(0f, scroller.ScrollOffset.X, "a selection made outside the row scrolls it too");
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Rect chosen = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Tab, "Tab number 5").Node!);
        Assert.AreEqual(200f, chosen.X + (chosen.Width / 2), 1f, "the selected tab ends at the scroller's centre");

        selected.Value = 9;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Rect last = UITest.BoundsOf(ui.FindAccessible(SemanticRole.Tab, "Tab number 9").Node!);
        Assert.AreEqual(400f - 52f, last.Right, 1f, "as near the centre as the row can scroll: the end padding shows");
    }

    [TestMethod]
    public void ATabWithItsIconAboveItsLabelIsSeventyTwoHigh()
    {
        Node icon = Stack().Width(24).Height(24);
        using UITest ui = UITest.Mount(() => Column(MaterialUI.TabRow(() => 0, _ => { },
                [new("Photos", icon, IconAbove: true), new("Audio")]).TestId("row")).Width(300).AlignItems(Align.Stretch),
            new Size(300, 120));
        Rect row = UITest.BoundsOf(ui.FindByTestId("row"));
        Assert.AreEqual(72f, row.Height, "Tab.kt's LargeTabHeight");
        Node label = ui.FindByText("Photos");
        Rect text = UITest.BoundsOf(label);
        Rect image = UITest.BoundsOf(icon);
        Assert.AreEqual(row.Bottom - 17f, text.Y + label.FirstLine.Baseline, 1f, "the baseline is 14 dp above the 3 dp indicator");
        Assert.AreEqual(20f, text.Y + label.FirstLine.Baseline - image.Bottom, 1f, "and 20 dp under the icon");
        Assert.AreEqual(image.X + 12, text.X + (text.Width / 2), 1f, "both are centred in the tab");
    }
}

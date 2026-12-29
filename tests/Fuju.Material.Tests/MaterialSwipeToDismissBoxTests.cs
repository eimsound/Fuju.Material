using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>Covers the swipe-to-dismiss box: its drag, its threshold, its directions and its state.</summary>
[TestClass]
public sealed class MaterialSwipeToDismissBoxTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    [TestMethod]
    public void AVerticalDragOverADismissibleRowScrollsTheListAndAHorizontalOneDismisses()
    {
        // Source: SwipeToDismissBox.kt, anchoredDraggable with Orientation.Horizontal.
        AppTheme.ReducesMotion = true;
        var state = new MaterialSwipeToDismissBoxState();
        var row = MaterialUI.SwipeToDismissBox(state, Stack().Height(100));
        var list = ScrollView(Column(row, Stack().Height(600)).AlignItems(Align.Stretch));
        using var ui = UITest.Mount(() => list, new Size(300, 240));

        ui.Window.TouchDown(new Point(50, 90), 1);
        ui.Window.TouchMove(new Point(52, 30), 1);
        ui.Window.TouchUp(new Point(52, 30), 1);
        ui.RunUntilIdle();
        Assert.IsGreaterThan(0f, list.ScrollOffset.Y, "the list took the vertical drag");
        Assert.AreEqual(0, state.Offset, .01f);

        list.ScrollTo(0, 0);
        ui.RunUntilIdle();
        ui.Window.TouchDown(new Point(40, 50), 2);
        ui.Window.TouchMove(new Point(240, 52), 2);
        Assert.AreEqual(200, state.Offset, .01f, "a single move includes the displacement that started the drag");
        ui.Window.TouchUp(new Point(240, 52), 2);
        ui.RunUntilIdle();
        Assert.AreEqual(0, list.ScrollOffset.Y);
        Assert.AreEqual(MaterialSwipeToDismissBoxValue.StartToEnd, state.SettledValue);
    }

    [TestMethod]
    public void DismissalUsesTheVelocityAtReleaseIncludingAStopOrALateFlick()
    {
        // Source: AnchoredDraggable.kt, computeTarget. At rest it chooses the nearest anchor. A fling
        // past AnchoredDraggableMinFlingVelocity takes the next anchor even short of the threshold.
        AppTheme.ReducesMotion = true;
        var state = new MaterialSwipeToDismissBoxState();
        using var ui = UITest.Mount(() => MaterialUI.SwipeToDismissBox(state, Stack().Height(100)),
            new Size(300, 100));
        ui.Window.Down(new Point(40, 40));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(30));
        ui.Window.Move(new Point(130, 40));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(240));
        ui.Window.Up(new Point(130, 40));
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialSwipeToDismissBoxValue.Settled, state.SettledValue, "held still before release");

        ui.Window.Down(new Point(40, 40));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(480));
        ui.Window.Move(new Point(45, 40));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(20));
        ui.Window.Move(new Point(70, 40));
        ui.Window.Up(new Point(70, 40));
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialSwipeToDismissBoxValue.StartToEnd, state.SettledValue, "short, fast final movement");
    }

    [TestMethod]
    public void ClickingADismissibleRowStillActivatesIt()
    {
        int clicks = 0;
        var state = new MaterialSwipeToDismissBoxState();
        var row = MaterialUI.SwipeToDismissBox(state, Stack().Height(64).Clickable(() => clicks++));
        using var ui = UITest.Mount(() => row, new Size(300, 64));

        ui.Click(row.Content);
        Assert.AreEqual(1, clicks);
        ui.Window.TouchDown(new Point(30, 30), 1);
        ui.Window.TouchUp(new Point(30, 30), 1);
        ui.RunUntilIdle();
        Assert.AreEqual(2, clicks);
        Assert.AreEqual(0, state.Offset);
    }

    [TestMethod]
    public void ADragPastTheThresholdDismissesTowardsThatSide()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialSwipeToDismissBoxState();
        var dismissed = new Counter();
        MaterialSwipeToDismissBoxNode box = null!;
        using var ui = UITest.Mount(
            () => box = MaterialUI.SwipeToDismissBox(state, Row(Text("Swipe me")).Padding(16),
                Stack().Background(MaterialColors.PrimaryContainer), towardsEnd => dismissed.Record(towardsEnd)),
            new Size(300, 120));
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialSwipeToDismissBoxValue.Settled, state.SettledValue);

        // The row is 300 wide: 120 px is past the 56 dp threshold.
        ui.Drag(box.Content, new Point(270, 40));
        ui.RunAnimations();
        ui.RunUntilIdle();

        Assert.AreEqual(MaterialSwipeToDismissBoxValue.StartToEnd, state.SettledValue, "the row dismissed towards the end");
        Assert.AreEqual(box.Bounds.Width, state.Offset, 1f, "and rests a whole width out");
        Assert.AreEqual(1, dismissed.Count, "onDismiss ran once");
        Assert.IsTrue(dismissed.Last, "and said it went towards the reading direction's end");
    }

    [TestMethod]
    public void AShortDragSpringsBack()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialSwipeToDismissBoxState();
        var dismissed = new Counter();
        MaterialSwipeToDismissBoxNode box = null!;
        using var ui = UITest.Mount(
            () => box = MaterialUI.SwipeToDismissBox(state, Row(Text("Swipe me")).Padding(16),
                Stack().Background(MaterialColors.PrimaryContainer), towardsEnd => dismissed.Record(towardsEnd)),
            new Size(300, 120));
        ui.RunUntilIdle();

        // Well short of the threshold, and slow enough not to count as a fling.
        ui.Drag(box.Content, new Point(170, 40), steps: 40);
        ui.RunAnimations();
        ui.RunUntilIdle();

        Assert.AreEqual(MaterialSwipeToDismissBoxValue.Settled, state.SettledValue, "the row came back");
        Assert.AreEqual(0f, state.Offset, 1f, "to where it started");
        Assert.AreEqual(0, dismissed.Count, "and nothing was dismissed");
    }

    [TestMethod]
    public void ADirectionThatCannotDismissKeepsTheRowInPlace()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialSwipeToDismissBoxState();
        var dismissed = new Counter();
        MaterialSwipeToDismissBoxNode box = null!;
        using var ui = UITest.Mount(
            () => box = MaterialUI.SwipeToDismissBox(state, Row(Text("Swipe me")).Padding(16),
                Stack().Background(MaterialColors.PrimaryContainer), towardsEnd => dismissed.Record(towardsEnd),
                enableStartToEnd: false),
            new Size(300, 120));
        ui.RunUntilIdle();

        ui.Drag(box.Content, new Point(270, 40));
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialSwipeToDismissBoxValue.Settled, state.SettledValue, "a swipe towards the end does nothing");
        Assert.AreEqual(0f, state.Offset, 1f);
        Assert.AreEqual(0, dismissed.Count);

        ui.Drag(box.Content, new Point(30, 40));
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialSwipeToDismissBoxValue.EndToStart, state.SettledValue, "while the other way dismisses");
        Assert.IsFalse(dismissed.Last, "and says it went against the reading direction");
    }

    [TestMethod]
    public void TheStateCanDismissAndResetWithoutAGesture()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialSwipeToDismissBoxState();
        var dismissed = new Counter();
        MaterialSwipeToDismissBoxNode box = null!;
        using var ui = UITest.Mount(
            () => box = MaterialUI.SwipeToDismissBox(state, Row(Text("Swipe me")).Padding(16),
                Stack().Background(MaterialColors.PrimaryContainer), towardsEnd => dismissed.Record(towardsEnd),
                gesturesEnabled: false),
            new Size(300, 120));
        ui.RunUntilIdle();

        state.Dismiss(MaterialSwipeToDismissBoxValue.EndToStart);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialSwipeToDismissBoxValue.EndToStart, state.SettledValue);
        Assert.AreEqual(-box.Bounds.Width, state.Offset, 1f);
        Assert.AreEqual(1, dismissed.Count);

        state.Reset();
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialSwipeToDismissBoxValue.Settled, state.SettledValue);
        Assert.AreEqual(0f, state.Offset, 1f);
        Assert.AreEqual(1, dismissed.Count, "coming back is not a dismissal");
    }

    [TestMethod]
    public void TheDirectionsFollowTheReadingDirection()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialSwipeToDismissBoxState();
        var dismissed = new Counter();
        MaterialSwipeToDismissBoxNode box = null!;
        using var ui = UITest.Mount(
            () => box = MaterialUI.SwipeToDismissBox(state, Row(Text("Swipe me")).Padding(16),
                Stack().Background(MaterialColors.PrimaryContainer), towardsEnd => dismissed.Record(towardsEnd))
                .Direction(LayoutDirection.RightToLeft),
            new Size(300, 120));
        ui.RunUntilIdle();

        // In right-to-left layout the reading direction runs leftwards, so that is what dismisses towards the end.
        ui.Drag(box.Content, new Point(30, 40));
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialSwipeToDismissBoxValue.StartToEnd, state.SettledValue);
        Assert.IsTrue(dismissed.Last);
    }

    [TestMethod]
    public void ARowMovedBackBeforeItIsReleasedSettlesAsComputeTargetHasIt()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialSwipeToDismissBoxState();
        var dismissed = new Counter();
        MaterialSwipeToDismissBoxNode box = null!;
        using var ui = UITest.Mount(
            () => box = MaterialUI.SwipeToDismissBox(state, Row(Text("Swipe me")).Padding(16),
                Stack().Background(MaterialColors.PrimaryContainer), towardsEnd => dismissed.Record(towardsEnd)),
            new Size(300, 120));
        ui.RunUntilIdle();

        // Out 220 px and back to 80 px: the last movement is against the reading direction, 220 px from the anchor it
        // left, so the row goes on that way to the anchor in place although it is still more than 56 px out.
        ui.Window.Down(new Point(20, 40));
        for (int x = 40; x <= 240; x += 20)
            ui.Window.Move(new Point(x, 40));
        Assert.AreEqual(MaterialSwipeToDismissBoxValue.StartToEnd, state.CurrentValue, "past half way the nearest value is the dismissed one");
        Assert.AreEqual(MaterialSwipeToDismissBoxValue.StartToEnd, state.TargetValue);
        Assert.AreEqual(state.Offset / 300f, state.Progress, 0.001f, "the fraction of the way from settled to the target");
        for (int x = 220; x >= 100; x -= 20)
            ui.Window.Move(new Point(x, 40));
        Assert.IsGreaterThan(56f, state.Offset);
        Assert.AreEqual(MaterialSwipeToDismissBoxValue.Settled, state.CurrentValue, "short of half way the nearest value is the one in place");
        Assert.AreEqual(1f, state.Progress, 0.001f, "AnchoredDraggableState.progress is 1 while the target is the settled value");
        ui.Window.Up(new Point(100, 40));
        ui.RunAnimations();
        ui.RunUntilIdle();

        Assert.AreEqual(MaterialSwipeToDismissBoxValue.Settled, state.SettledValue);
        Assert.AreEqual(0f, state.Offset, 1f);
        Assert.AreEqual(0, dismissed.Count);
    }

    [TestMethod]
    public void ADismissedRowIsNotDraggedUntilItIsReset()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialSwipeToDismissBoxState();
        var dismissed = new Counter();
        MaterialSwipeToDismissBoxNode box = null!;
        using var ui = UITest.Mount(
            () => box = MaterialUI.SwipeToDismissBox(state, Row(Text("Swipe me")).Padding(16).Width(300),
                Stack().Background(MaterialColors.PrimaryContainer), towardsEnd => dismissed.Record(towardsEnd)),
            new Size(300, 120));
        ui.RunUntilIdle();
        state.Dismiss(MaterialSwipeToDismissBoxValue.EndToStart);
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialSwipeToDismissBoxValue.EndToStart, state.SettledValue);

        // SwipeToDismissBox.kt: anchoredDraggable(enabled = gesturesEnabled && state.settledValue == Settled).
        ui.Window.Down(new Point(20, 40));
        for (int x = 40; x <= 280; x += 20)
            ui.Window.Move(new Point(x, 40));
        Assert.AreEqual(-300f, state.Offset, 1f, "the dismissed row does not follow the pointer");
        ui.Window.Up(new Point(280, 40));
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialSwipeToDismissBoxValue.EndToStart, state.SettledValue);
        Assert.AreEqual(1, dismissed.Count);
    }

    [TestMethod]
    public void SnapToPutsTheRowThereAtOnceWhereDismissAnimates()
    {
        var state = new MaterialSwipeToDismissBoxState();
        var dismissed = new Counter();
        MaterialSwipeToDismissBoxNode box = null!;
        using var ui = UITest.Mount(
            () => box = MaterialUI.SwipeToDismissBox(state, Row(Text("Swipe me")).Padding(16),
                Stack().Background(MaterialColors.PrimaryContainer), towardsEnd => dismissed.Record(towardsEnd)),
            new Size(300, 120));
        ui.RunUntilIdle();

        state.Dismiss(MaterialSwipeToDismissBoxValue.StartToEnd);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Assert.AreEqual(MaterialSwipeToDismissBoxValue.Settled, state.SettledValue, "dismiss animates over the 300 ms tween");
        Assert.IsTrue(state.Offset is > 0 and < 300, $"and is part of the way after 100 ms, at {state.Offset}");
        Assert.AreEqual(0, dismissed.Count);

        state.SnapTo(MaterialSwipeToDismissBoxValue.EndToStart);
        Assert.AreEqual(MaterialSwipeToDismissBoxValue.EndToStart, state.SettledValue, "snapTo sets the state without any animation");
        Assert.AreEqual(-300f, state.Offset, 0.01f);
        Assert.AreEqual(1, dismissed.Count, "and the row has come to rest dismissed");
        Assert.IsFalse(dismissed.Last);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
        Assert.AreEqual(1, dismissed.Count, "the animation it interrupted reports nothing");
        Assert.AreEqual(-300f, state.Offset, 0.01f);
    }

    /// <summary>Counts dismissals and remembers the last direction a callback carried.</summary>
    private sealed class Counter
    {
        internal int Count { get; private set; }

        internal bool Last { get; private set; }

        internal void Record(bool towardsEnd)
        {
            Count++;
            Last = towardsEnd;
        }
    }
}

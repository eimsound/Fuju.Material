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
    public void ADragPastTheThresholdDismissesTowardsThatSide()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialSwipeToDismissBoxState();
        var dismissed = new Counter();
        MaterialSwipeToDismissBoxNode box = null!;
        using var ui = UITest.Mount(
            () => box = MaterialSwipeToDismissBox.Create(state, Row(Text("Swipe me")).Padding(16),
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
            () => box = MaterialSwipeToDismissBox.Create(state, Row(Text("Swipe me")).Padding(16),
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
            () => box = MaterialSwipeToDismissBox.Create(state, Row(Text("Swipe me")).Padding(16),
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
            () => box = MaterialSwipeToDismissBox.Create(state, Row(Text("Swipe me")).Padding(16),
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
            () => box = MaterialSwipeToDismissBox.Create(state, Row(Text("Swipe me")).Padding(16),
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

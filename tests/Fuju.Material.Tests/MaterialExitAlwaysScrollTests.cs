using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>
/// The exit-always scroll behaviours of AppBar.kt's bottom app bars and FloatingToolbar.kt's floating toolbars: the bar
/// or toolbar follows what the bound content scrolled, consumes nothing, and settles on the nearer end.
/// </summary>
[TestClass]
public sealed class MaterialExitAlwaysScrollTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    private static ScrollViewNode Lines(int count = 80) => ScrollView(Column(Enumerable.Range(0, count)
        .Select(i => (Node)Text($"Line {i}").Height(20)).ToArray()), ScrollAxes.Vertical);

    [TestMethod]
    public void ABottomAppBarLeavesByWhatTheContentScrolledAndConsumesNothing()
    {
        var behavior = MaterialBottomAppBarScrollBehavior.ExitAlways();
        ScrollViewNode content = behavior.Bind(Lines());
        Node only = MaterialUI.IconButton("Only", Glyphs.Add, static () => { });
        Node bar = MaterialUI.BottomAppBar(null, [only], behavior);
        using UITest ui = UITest.Mount(() => Column(content.Grow(), bar).AlignItems(Align.Stretch), new Size(360, 400));
        Assert.AreEqual(80f, UITest.BoundsOf(bar).Height, .01f);
        Assert.AreEqual(-80f, behavior.HeightOffsetLimit, "the limit is the bar's whole height");
        Assert.IsFalse(behavior.IsPinned);
        float top = UITest.BoundsOf(only).Y;

        ui.Scroll(content, 0, 30);
        Assert.AreEqual(30f, content.ScrollOffset.Y, .01f, "the content takes the whole scroll: onPostScroll returns Offset.Zero");
        Assert.AreEqual(-30f, behavior.HeightOffset, .01f, "and the bar leaves by what the content consumed");
        Assert.AreEqual(-30f, behavior.ContentOffset, .01f);
        Assert.AreEqual(50f, UITest.BoundsOf(bar).Height, .5f, "the layout's height is the bar's less the offset");
        Assert.AreEqual(top + 30, UITest.BoundsOf(only).Y, .5f, "the bar is placed at its top, so its lower part is what has left");

        ui.Scroll(content, 0, 200);
        Assert.AreEqual(1f, behavior.CollapsedFraction, "the bar stops at its limit");
        Assert.AreEqual(0f, UITest.BoundsOf(bar).Height, .01f);

        ui.Scroll(content, 0, -20);
        Assert.AreEqual(-60f, behavior.HeightOffset, .01f, "it returns as soon as the content scrolls back, wherever the content is");
        Assert.AreEqual(210f, content.ScrollOffset.Y, .01f);
    }

    [TestMethod]
    public void ABottomBarFollowsAScrollThatRaisesNoScrollEventAndIgnoresOneItMayNotFollow()
    {
        bool can = true;
        var behavior = MaterialBottomAppBarScrollBehavior.ExitAlways(() => can);
        ScrollViewNode content = behavior.Bind(Lines());
        Node bar = MaterialUI.DockedToolbar([MaterialUI.IconButton("Only", Glyphs.Add, static () => { })],
            MaterialDockedToolbarArrangement.SpaceBetween, behavior);
        using UITest ui = UITest.Mount(() => Column(content.Grow(), bar).AlignItems(Align.Stretch), new Size(360, 400));
        Assert.AreEqual(-64f, behavior.HeightOffsetLimit, "a docked toolbar is 64 high");

        content.ScrollTo(0, 20);
        ui.RunUntilIdle();
        Assert.AreEqual(-20f, behavior.HeightOffset, .01f, "the offset is read from the scroller, as a key or the scroll bar moves it");

        can = false;
        content.ScrollTo(0, 40);
        ui.RunUntilIdle();
        Assert.AreEqual(-20f, behavior.HeightOffset, .01f, "canScroll false leaves the bar where it is");
    }

    [TestMethod]
    public void ABottomBarLeftPartlyOutSettlesOnTheNearerEndOnceTheContentStops()
    {
        foreach ((float scrolled, float settled) in new[] { (20f, 0f), (50f, 1f) })
        {
            var behavior = MaterialBottomAppBarScrollBehavior.ExitAlways();
            ScrollViewNode content = behavior.Bind(Lines());
            Node bar = MaterialUI.BottomAppBar(null, [MaterialUI.IconButton("Only", Glyphs.Add, static () => { })], behavior);
            using UITest ui = UITest.Mount(() => Column(content.Grow(), bar).AlignItems(Align.Stretch), new Size(360, 400));
            ui.Scroll(content, 0, scrolled);
            Assert.AreEqual(scrolled / 80f, behavior.CollapsedFraction, .01f);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
            Assert.AreEqual(scrolled / 80f, behavior.CollapsedFraction, .01f, "it waits for the scrolling to stop");
            ui.AdvanceTime(TimeSpan.FromSeconds(2));
            Assert.AreEqual(settled, behavior.CollapsedFraction, .001f,
                $"a bar {scrolled} into its 80 settles as settleAppBarBottom does, below or above one half");
            Assert.AreEqual(settled == 0 ? 80f : 0f, UITest.BoundsOf(bar).Height, .5f);
        }
    }

    [TestMethod]
    public void ADragOnABottomBarMovesItAndItsActionsStillClick()
    {
        AppTheme.ReducesMotion = true;
        int clicks = 0;
        var behavior = MaterialBottomAppBarScrollBehavior.ExitAlways();
        ScrollViewNode content = behavior.Bind(Lines());
        Node only = MaterialUI.IconButton("Only", Glyphs.Add, () => clicks++);
        Node bar = MaterialUI.BottomAppBar(null, [only], behavior);
        using UITest ui = UITest.Mount(() => Column(content.Grow(), bar).AlignItems(Align.Stretch), new Size(360, 400));
        ui.Click(only);
        Assert.AreEqual(1, clicks, "the bar's own drag starts only past its threshold");

        Rect bounds = UITest.BoundsOf(bar);
        var from = new Point(bounds.X + 200, bounds.Y + 10);
        ui.Window.Down(from);
        ui.Window.Move(new Point(from.X, from.Y + 10));
        ui.Window.Move(new Point(from.X, from.Y + 30));
        ui.RunUntilIdle();
        Assert.IsTrue(behavior.HeightOffset < 0, "a drag down moves the bar out: heightOffset -= delta");
        ui.Window.Move(new Point(from.X, from.Y + 60));
        ui.Window.Up(new Point(from.X, from.Y + 60));
        ui.RunUntilIdle();
        Assert.AreEqual(1f, behavior.CollapsedFraction, "and it settles past one half when the drag stops");
    }

    [TestMethod]
    public void ABottomBarInAScaffoldStaysOutWhenTheContentReachesItsEnd()
    {
        var behavior = MaterialBottomAppBarScrollBehavior.ExitAlways();
        ScrollViewNode content = behavior.Bind(Lines(40));
        Node bar = MaterialUI.BottomAppBar(null, [MaterialUI.IconButton("Only", Glyphs.Add, static () => { })], behavior);
        Node fab = Stack().Width(56).Height(56);
        MaterialScaffoldNode scaffold = MaterialUI.Scaffold(content).WithBottomBar(bar).WithFab(fab);
        using UITest ui = UITest.Mount(() => scaffold, new Size(360, 400));
        Assert.AreEqual(320f, UITest.BoundsOf(content).Height, .01f);
        Assert.AreEqual(400f - 80 - 16, UITest.BoundsOf(fab).Bottom, .01f);

        // The content is 800 high: as the bar leaves, the room it gives the content takes 80 off what there is to scroll.
        for (int i = 0; i < 12; i++)
            ui.Scroll(content, 0, 60);
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.AreEqual(1f, behavior.CollapsedFraction, "the bar is out and stays out: the scroller coming back into its range is not a scroll");
        Assert.AreEqual(400f, UITest.BoundsOf(content).Height, .5f, "the content has the bar's room");
        Assert.AreEqual(400f, content.ScrollOffset.Y, .5f, "and is at its end");
        Assert.AreEqual(400f - 16, UITest.BoundsOf(fab).Bottom, .5f, "the FAB comes down with the bar, as Scaffold.kt offsets it by the bar's height");

        // A bar that is nearly back gives the scroller 79 more to scroll; scrolling on past the end the content has
        // without the bar hides the bar, and the scroller then comes back into its range by what it had gone past.
        ui.Scroll(content, 0, -79);
        Assert.AreEqual(-1f, behavior.HeightOffset, .01f);
        ui.Scroll(content, 0, 150);
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.AreEqual(400f, content.ScrollOffset.Y, .5f);
        Assert.AreEqual(1f, behavior.CollapsedFraction, "coming back into range is the layout's doing, not a scroll back");

        ui.Scroll(content, 0, -100);
        ui.AdvanceTime(TimeSpan.FromSeconds(2));
        Assert.AreEqual(0f, behavior.CollapsedFraction, "scrolling back brings it in");
        Assert.AreEqual(320f, UITest.BoundsOf(content).Height, .5f);
    }
}

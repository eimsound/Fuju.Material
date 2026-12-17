using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialScrollbarTests
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void BothAxesFollowLogicalOffsetsWithIndependentInsets(bool rtl)
    {
        // Source: Scrollbar.kt, NonInteractiveScrollbarNode.draw. Use a different scale on each
        // axis so using the wrong extent or reflecting an offset twice puts the thumb elsewhere.
        var view = ScrollView(Stack().Width(800).Height(400), ScrollAxes.Both).ScrollBars(false);
        var vertical = MaterialUI.NonInteractiveScrollbar(view, isFadeEnabled: false);
        var horizontal = MaterialUI.NonInteractiveScrollbar(view, Orientation.Horizontal, isFadeEnabled: false,
            thickness: 6, mainAxisTrackInset: 4, crossAxisTrackInset: 8);
        using var ui = UITest.Mount(() => Stack(view, vertical, horizontal).AlignItems(Align.Stretch)
            .Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight), new Size(200, 100));
        Assert.AreEqual(new Rect(rtl ? 0 : 196, 2, 4, 96), vertical.Geometry().Track);
        Assert.AreEqual(new Rect(4, 86, 192, 6), horizontal.Geometry().Track);
        Assert.AreEqual(new Rect(rtl ? 148 : 4, 86, 48, 6), horizontal.Geometry().Thumb);
        view.ScrollTo(150, 100);
        ui.RunUntilIdle();
        Assert.AreEqual(new Rect(rtl ? 0 : 196, 26, 4, 24), vertical.Geometry().Thumb);
        Assert.AreEqual(new Rect(rtl ? 112 : 40, 86, 48, 6), horizontal.Geometry().Thumb);
        view.ScrollTo(view.MaxScrollOffset);
        ui.RunUntilIdle();
        Assert.AreEqual(98, vertical.Geometry().Thumb.Bottom);
        Assert.AreEqual(rtl ? 4 : 148, horizontal.Geometry().Thumb.X);
    }

    [TestMethod]
    public void ContentAndViewportChangesClampTheThumbWithoutRequiringAScroll()
    {
        var height = new Signal<float>(180);
        var view = ScrollView(Stack().Height(() => height.Value)).ScrollBars(false);
        var bar = MaterialUI.NonInteractiveScrollbar(view, isFadeEnabled: false);
        using var ui = UITest.Mount(() => Stack(view, bar).AlignItems(Align.Stretch), new Size(320, 200));
        Assert.AreEqual(default, bar.Geometry().Track);
        height.Value = 201;
        ui.RunUntilIdle();
        Assert.AreEqual(176.4f, bar.Geometry().Thumb.Height, .001f, "90 percent of the track");
        height.Value = 12000;
        ui.RunUntilIdle();
        Assert.AreEqual(24, bar.Geometry().Thumb.Height);
        ui.Window.Resize(new Size(320, 28), 1);
        ui.RunUntilIdle();
        Assert.AreEqual(24, bar.Geometry().Thumb.Height, "the minimum still fits the track");
        ui.Window.Resize(new Size(320, 27), 1);
        ui.RunUntilIdle();
        Assert.AreEqual(default, bar.Geometry().Track);
    }

    [TestMethod]
    public void DraggingOnTheThumbStillPansTheListAndNeverFocusesASecondControl()
    {
        var view = ScrollView(Stack().Height(900)).ScrollBars(false);
        var bar = MaterialUI.NonInteractiveScrollbar(view, isFadeEnabled: false, thickness: 12);
        using var ui = UITest.Mount(() => Stack(view, bar).AlignItems(Align.Stretch), new Size(320, 360));
        Assert.AreEqual(1, bar.FadeAlpha);
        Assert.IsFalse(bar.IsFocusable);
        ui.Window.TouchDown(new Point(313, 120));
        ui.Window.TouchMove(new Point(313, 35));
        ui.Window.TouchUp(new Point(313, 35));
        ui.RunUntilIdle();
        Assert.AreEqual(85, view.ScrollOffset.Y, .1f, "the gesture went to the scroller below");
        Assert.IsFalse(bar.IsFocused);
    }

    [TestMethod]
    public void TheLastMovementOnThisAxisRestartsTheDelayAndInterruptsAFade()
    {
        var view = ScrollView(Stack().Width(600).Height(1200), ScrollAxes.Both).ScrollBars(false);
        var bar = MaterialUI.NonInteractiveScrollbar(view);
        using var ui = UITest.Mount(() => Stack(view, bar).AlignItems(Align.Stretch), new Size(300, 400));
        ui.Host.Clock.ReducesMotion = false;
        Assert.AreEqual(0, bar.FadeAlpha);
        view.ScrollTo(60, 0);
        ui.RunUntilIdle();
        Assert.AreEqual(0, bar.FadeAlpha, "horizontal movement alone leaves the vertical bar hidden");
        view.ScrollTo(60, 120);
        ui.RunUntilIdle();
        Assert.AreEqual(1, bar.FadeAlpha);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        view.ScrollTo(60, 140);
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(310));
        Assert.AreEqual(1, bar.FadeAlpha, "the idle interval restarted");
        view.ScrollTo(80, 140);
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(200));
        Assert.IsTrue(bar.FadeAlpha is > 0 and < 1, "horizontal motion did not reset the delay");
        view.ScrollTo(80, 110);
        ui.RunUntilIdle();
        Assert.AreEqual(1, bar.FadeAlpha);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(720));
        Assert.AreEqual(0, bar.FadeAlpha);
        Assert.IsFalse(ui.Window.FramePending);
    }

    [TestMethod]
    public void RestoringAPageDoesNotFlashItsScrollbarOrKeepTheOldWake()
    {
        var view = ScrollView(Stack().Height(1400)).ScrollBars(false);
        var visible = new Signal<bool>(true);
        var bar = MaterialUI.NonInteractiveScrollbar(view);
        using var ui = UITest.Mount(() => Stack(view, Show(() => visible.Value, () => bar)).AlignItems(Align.Stretch),
            new Size(300, 400));
        ui.Host.Clock.ReducesMotion = true;
        view.ScrollTo(0, 120);
        ui.RunUntilIdle();
        Assert.AreEqual(1, bar.FadeAlpha);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(230));
        visible.Value = false;
        ui.RunUntilIdle();
        visible.Value = true;
        ui.RunUntilIdle();
        Assert.AreEqual(0, bar.FadeAlpha);
        view.ScrollTo(0, 200);
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(260));
        Assert.AreEqual(1, bar.FadeAlpha);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(190));
        Assert.AreEqual(0, bar.FadeAlpha, "reduced motion keeps the delay and skips the fade");
        Assert.IsFalse(ui.Window.FramePending);
    }
}

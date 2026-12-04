using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialDockedToolbarTests
{
    [TestMethod]
    public void DockedToolbarKeepsTargetsUsableAndActionsKeyboardReachableWhenNarrow()
    {
        int invoked = 0;
        int firstInvoked = 0, lastInvoked = 0;
        Node first = MaterialButton.Filled("First", () => { invoked++; firstInvoked++; });
        Node middle = MaterialButton.Filled("Second", () => invoked++);
        Node third = MaterialButton.Filled("Third", () => { invoked++; lastInvoked++; });
        ScrollViewNode toolbar = (ScrollViewNode)MaterialDockedToolbar.Standard(first, middle, third);
        using var ui = UITest.Mount(() => Column(Spacer().Grow(), toolbar), new Size(180, 100));

        var semantics = ui.FindAccessible(SemanticRole.Toolbar, "Toolbar");
        Assert.AreEqual(64, semantics.Bounds.Height, .1f);
        Assert.AreEqual(180, semantics.Bounds.Width, .1f);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "First").Bounds.Width >= 48);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, "Third").Bounds.Width >= 48);
        ui.Press(Key.Tab);
        Assert.AreSame(first, ui.Host.FocusedNode, "Tab skips the toolbar's non-action scrolling viewport");
        ui.Press(Key.Enter);
        Assert.AreEqual(1, firstInvoked, "Enter invokes the first action callback");

        ui.Press(Key.Tab);
        Assert.AreSame(middle, ui.Host.FocusedNode);
        ui.Press(Key.Tab);
        Assert.AreSame(third, ui.Host.FocusedNode);
        Rect visible = new(third.Bounds.X - toolbar.ScrollOffset.X, third.Bounds.Y,
            third.Bounds.Width, third.Bounds.Height);
        Assert.IsTrue(visible.Left >= toolbar.Bounds.Left && visible.Right <= toolbar.Bounds.Right,
            $"Tab reveals the final action: action={visible}, viewport={toolbar.Bounds}, offset={toolbar.ScrollOffset.X}");
        ui.Press(Key.Enter);
        Assert.AreEqual(1, lastInvoked, "Enter invokes the revealed final action callback");
    }

    [TestMethod]
    public void DockedToolbarArrowsMirrorInRtlAndSkipDisabledActions()
    {
        int lastCalls = 0;
        Node first = MaterialButton.Filled("First", static () => { });
        Node disabled = MaterialButton.Filled("Disabled", static () => { }).Enabled(false);
        Node last = MaterialButton.Filled("Last", () => lastCalls++);
        ScrollViewNode toolbar = (ScrollViewNode)MaterialDockedToolbar.Standard(first, disabled, last);
        using var ui = UITest.Mount(() => Column(toolbar).Direction(LayoutDirection.RightToLeft), new Size(180, 80));
        ui.Press(Key.Tab);
        Assert.AreSame(first, ui.Host.FocusedNode);
        ui.Press(Key.FromNamed(NamedKey.ArrowLeft));
        Assert.AreSame(last, ui.Host.FocusedNode, "RTL left advances to the next logical enabled action");
        Rect visible = UITest.BoundsOf(last);
        Rect viewport = UITest.BoundsOf(toolbar);
        Assert.IsTrue(visible.Left >= viewport.Left - .5f && visible.Right <= viewport.Right + .5f,
            $"RTL arrow reveals final action: action={visible}, viewport={viewport}");
        Point click = new(visible.X + visible.Width / 2, visible.Y + visible.Height / 2);
        ui.Window.Move(click); ui.Window.Down(click); ui.Window.Up(click);
        Assert.AreEqual(1, lastCalls, "the revealed final action can be clicked in world coordinates");
        ui.Press(Key.Enter);
        Assert.AreEqual(2, lastCalls);
    }

    [TestMethod]
    public void StandardAndVibrantUseTheirContainerPalettePixels()
    {
        foreach ((bool vibrant, ColorToken token) in new[]
        {
            (false, MaterialColors.SurfaceContainer), (true, MaterialColors.PrimaryContainer),
        })
        {
            Node toolbar = vibrant ? MaterialDockedToolbar.Vibrant() : MaterialDockedToolbar.Standard();
            using var ui = UITest.Mount(() => Column(toolbar).Theme(MaterialTheme.Light), new Size(180, 80));
            Pixel actual = ui.Capture()[8, 8];
            Pixel expected = Pixel.Of(MaterialTheme.Light.Get(token));
            Assert.IsTrue(Pixel.Distance(actual, expected) <= 2,
                $"vibrant={vibrant}, expected={expected}, actual={actual}");
        }
    }

    [TestMethod]
    public void ActionPressStillChangesPixelsWithReducedMotion()
    {
        AppTheme.ReducesMotion = true;
        Node action = MaterialButton.Filled("Press", static () => { });
        using var ui = UITest.Mount(() => Column(MaterialDockedToolbar.Standard(action)), new Size(220, 80));
        Image resting = ui.Capture();
        Point point = UITest.CenterOf(action);
        ui.Window.Move(point); ui.Window.Down(point); ui.RunUntilIdle();
        Assert.IsTrue(action.IsPressed);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(120));
        Image pressed = ui.Capture();
        Assert.IsGreaterThan(0, ImageComparison.Compare(resting, pressed, 0).DifferentPixels);
        ui.Window.Up(point);
        AppTheme.ReducesMotion = null;
    }
}

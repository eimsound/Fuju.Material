using Fuju.Accessibility;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialTooltipTests
{
    private Design _previousDesign = null!;

    [TestInitialize]
    public void Initialize()
    {
        _previousDesign = AppTheme.Design;
        MaterialDesign.Install();
    }

    [TestCleanup]
    public void Cleanup()
    {
        AppTheme.ReducesMotion = null;
        AppTheme.Design = _previousDesign;
    }

    [TestMethod]
    public void HoverOpensAfterDelayAndLeavingClosesTooltip()
    {
        Node owner = null!;
        using UITest ui = UITest.Mount(() => Column(Spacer().Height(40), owner = MaterialUI.TextButton("Tip", () => { }).ToolTip("A helpful label"))
            .Theme(MaterialTheme.Light), new Size(360, 180));

        Point center = UITest.CenterOf(owner);
        ui.Window.Move(center);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(799));
        Assert.IsEmpty(ui.Window.Popups);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        ToolTipBehaviour behavior = ToolTipBehaviour.Of(owner)!;
        Assert.IsTrue(behavior.IsOpen);
        Assert.HasCount(1, ui.Window.Popups);
        Assert.AreEqual(SemanticRole.Tooltip, ui.FindAccessible(SemanticRole.Tooltip).Role);
        Rect bounds = ui.Window.Popups[0].Placement.Bounds;
        Assert.IsGreaterThanOrEqualTo(40, bounds.Width);
        Assert.IsGreaterThanOrEqualTo(20, bounds.Height);
        Assert.IsLessThanOrEqualTo(200, bounds.Width);

        ui.Window.Move(new Point(350, 170));
        ui.RunUntilIdle();
        Assert.IsFalse(behavior.IsOpen);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.IsEmpty(ui.Window.Popups, "the tooltip leaves once it has scaled and faded out");
    }

    [TestMethod]
    public void ThePlainTooltipWindowLeavesThePointerOverItsOwner()
    {
        Node owner = null!;
        using UITest ui = UITest.Mount(() => Column(Spacer().Height(40), owner = MaterialUI.TextButton("Tip", () => { }).ToolTip("A helpful label"))
            .Theme(MaterialTheme.Light), new Size(360, 180));
        Point center = UITest.CenterOf(owner);
        ui.Window.Move(center);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(900));
        Assert.IsTrue(ToolTipBehaviour.Of(owner)!.IsOpen);
        Assert.HasCount(1, ui.Window.Popups);
        TestPopup popup = ui.Window.Popups[0];

        // The platform reports the pointer's leave of the owner before its enter of the popup. A popup window that
        // reaches the pointer therefore closes the tooltip on its own first frame and reopens it a hover delay later,
        // which is the flash a pointer leaves on. The window is the surface grown by the shadow margin.
        Rect window = new(popup.Origin.X, popup.Origin.Y, popup.Size.Width * popup.Scale, popup.Size.Height * popup.Scale);
        Point pointer = ui.Window.ToScreen(center);
        Assert.IsFalse(window.Contains(pointer), $"the tooltip's window {window} must not cover the pointer {pointer}");
    }

    [TestMethod]
    public void OutlinedButtonShowsThePlainTooltipLikeTheGalleryExample()
    {
        Node owner = null!;
        using var ui = UITest.Mount(() => Column(
                owner = MaterialUI.OutlinedButton("Hover for a plain tooltip", static () => { })
                    .ToolTip("Saves the current draft"))
            .Theme(MaterialTheme.Light), new Size(360, 180));
        ui.Window.Move(UITest.CenterOf(owner));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(900));
        ToolTipBehaviour behaviour = ToolTipBehaviour.Of(owner)!;
        Assert.IsTrue(behaviour.IsOpen, "the outlined button opens its plain tooltip");
        Assert.HasCount(1, ui.Window.Popups);
    }

    [TestMethod]
    public void KeyboardFocusOpensTooltipWithoutTakingFocusInRtlNarrowWindow()
    {
        Node owner = null!;
        using UITest ui = UITest.Mount(() => Column(owner = MaterialUI.TextButton("Tip", () => { }).ToolTip("A long helpful label that wraps at the viewport edge"))
            .Direction(LayoutDirection.RightToLeft).Theme(MaterialTheme.Light), new Size(112, 120));

        Assert.IsTrue(ui.Window.Tab());
        ui.AdvanceTime(TimeSpan.FromMilliseconds(900));
        ToolTipBehaviour behavior = ToolTipBehaviour.Of(owner)!;
        Assert.IsTrue(behavior.IsOpen);
        Assert.HasCount(1, ui.Window.Popups);
        Assert.IsTrue(ReferenceEquals(owner, ui.Host.FocusedNode));
        Assert.IsFalse(ui.Press(Key.Escape), "the current Tooltip behavior does not handle Escape");
        Assert.IsTrue(behavior.IsOpen, "Escape currently leaves the tooltip open");
    }

    [TestMethod]
    public void ReducedMotionTooltipSurfaceHasMaterialSizeAndInverseSurfacePixelsInBothThemes()
    {
        AppTheme.ReducesMotion = true;
        AssertSurface(MaterialTheme.Light, "Tip", 40, 200);
        AssertSurface(MaterialTheme.Light, "A deliberately long tooltip label that must wrap and stay within the Material plain tooltip maximum width", 40, 200);
        AssertSurface(MaterialTheme.Dark, "Tip", 40, 200);
        AssertSurface(MaterialTheme.Dark, "A deliberately long tooltip label that must wrap and stay within the Material plain tooltip maximum width", 40, 200);
    }

    private static void AssertSurface(Theme theme, string text, float minWidth, float maxWidth)
    {
        Node owner = null!;
        using UITest ui = UITest.Mount(() => Column(owner = MaterialUI.TextButton("Tip", () => { }).ToolTip(text))
            .Theme(theme), new Size(360, 180));
        Point center = UITest.CenterOf(owner);
        ui.Window.Move(center);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(900));
        ToolTipBehaviour behavior = ToolTipBehaviour.Of(owner)!;
        Assert.IsInstanceOfType(AppTheme.Design.Popups, typeof(MaterialPopupPresenter));
        Assert.IsTrue(behavior.IsOpen);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500)); // settle any tooltip entry transform
        WindowHost popupHost = behavior.Popup.Popup!;
        Node surface = popupHost.Root!;
        Rect surfaceBounds = UITest.BoundsOf(surface);
        Assert.IsGreaterThanOrEqualTo(minWidth, surfaceBounds.Width);
        Assert.IsGreaterThanOrEqualTo(24, surfaceBounds.Height);
        Assert.IsLessThanOrEqualTo(maxWidth, surfaceBounds.Width);

        Image capture = ui.Window.Popups[0].TestRenderer.Capture();
        Pixel expected = Pixel.Of(theme.Get(MaterialColors.InverseSurface));
        int matchingPixels = 0;
        for (int y = 0; y < capture.Height; y++)
            for (int x = 0; x < capture.Width; x++)
                if (capture[x, y] == expected)
                    matchingPixels++;
        Assert.IsGreaterThan(0, matchingPixels, $"surface pixel {expected} should appear in tooltip capture");
    }


    [TestMethod]
    public void ThePlainTooltipScalesAndFadesInAsAnimateTooltipDoes()
    {
        Node owner = null!;
        using UITest ui = UITest.Mount(() => Column(Spacer().Height(40), owner = MaterialUI.TextButton("Tip", () => { }).ToolTip("A helpful label"))
            .Theme(MaterialTheme.Light), new Size(360, 180));
        ui.Window.Move(UITest.CenterOf(owner));
        for (int i = 0; i < 100 && ui.Window.Popups.Count == 0; i++)
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.HasCount(1, ui.Window.Popups);
        TestPopup popup = ui.Window.Popups[0];
        Size size = popup.Placement.Bounds.Size;
        byte entering = popup.TestRenderer.Capture()[(int)(size.Width / 2), 2].A;
        Assert.IsLessThan((byte)255, entering, "the tooltip fades in");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual((byte)255, popup.TestRenderer.Capture()[(int)(size.Width / 2), 2].A);
    }
}

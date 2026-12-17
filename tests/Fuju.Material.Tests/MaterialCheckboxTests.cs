using Fuju.Accessibility;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialCheckboxTests
{
    [TestMethod]
    public void AThreeStateCheckboxTurnsOnUnlessItIsOnAndExposesMixedState()
    {
        var value = new Signal<bool?>(null);
        MaterialCheckboxNode control = MaterialUI.Checkbox(() => value.Value, v => value.Value = v, "All items");
        using var ui = UITest.Mount(() => Column(control), new Size(200, 100));
        Assert.AreEqual(48, UITest.BoundsOf(control).Height);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.CheckBox, "All items").IsMixed);
        ui.Click(control);
        Assert.AreEqual(true, value.Value, "a click on an indeterminate checkbox checks it");
        Assert.AreEqual(true, ui.FindAccessible(SemanticRole.CheckBox, "All items").Toggled);
        ui.Click(control);
        Assert.AreEqual(false, value.Value, "a click on a checked one unchecks it");
        ui.Click(control);
        Assert.AreEqual(true, value.Value, "and a click never asks for the indeterminate state");
        Assert.IsTrue(ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.CheckBox, "All items"), SemanticAction.Click));
        Assert.AreEqual(false, value.Value, "assistive technology's click does what the pointer's does");
        Assert.IsTrue(control.Focus());
        ui.Press(Fuju.Key.Space);
        Assert.AreEqual(true, value.Value, "Space activates the focused checkbox");
    }

    [TestMethod]
    public void ATriStateCheckboxLeavesTheClickToItsCaller()
    {
        var first = new Signal<bool>(true);
        var second = new Signal<bool>(false);
        int clicks = 0;
        MaterialCheckboxNode parent = MaterialUI.TriStateCheckbox(
            () => first.Value == second.Value ? first.Value : null,
            () =>
            {
                clicks++;
                bool all = !(first.Value && second.Value);
                first.Value = all;
                second.Value = all;
            },
            "All items");
        using var ui = UITest.Mount(() => Column(parent), new Size(200, 100));
        Assert.IsTrue(ui.FindAccessible(SemanticRole.CheckBox, "All items").IsMixed);

        ui.Click(parent);
        Assert.AreEqual(1, clicks);
        Assert.IsTrue(first.Value && second.Value, "the caller's click set both children");
        Assert.AreEqual(true, ui.FindAccessible(SemanticRole.CheckBox, "All items").Toggled);

        ui.Click(parent);
        Assert.AreEqual(2, clicks);
        Assert.IsFalse(first.Value || second.Value);
    }

    [TestMethod]
    public void EnterTogglesACheckboxAsSpaceDoes()
    {
        var value = new Signal<bool>(false);
        MaterialCheckboxNode control = MaterialUI.Checkbox(() => value.Value, v => value.Value = v, "Option");
        using var ui = UITest.Mount(() => Column(control), new Size(200, 100));
        Assert.IsTrue(control.Focus());
        ui.Press(Fuju.Key.Enter);
        Assert.IsTrue(value.Value, "Enter checks the focused checkbox");
        ui.Press(Fuju.Key.Space);
        Assert.IsFalse(value.Value, "and Space unchecks it");
    }

    [TestMethod]
    public void TheBoxIsTwentyPixelsWithTheMarkInTheCheckedColourWhenDisabledToo()
    {
        MaterialCheckboxNode off = MaterialUI.Checkbox(static () => false, static _ => { });
        MaterialCheckboxNode on = MaterialUI.Checkbox(static () => true, static _ => { });
        Color surface = MaterialTheme.Light.Get(MaterialColors.Surface);
        UITest ui = UITest.Mount(
            () => Column(off, on).Background(surface).Theme(MaterialTheme.Light), new Size(120, 200));
        ui.RunUntilIdle();
        Image shot = ui.Capture();

        Pixel primary = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary));
        Pixel outline = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OnSurfaceVariant));
        Pixel onPrimary = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OnPrimary));
        Pixel bare = Pixel.Of(surface);

        // Source: Checkbox.kt, CheckboxSize: 20 dp, so the box runs ten pixels either side of the centre.
        (int x, int y) = Centre(on);
        Assert.IsLessThan(3, Pixel.Distance(shot[x - 9, y - 8], primary), "the checked box reaches ten pixels out");
        Assert.IsLessThan(3, Pixel.Distance(shot[x + 8, y + 8], primary));
        Assert.IsLessThan(3, Pixel.Distance(shot[x - 12, y], bare), "and no further");

        (x, y) = Centre(off);
        Assert.IsLessThan(3, Pixel.Distance(shot[x - 9, y], outline), "the unchecked border is the box's outer two pixels");
        Assert.IsLessThan(3, Pixel.Distance(shot[x + 8, y], outline));
        Assert.IsLessThan(3, Pixel.Distance(shot[x - 7, y], bare), "around an empty box");
        Assert.IsLessThan(3, Pixel.Distance(shot[x - 12, y], bare));

        // Source: Checkbox.kt, drawCheck: the check starts a fifth of the way in, at half the height, and turns at
        // (0.4, 0.7).
        (x, y) = Centre(on);
        Assert.IsLessThan(40, Pixel.Distance(shot[x - 5, y + 1], onPrimary), "the check starts at a fifth of the box");
        Assert.IsLessThan(40, Pixel.Distance(shot[x - 2, y + 3], onPrimary), "and turns at 0.4 by 0.7");

        // Source: Checkbox.kt, CheckboxColors.checkmarkColor(state): the mark of a disabled checked box keeps OnPrimary.
        // The dark scheme tells that role from the surface's.
        ui.Dispose();
        MaterialCheckboxNode dark = MaterialUI.Checkbox(static () => true, static _ => { }).Enabled(false);
        using var second = UITest.Mount(
            () => Column(dark).Background(MaterialTheme.Dark.Get(MaterialColors.Surface)).Theme(MaterialTheme.Dark),
            new Size(120, 80));
        second.RunUntilIdle();
        (x, y) = Centre(dark);
        Assert.IsLessThan(12,
            Pixel.Distance(second.Capture()[x - 2, y + 3], Pixel.Of(MaterialTheme.Dark.Get(MaterialColors.OnPrimary))),
            "a disabled box keeps the mark's colour");
    }

    [TestMethod]
    public void TheStateLayerIsACircleAndAPressAddsARippleToIt()
    {
        var value = new Signal<bool>(false);
        MaterialCheckboxNode control = MaterialUI.Checkbox(() => value.Value, v => value.Value = v, "Option");
        Color surface = MaterialTheme.Light.Get(MaterialColors.Surface);
        using var ui = UITest.Mount(
            () => Column(control).Background(surface).Theme(MaterialTheme.Light), new Size(200, 100));
        ui.RunUntilIdle();
        (int x, int y) = Centre(control);
        Rect bounds = UITest.BoundsOf(control);
        var overLabel = new Point(bounds.Right - 10, bounds.Y + 24);
        Pixel bare = Pixel.Of(surface);

        ui.Window.Move(overLabel);
        ui.RunAnimations();
        Image hovered = ui.Capture();
        Assert.IsGreaterThan(3, Pixel.Distance(hovered[x - 15, y], bare), "the hover layer is drawn around the box");
        // Source: Checkbox.kt, CheckboxImpl: the ripple is unbounded with radius StateLayerSize / 2, so the layer is a
        // circle; the rounded square is the focus ring's shape only. This point is inside that square, outside the circle.
        Assert.IsLessThan(3, Pixel.Distance(hovered[x - 16, y - 16], bare), "the layer is a circle of radius 20");

        ui.Window.Down(overLabel);
        ui.RunAnimations();
        Image pressed = ui.Capture();
        Assert.IsGreaterThan(3, Pixel.Distance(pressed[x - 15, y], hovered[x - 15, y]),
            "a press anywhere on the row adds a ripple around the box");
        Assert.IsLessThan(3, Pixel.Distance(pressed[x - 16, y - 16], bare), "inside the same circle");
        ui.Window.Up(overLabel);
        ui.RunAnimations();
        Assert.IsTrue(value.Value);
    }

    [TestMethod]
    public void AnIdleCheckboxKeepsItsMarkDuringTheUncheckFade()
    {
        var value = new Signal<bool?>(null);
        MaterialCheckboxNode control = MaterialUI.Checkbox(() => value.Value, v => value.Value = v, "Option");
        using var ui = UITest.Mount(() => Column(control).Theme(MaterialTheme.Light), new Size(200, 100));
        ui.AdvanceTime(TimeSpan.FromSeconds(5));
        (int x, int y) = Centre(control);
        value.Value = false;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
        Image early = ui.Capture();
        Assert.IsTrue(Pixel.Distance(early[x, y], early[x, y + 4]) > 5, "the line fades with the box");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        Image late = ui.Capture();
        Assert.AreEqual(late[x, y], late[x, y + 4], "the delayed snap removes the mark");
    }

    [TestMethod]
    public void TheBoxFadesInAndAnUncheckedBoxGoesStraightToTheIndeterminateLine()
    {
        var value = new Signal<bool?>(false);
        MaterialCheckboxNode control = MaterialUI.Checkbox(() => value.Value, v => value.Value = v, "Option");
        Color surface = MaterialTheme.Light.Get(MaterialColors.Surface);
        using var ui = UITest.Mount(
            () => Column(control).Background(surface).Theme(MaterialTheme.Light), new Size(200, 100));
        ui.RunUntilIdle();
        (int x, int y) = Centre(control);
        Pixel primary = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary));
        Pixel bare = Pixel.Of(surface);

        value.Value = null;
        for (int frame = 0; frame < 3; frame++)
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Image early = ui.Capture();

        // Source: Checkbox.kt, CheckboxImpl, animateColorAsState: the box's colour is on its way, not there.
        Pixel box = early[x - 6, y - 6];
        Assert.IsGreaterThan(3, Pixel.Distance(box, bare), "the box has started to fill");
        Assert.IsGreaterThan(3, Pixel.Distance(box, primary), "and has not arrived");

        // Source: Checkbox.kt, checkCenterGravitationShiftFraction, snap() from Off: the mark is drawn as the line from
        // its first frame, so nothing of it is below the centre row, where a check's corner would be.
        for (int row = y + 2; row <= y + 6; row++)
            for (int column = x - 7; column <= x + 7; column++)
                Assert.IsLessThan(3, Pixel.Distance(early[column, row], box),
                    $"the mark does not pass through ({column - x}, {row - y}) on its way to the line");

        ui.RunAnimations();
        Assert.IsLessThan(3, Pixel.Distance(ui.Capture()[x - 6, y - 6], primary), "the box ends in the primary role");
    }

    [TestMethod]
    public void TheInsetRingIsARoundedSquareAroundTheCircularLayer()
    {
        using InsetFocusRing ring = InsetFocusRing.Use();
        var value = new Signal<bool>(false);
        MaterialCheckboxNode control = MaterialUI.Checkbox(() => value.Value, v => value.Value = v, "Option");
        Color surface = MaterialTheme.Light.Get(MaterialColors.Surface);
        using var ui = UITest.Mount(
            () => Column(control).Background(surface).Theme(MaterialTheme.Light), new Size(200, 100));
        ui.RunUntilIdle();
        ui.Tab();
        ui.RunAnimations();
        (int x, int y) = Centre(control);
        Image shot = ui.Capture();
        Pixel outer = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Secondary));

        // Source: Checkbox.kt, CheckboxImpl, focusRingShape = RoundedCornerShape(25).
        Assert.IsLessThan(3, Pixel.Distance(shot[x - 20, y], outer), "the ring runs along the layer's edge");
        Assert.IsLessThan(40, Pixel.Distance(shot[x - 17, y - 17], outer),
            "and turns a corner a circle of radius 20 would not reach");
    }

    private static (int X, int Y) Centre(Node checkbox)
    {
        Rect bounds = UITest.BoundsOf(checkbox);
        return ((int)bounds.X + 24, (int)bounds.Y + 24);
    }

    [TestMethod]
    public void DisabledCheckboxIgnoresPointerActivation()
    {
        var value = new Signal<bool>(false);
        MaterialCheckboxNode control = MaterialUI.Checkbox(() => value.Value, v => value.Value = v, "Disabled").Enabled(false);
        using var ui = UITest.Mount(() => Column(control), new Size(200, 100));
        ui.Click(control);
        Assert.IsFalse(value.Value);
    }

    private static bool Paints(Image shot, Rect bounds, Pixel colour)
    {
        for (int x = (int)bounds.X; x < (int)bounds.Right; x++)
            for (int y = (int)bounds.Y; y < (int)bounds.Bottom; y++)
                if (Pixel.Distance(colour, shot[x, y]) < 20)
                    return true;
        return false;
    }

    [TestMethod]
    public void AnInvalidCheckboxPaintsTheErrorRolesAndSaysSo()
    {
        var value = new Signal<bool>(false);
        MaterialCheckboxNode valid = MaterialUI.Checkbox(() => value.Value, v => value.Value = v, "Valid");
        MaterialCheckboxNode invalid = MaterialUI.Checkbox(() => value.Value, v => value.Value = v, "Invalid").Invalid();
        using var ui = UITest.Mount(() => Column(valid, invalid).Theme(MaterialTheme.Light), new Size(200, 160));
        ui.RunUntilIdle();

        Image shot = ui.Capture();
        Pixel error = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Error));
        Assert.IsTrue(Paints(shot, UITest.BoundsOf(invalid), error), "an invalid checkbox draws its outline in the error role");
        Assert.IsFalse(Paints(shot, UITest.BoundsOf(valid), error), "a valid one draws it in the on-surface-variant role");

        Assert.IsTrue(ui.FindAccessible(SemanticRole.CheckBox, "Invalid").IsInvalid, "and it is announced as invalid");
        Assert.IsFalse(ui.FindAccessible(SemanticRole.CheckBox, "Valid").IsInvalid, "while a valid one is not");
    }
}

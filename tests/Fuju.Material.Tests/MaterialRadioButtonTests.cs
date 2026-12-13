using Fuju.Accessibility;
using Fuju.Controls;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialRadioButtonTests
{
    [TestMethod]
    public void GroupSelectionAndAccessibleRoleFollowBoundState()
    {
        var selected = new Signal<int>(0);
        var group = new RadioGroup();
        RowLayout first = MaterialUI.RadioButtonInGroup(group, () => selected.Value == 0, () => selected.Value = 0, "First");
        RowLayout second = MaterialUI.RadioButtonInGroup(group, () => selected.Value == 1, () => selected.Value = 1, "Second");
        using var ui = UITest.Mount(() => Column(first, second), new Size(200, 150));
        Assert.AreEqual(true, ui.FindAccessible(SemanticRole.RadioButton, "First").Toggled);
        ui.Click(second);
        Assert.AreEqual(1, selected.Value);
        Assert.AreEqual(true, ui.FindAccessible(SemanticRole.RadioButton, "Second").Toggled);
        Assert.IsTrue(ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.RadioButton, "First"), SemanticAction.Click));
        Assert.AreEqual(0, selected.Value);
        Assert.IsTrue(first.Focus());
        ui.Press(Fuju.Key.ArrowRight);
        Assert.AreEqual(1, selected.Value, "the radio group arrows move selection");
    }

    [TestMethod]
    public void EnterSelectsARadioButtonAloneAndInAGroup()
    {
        var alone = new Signal<bool>(false);
        var selected = new Signal<int>(0);
        var group = new RadioGroup();
        RowLayout single = MaterialUI.RadioButton(() => alone.Value, () => alone.Value = true, "Alone");
        RowLayout first = MaterialUI.RadioButtonInGroup(group, () => selected.Value == 0, () => selected.Value = 0, "First");
        RowLayout second = MaterialUI.RadioButtonInGroup(group, () => selected.Value == 1, () => selected.Value = 1, "Second");
        using var ui = UITest.Mount(() => Column(single, first, second), new Size(200, 200));

        // Source: Clickable.kt, KeyEvent.isEnter: a selectable takes Enter as it takes Space.
        Assert.IsTrue(single.Focus());
        ui.Press(Fuju.Key.Enter);
        Assert.IsTrue(alone.Value, "Enter selects a radio button");

        Assert.IsTrue(second.Focus());
        ui.Press(Fuju.Key.Enter);
        Assert.AreEqual(1, selected.Value, "and one in a group");
    }

    [TestMethod]
    public void TheIndicationIsInTheContentColourAndAPressAddsARipple()
    {
        var selected = new Signal<bool>(true);
        RowLayout radio = MaterialUI.RadioButton(() => selected.Value, () => selected.Value = true, "Option");
        Color surface = MaterialTheme.Light.Get(MaterialColors.Surface);
        using var ui = UITest.Mount(
            () => Column(radio).Background(surface).Theme(MaterialTheme.Light), new Size(200, 100));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(radio);
        int x = (int)bounds.X + 24, y = (int)bounds.Y + 24;
        var overLabel = new Point(bounds.Right - 10, bounds.Y + 24);

        ui.Window.Move(overLabel);
        ui.RunAnimations();
        Image hovered = ui.Capture();
        // Source: RadioButton.kt, RadioButtonImpl: the ripple is given no colour, so it takes the content colour, not
        // the selected radio's primary.
        Color content = MaterialTheme.Light.Get(MaterialColors.OnSurface);
        Pixel expected = Pixel.Of(new Color(
            (content.R * 0.08f) + (surface.R * 0.92f),
            (content.G * 0.08f) + (surface.G * 0.92f),
            (content.B * 0.08f) + (surface.B * 0.92f), 1));
        Assert.IsLessThan(2, Pixel.Distance(hovered[x - 15, y], expected), "the hover layer is the content colour at 8%");
        Assert.IsLessThan(2, Pixel.Distance(hovered[x - 16, y - 16], Pixel.Of(surface)), "in a circle of radius 20");

        ui.Window.Down(overLabel);
        ui.RunAnimations();
        Assert.IsGreaterThan(3, Pixel.Distance(ui.Capture()[x - 15, y], hovered[x - 15, y]),
            "a press anywhere on the row adds a ripple around the circle");
        ui.Window.Up(overLabel);
    }

    [TestMethod]
    public void TheCircleFadesToItsSelectedColour()
    {
        var selected = new Signal<bool>(false);
        RowLayout radio = MaterialUI.RadioButton(() => selected.Value, () => selected.Value = true, "Option");
        Color surface = MaterialTheme.Light.Get(MaterialColors.Surface);
        using var ui = UITest.Mount(
            () => Column(radio).Background(surface).Theme(MaterialTheme.Light), new Size(200, 100));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(radio);
        int x = (int)bounds.X + 24, y = (int)bounds.Y + 24;
        Pixel primary = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary));
        Pixel resting = ui.Capture()[x - 9, y];

        selected.Value = true;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        // Source: RadioButton.kt, RadioButtonImpl, animateColorAsState(color, DefaultEffects).
        Pixel early = ui.Capture()[x - 9, y];
        Assert.IsGreaterThan(3, Pixel.Distance(early, resting), "the circle has left the unselected colour");
        Assert.IsGreaterThan(3, Pixel.Distance(early, primary), "and has not reached the selected one");

        ui.RunAnimations();
        Assert.IsLessThan(3, Pixel.Distance(ui.Capture()[x - 9, y], primary));
    }
}

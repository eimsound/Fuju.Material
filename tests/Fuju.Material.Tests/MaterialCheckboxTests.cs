using Fuju.Accessibility;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialCheckboxTests
{
    [TestMethod]
    public void ThreeStateCheckboxCyclesAndExposesMixedState()
    {
        var value = new Signal<bool?>(null);
        MaterialCheckboxNode control = MaterialCheckbox.Create(() => value.Value, v => value.Value = v, "All items");
        using var ui = UITest.Mount(() => Column(control), new Size(200, 100));
        Assert.AreEqual(48, UITest.BoundsOf(control).Height);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.CheckBox, "All items").IsMixed);
        ui.Click(control);
        Assert.AreEqual(false, value.Value);
        ui.Click(control);
        Assert.AreEqual(true, value.Value);
        Assert.AreEqual(true, ui.FindAccessible(SemanticRole.CheckBox, "All items").Toggled);
        Assert.IsTrue(ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.CheckBox, "All items"), SemanticAction.Click));
        Assert.IsNull(value.Value);
        Assert.IsTrue(control.Focus());
        ui.Press(Fuju.Key.Enter);
        Assert.IsNull(value.Value, "Enter does not activate a checkbox");
        ui.Press(Fuju.Key.Space);
        Assert.IsFalse(value.Value, "Space activates the focused checkbox");
    }

    [TestMethod]
    public void DisabledCheckboxIgnoresPointerActivation()
    {
        var value = new Signal<bool>(false);
        MaterialCheckboxNode control = MaterialCheckbox.Create(() => value.Value, v => value.Value = v, "Disabled").Enabled(false);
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
        MaterialCheckboxNode valid = MaterialCheckbox.Create(() => value.Value, v => value.Value = v, "Valid");
        MaterialCheckboxNode invalid = MaterialCheckbox.Create(() => value.Value, v => value.Value = v, "Invalid").Invalid();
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

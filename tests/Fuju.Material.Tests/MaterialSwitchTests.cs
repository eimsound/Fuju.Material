using Fuju.Accessibility;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialSwitchTests
{
    [TestCleanup] public void Cleanup() => AppTheme.ReducesMotion = null;

    [TestMethod]
    public void SwitchTogglesAndMirrorsItsThumbInRtl()
    {
        var value = new Signal<bool>(false);
        RowLayout control = MaterialSwitch.WithIcon(() => value.Value, v => value.Value = v, "Wi-Fi");
        using var ui = UITest.Mount(() => Column(control).Direction(LayoutDirection.RightToLeft), new Size(200, 100));
        Node thumb = ui.FindByTestId("material-switch-thumb");
        float offLocalX = thumb.Bounds.X;
        float offWorldX = UITest.BoundsOf(thumb).X;
        Point center = UITest.CenterOf(control);
        Assert.AreEqual(48, UITest.BoundsOf(control).Height);
        Assert.AreEqual(SemanticRole.Switch, ui.FindAccessible(SemanticRole.Switch, "Wi-Fi").Role);
        ui.Window.Move(center);
        ui.Window.Down(center);
        float pressedLocalX = thumb.Bounds.X;
        float pressedWorldX = UITest.BoundsOf(thumb).X;
        ui.Window.Up(center);
        Assert.IsTrue(value.Value);
        var samples = new List<(float Local, float World)>();
        for (int i = 0; i < 64; i++)
        {
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            samples.Add((thumb.Bounds.X, UITest.BoundsOf(thumb).X));
        }
        float finalLocalX = thumb.Bounds.X;
        float finalWorldX = UITest.BoundsOf(thumb).X;
        Assert.AreEqual(offLocalX, pressedLocalX, 0.1f, "the pressed handle stays centered at its unchecked position in RTL");
        Assert.AreEqual(offWorldX, pressedWorldX, 0.1f, "the pressed handle stays centered in window coordinates in RTL");
        Assert.IsTrue(samples.Any(p => MathF.Abs(p.Local - offLocalX) > 0.1f), "the mounted window clock advances the thumb in RTL");
        Assert.AreEqual(offLocalX - 20, finalLocalX, 0.1f, "the selected thumb reaches the RTL start edge");
        Assert.AreEqual(offWorldX - 20, finalWorldX, 0.1f, "the selected thumb reaches the RTL start edge in window coordinates");
        Assert.IsTrue(ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Switch, "Wi-Fi"), SemanticAction.Click));
        Assert.IsFalse(value.Value, "assistive click toggles the switch");
    }

    [TestMethod]
    public void ToggleAnimatesThumbThroughIntermediateGeometry()
    {
        var value = new Signal<bool>(false);
        RowLayout control = MaterialSwitch.Create(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(control), new Size(120, 80));
        Node thumb = ui.FindByTestId("material-switch-thumb");
        float offLocalX = thumb.Bounds.X;
        float offWorldX = UITest.BoundsOf(thumb).X;
        Point center = UITest.CenterOf(control);

        ui.Window.Move(center);
        ui.Window.Down(center);
        float pressedLocalX = thumb.Bounds.X;
        float pressedWorldX = UITest.BoundsOf(thumb).X;
        ui.Window.Up(center);
        Assert.IsTrue(value.Value);
        var samples = new List<(float Local, float World)>();
        for (int i = 0; i < 64; i++)
        {
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            samples.Add((thumb.Bounds.X, UITest.BoundsOf(thumb).X));
        }
        float finalLocalX = thumb.Bounds.X;
        float finalWorldX = UITest.BoundsOf(thumb).X;
        Assert.IsTrue(samples.Any(p => MathF.Abs(p.Local - offLocalX) > 0.1f), "the mounted window clock advances the thumb between offsets");
        Assert.AreEqual(offLocalX + 20, finalLocalX, 0.1f, "the settled LTR handle geometry matches its selected offset");
        Assert.AreEqual(offWorldX + 20, finalWorldX, 0.1f, "the settled LTR handle geometry matches its selected offset in window coordinates");
        Assert.AreEqual(offLocalX, pressedLocalX, 0.1f, "the pressed handle remains centered at its unchecked position");
        Assert.AreEqual(offWorldX, pressedWorldX, 0.1f, "the pressed handle remains centered in window coordinates");
    }

    [TestMethod]
    public void SpaceTogglesSwitchAndEnterDoesNot()
    {
        var value = new Signal<bool>(false);
        RowLayout control = MaterialSwitch.Create(() => value.Value, v => value.Value = v, "Wi-Fi");
        using var ui = UITest.Mount(() => Column(control), new Size(200, 100));
        Assert.IsTrue(control.Focus());
        ui.Press(Fuju.Key.Enter);
        Assert.IsFalse(value.Value);
        ui.Press(Fuju.Key.Space);
        Assert.IsTrue(value.Value);
    }

    [TestMethod]
    public void ReducedMotionSnapsTheThumbToTheNewState()
    {
        AppTheme.ReducesMotion = true;
        var value = new Signal<bool>(false);
        RowLayout control = MaterialSwitch.Create(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(control), new Size(100, 80));
        Node thumb = ui.FindByTestId("material-switch-thumb");
        float offX = UITest.BoundsOf(thumb).X;
        ui.Click(control);
        Assert.IsTrue(value.Value);
        Assert.AreNotEqual(offX, UITest.BoundsOf(thumb).X, "reduced motion reaches the new thumb position without interpolation");
    }
}

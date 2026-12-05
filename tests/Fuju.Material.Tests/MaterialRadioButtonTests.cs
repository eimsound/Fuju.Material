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
}

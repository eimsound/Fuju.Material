using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialNavigationRailTests
{
    [TestMethod]
    public void RailExposesNamedSelectedDestinationsAndNavigatesByKeyboard()
    {
        var selected = new Signal<int>(0);
        MaterialNavigationRailEntry[] entries =
        [
            MaterialNavigationRailEntry.Destination("Overview"),
            MaterialNavigationRailEntry.GroupHeading("Library"),
            MaterialNavigationRailEntry.Destination("Components", isEnabled: false),
            MaterialNavigationRailEntry.Destination("Patterns"),
        ];
        Node rail = MaterialNavigationRail.Create(() => selected.Value, i => selected.Value = i, entries,
            MaterialNavigationRailMode.Expanded);

        using UITest ui = UITest.Mount(() => Row(rail), new Size(400, 500));
        Assert.AreEqual(SemanticRole.Navigation, ui.FindAccessible(SemanticRole.Navigation, "Primary navigation").Role);
        Assert.AreEqual(SemanticRole.Tab, ui.FindAccessible(SemanticRole.Tab, "Overview").Role);
        Assert.AreEqual(SemanticRole.Tab, ui.FindAccessible(SemanticRole.Tab, "Patterns").Role);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Components").IsDisabled);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Overview").Selected);
        Assert.IsFalse(ui.FindAccessible(SemanticRole.Tab, "Patterns").Selected);

        ui.Window.Press(Key.Tab);
        ui.Window.Press(Key.FromNamed(NamedKey.ArrowDown));
        Assert.AreEqual(2, selected.Value, "Arrow navigation skips the disabled destination.");
        Assert.IsFalse(ui.FindAccessible(SemanticRole.Tab, "Overview").Selected);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Patterns").Selected);
        ui.Window.Press(Key.Enter);
        Assert.AreEqual(2, selected.Value, "Enter activates the focused destination and keeps selection reactive.");

        Assert.AreEqual(MaterialNavigationRailStyles.ExpandedWidth, UITest.BoundsOf(rail).Width);
    }

    [TestMethod]
    public void CollapsedRailKeepsDestinationLabelsAccessible()
    {
        var selected = new Signal<int>(0);
        Node rail = MaterialNavigationRail.Create(() => selected.Value, i => selected.Value = i,
            [MaterialNavigationRailEntry.Destination("Overview")]);

        using UITest ui = UITest.Mount(() => Row(rail), new Size(160, 240));
        Assert.AreEqual(SemanticRole.Navigation, ui.FindAccessible(SemanticRole.Navigation, "Primary navigation").Role);
        Assert.AreEqual(SemanticRole.Tab, ui.FindAccessible(SemanticRole.Tab, "Overview").Role);
        Assert.AreEqual(MaterialNavigationRailStyles.CollapsedWidth, UITest.BoundsOf(rail).Width);
    }

    [TestMethod]
    public void ClickingADestinationUpdatesReactiveSelection()
    {
        var selected = new Signal<int>(-1);
        Node rail = MaterialNavigationRail.Create(() => selected.Value, i => selected.Value = i,
            [MaterialNavigationRailEntry.Destination("Overview")]);

        using UITest ui = UITest.Mount(() => Row(rail).Direction(LayoutDirection.RightToLeft), new Size(240, 200));
        ui.Click(ui.FindByText("Overview"));

        Assert.AreEqual(0, selected.Value);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Tab, "Overview").Selected);
        Assert.AreEqual(240 - MaterialNavigationRailStyles.CollapsedWidth, UITest.BoundsOf(rail).X);
    }
}

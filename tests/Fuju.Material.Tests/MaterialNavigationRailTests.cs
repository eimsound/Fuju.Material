using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialNavigationRailTests
{
    [TestMethod]
    public void RailPressPaintsRippleAndSelectionAnimatesTheIndicatorWidth()
    {
        AppTheme.ReducesMotion = false;
        try
        {
            var selected = new Signal<int>(0);
            Node rail = MaterialNavigationRail.Create(() => selected.Value, i => selected.Value = i,
                [MaterialNavigationRailEntry.Destination("Home"), MaterialNavigationRailEntry.Destination("Library")]);
            using UITest ui = UITest.Mount(() => Row(rail).Theme(MaterialTheme.Light), new Size(280, 260));
            Node item = ui.FindAccessible(SemanticRole.Tab, "Library").Node!;
            Node pill = item.Children[0].Children[0];
            Node indicator = pill.Children[0];
            Point press = UITest.CenterOf(pill);
            ui.Window.Move(press);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(150));
            var hovered = ui.Capture();
            ui.Window.Down(press);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(90));
            var pressed = ui.Capture();
            Assert.IsGreaterThan(0, ImageComparison.Compare(hovered, pressed, 0).DifferentPixels);
            ui.Window.Up(press);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(32));
            Assert.AreEqual(1, selected.Value, "pointer release selects the destination");
            float target = MaterialNavigationRailStyles.CollapsedIndicatorWidth;
            Assert.IsTrue(indicator.Bounds.Width > 0 && indicator.Bounds.Width < target,
                $"the indicator changes width between frames (width {indicator.Bounds.Width})");
            ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
            Assert.AreEqual(target, indicator.Bounds.Width, 0.01f);

            ui.Host.Clock.ReducesMotion = true;
            selected.Value = 0;
            ui.RunUntilIdle();
            Assert.AreEqual(0, indicator.Bounds.Width, 0.01f);
        }
        finally
        {
            AppTheme.ReducesMotion = null;
        }
    }

    [TestMethod]
    public void RailActiveLabelIsSecondaryAndItsIconOnSecondaryContainer()
    {
        // NavigationRailColorTokens: ItemActiveLabelText is secondary in the collapsed and the expanded form, and
        // ItemActiveIcon is onSecondaryContainer; both hover and press layers are onSecondaryContainer.
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.Secondary), MaterialTheme.Light.Get(MaterialNavigationRailStyles.ActiveContent));
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.OnSecondaryContainer), MaterialTheme.Light.Get(MaterialNavigationRailStyles.ExpandedActiveContent));
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.OnSurfaceVariant), MaterialTheme.Light.Get(MaterialNavigationRailStyles.InactiveContent));

        Color hover = MaterialTheme.Light.Get(MaterialNavigationRailStyles.HoverLayer);
        Assert.AreEqual(Color.Hex(0x4A4458).WithAlpha(MaterialStateLayer.Hover), hover,
            "the inactive hover layer is onSecondaryContainer, as the rail's colour tokens say");
        Color pressed = MaterialTheme.Light.Get(MaterialNavigationRailStyles.PressedLayer);
        Assert.AreEqual(Color.Hex(0x4A4458).WithAlpha(MaterialStateLayer.Pressed), pressed);
    }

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

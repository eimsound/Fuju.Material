using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialButtonGroupTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    [TestMethod]
    public void StandardGroupKeepsEachButtonIndependentlyOperableAndUsesTwelvePixelGap()
    {
        int first = 0, second = 0;
        Node a = MaterialButton.Filled("First", () => first++);
        Node b = MaterialButton.Filled("Second", () => second++);
        Node group = MaterialButtonGroup.Standard(a, b);
        using var ui = UITest.Mount(() => group, new Size(400, 120));

        Assert.AreEqual(12, UITest.BoundsOf(b).X - (UITest.BoundsOf(a).X + UITest.BoundsOf(a).Width), 0.01f);
        ui.Click(a);
        Assert.AreEqual(1, first);
        Assert.AreEqual(0, second);
        Assert.AreEqual(SemanticRole.Button, ui.FindAccessible(SemanticRole.Button, "First").Role);
    }

    [TestMethod]
    public void ConnectedGroupUsesTwoPixelGapAndDoesNotShareToggleActions()
    {
        bool one = false, two = false;
        Node a = MaterialButton.FilledToggle("One", () => one, value => one = value);
        Node b = MaterialButton.FilledToggle("Two", () => two, value => two = value);
        Node group = MaterialButtonGroup.Connected(a, b);
        using var ui = UITest.Mount(() => group, new Size(400, 120));

        Assert.AreEqual(2, UITest.BoundsOf(b).X - (UITest.BoundsOf(a).X + UITest.BoundsOf(a).Width), 0.01f);
        ui.Click(b);
        Assert.IsFalse(one);
        Assert.IsTrue(two);
        Assert.AreEqual(SemanticRole.CheckBox, ui.FindAccessible(SemanticRole.CheckBox, "Two").Role);
    }

    [TestMethod]
    public void ConnectedCornersAreOuterPillsInnerTokenCornersAndMirrorInRtl()
    {
        Node a = MaterialButton.FilledToggle("One", static () => false, static _ => { });
        Node b = MaterialButton.FilledToggle("Two", static () => false, static _ => { });
        using (var ui = UITest.Mount(() => MaterialButtonGroup.Connected(a, b), new Size(360, 120)))
        {
            Assert.AreEqual(a.Children[0].Bounds.Height / 2, a.Children[0].CornerRadii.TopLeft, 0.01f);
            Assert.AreEqual(8, a.Children[0].CornerRadii.TopRight, 0.01f);
            Assert.AreEqual(8, b.Children[0].CornerRadii.TopLeft, 0.01f);
            Assert.AreEqual(b.Children[0].Bounds.Height / 2, b.Children[0].CornerRadii.TopRight, 0.01f);
        }

        a = MaterialButton.FilledToggle("One", static () => false, static _ => { });
        b = MaterialButton.FilledToggle("Two", static () => false, static _ => { });
        using var rtl = UITest.Mount(
            () => Column(MaterialButtonGroup.Connected(a, b)).Direction(LayoutDirection.RightToLeft), new Size(360, 120));
        Assert.AreEqual(8, a.Children[0].CornerRadii.TopLeft, 0.01f);
        Assert.AreEqual(a.Children[0].Bounds.Height / 2, a.Children[0].CornerRadii.TopRight, 0.01f);
        Assert.AreEqual(b.Children[0].Bounds.Height / 2, b.Children[0].CornerRadii.TopLeft, 0.01f);
        Assert.AreEqual(8, b.Children[0].CornerRadii.TopRight, 0.01f);
    }

    [TestMethod]
    public void ConnectedPressedInnerCornerMorphsThroughAnIntermediateFrame()
    {
        Node a = MaterialButton.FilledToggle("One", static () => false, static _ => { });
        Node b = MaterialButton.FilledToggle("Two", static () => false, static _ => { });
        using var ui = UITest.Mount(() => MaterialButtonGroup.Connected(a, b), new Size(360, 120));
        Point point = UITest.CenterOf(a);
        ui.Window.Move(point);
        ui.Window.Down(point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(24));
        float inner = a.Children[0].CornerRadii.TopRight;
        Assert.IsGreaterThan(4, inner);
        Assert.IsLessThan(8, inner, "the connected pressed corner moves from Small toward ExtraSmall");
        ui.Window.Up(point);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
    }

    [TestMethod]
    public void ConnectedSelectionMorphsTheSelectedSegmentToTheFullCheckedShape()
    {
        var first = new Signal<bool>(false);
        var second = new Signal<bool>(false);
        Node a = MaterialButton.FilledToggle("One", () => first.Value, value => first.Value = value);
        Node b = MaterialButton.FilledToggle("Two", () => second.Value, value => second.Value = value);
        using var ui = UITest.Mount(() => MaterialButtonGroup.ConnectedToggle(
            new MaterialButtonGroupItem(a, () => first.Value),
            new MaterialButtonGroupItem(b, () => second.Value)), new Size(360, 120));

        first.Value = true;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(24));
        float intermediate = a.Children[0].CornerRadii.TopRight;
        Assert.IsGreaterThan(8, intermediate);
        Assert.IsLessThan(a.Children[0].Bounds.Height / 2, intermediate, "the selected checked shape rounds the inner corners to Full");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.AreEqual(a.Children[0].Bounds.Height / 2, a.Children[0].CornerRadii.TopRight, 0.01f);
    }

    [TestMethod]
    public void PressedStandardItemBumpsWidthAndCompressesNeighborBetweenFrames()
    {
        Node a = MaterialButton.Filled("Save", static () => { });
        Node b = MaterialButton.Outlined("More options", static () => { });
        using var ui = UITest.Mount(() => MaterialButtonGroup.Standard(a, b), new Size(400, 120));
        float initialA = UITest.BoundsOf(a).Width;
        float initialB = UITest.BoundsOf(b).Width;
        Point center = UITest.CenterOf(a);
        ui.Window.Move(center);
        ui.Window.Down(center);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(24));
        float intermediateA = UITest.BoundsOf(a).Width;
        float intermediateB = UITest.BoundsOf(b).Width;
        Assert.IsGreaterThan(initialA, intermediateA, "FastSpatial starts the pressed width bump");
        Assert.IsLessThan(initialB, intermediateB, "the adjacent item contracts in the same frame");
        ui.Window.Up(center);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
    }

    [TestMethod]
    public void ReducedMotionSnapsTheGroupBumpAndDisabledButtonsDoNotBumpOrActivate()
    {
        AppTheme.ReducesMotion = true;
        int clicks = 0;
        Node a = MaterialButton.Filled("Save", () => clicks++);
        Node b = MaterialButton.Outlined("More", static () => { }).Enabled(false);
        using var ui = UITest.Mount(() => MaterialButtonGroup.Standard(a, b), new Size(400, 120));
        float initialA = UITest.BoundsOf(a).Width;
        Point center = UITest.CenterOf(a);
        ui.Window.Move(center);
        ui.Window.Down(center);
        ui.RunUntilIdle();
        Assert.IsGreaterThan(initialA, UITest.BoundsOf(a).Width, "reduced motion snaps to the bumped width");
        ui.Window.Up(center);
        Assert.AreEqual(1, clicks, "the enabled action still activates exactly once");
        ui.Click(b);
        Assert.AreEqual(1, clicks, "the disabled neighbour cannot activate it");
        Assert.IsTrue(ui.Tab());
        Assert.IsTrue(a.IsFocused, "the enabled button receives focus");
    }
}

using Fuju.Accessibility;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>The shared toggle button the package's complex controls build their toggles on.</summary>
[TestClass]
public sealed class MaterialToggleButtonTests
{
    [TestMethod]
    public void TheStateLayerFollowsTheCheckedCorner()
    {
        bool on = true;
        Node content = Stack(Text("AM")).Width(52).Height(38).AlignItems(Align.Center);
        var look = new MaterialToggleButtonLook(
            MaterialColors.SurfaceContainerHighest, MaterialColors.OnSurface,
            MaterialColors.Primary, MaterialColors.OnPrimary,
            uncheckedCorner: 19, checkedCorner: 12, pressedCorner: 12);
        Node toggle = MaterialToggleButton.Create(content, () => on, value => on = value, name: "AM", look: look, height: 38);
        using UITest ui = UITest.Mount(() => Column(toggle).Padding(10).Theme(MaterialTheme.Light), new Size(200, 140));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(content);
        Pixel rest = ui.Capture()[(int)bounds.X + 6, (int)bounds.Y + 2];
        ui.Hover(toggle);
        ui.RunAnimations();
        Pixel hovered = ui.Capture()[(int)bounds.X + 6, (int)bounds.Y + 2];

        // A bare stadium clip (the unchecked corner) would stop short of this point; the checked corner carries it, so
        // the indication matches the pill it settles on instead of rounding into a bobble over it.
        Assert.IsGreaterThan(1, Pixel.Distance(rest, hovered), "the state layer reaches into the checked pill's corner");
    }

    [TestMethod]
    public void CheckedContainerAndContentFollowTheToggleDefaults()
    {
        var on = new Signal<bool>(false);
        Node toggle = MaterialToggleButton.Create(() => on.Value, value => on.Value = value, "Bold", name: "Bold");
        using var ui = UITest.Mount(() => Column(toggle).Theme(MaterialTheme.Light), new Size(240, 160));
        ui.RunUntilIdle();

        AccessibleElement element = ui.FindAccessible(SemanticRole.CheckBox, "Bold");
        Assert.IsFalse(element.Toggled);
        Rect bounds = UITest.BoundsOf(toggle);
        Image uncheckedShot = ui.Capture();
        Pixel uncheckedFill = uncheckedShot[(int)(bounds.X + (bounds.Width / 2)), (int)(bounds.Y + 4)];
        Assert.IsLessThan(3, Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainer)), uncheckedFill),
            "the unchecked container is the surface container role");

        on.Value = true;
        ui.RunAnimations();
        Assert.IsTrue(ui.FindAccessible(SemanticRole.CheckBox, "Bold").Toggled);
        Image checkedShot = ui.Capture();
        Pixel checkedFill = checkedShot[(int)(bounds.X + (bounds.Width / 2)), (int)(bounds.Y + 4)];
        Assert.IsLessThan(3, Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary)), checkedFill),
            "the checked container is the primary role");
    }

    [TestMethod]
    public void CheckedShapeMorphsOverFramesAndThePressIsIndicated()
    {
        var on = new Signal<bool>(false);
        Node toggle = MaterialToggleButton.Create(() => on.Value, value => on.Value = value, "Bold", size: MaterialButtonSize.Medium);
        using var ui = UITest.Mount(() => Column(toggle).Theme(MaterialTheme.Light), new Size(240, 160));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(toggle);
        Rect pill = new(bounds.X + ((bounds.Width - 56) / 2), bounds.Y + ((bounds.Height - 56) / 2), 56, 56);
        Image Pill() => ui.Capture().Crop((int)pill.X, (int)pill.Y, (int)pill.Width, (int)pill.Height);

        Image before = Pill();
        on.Value = true;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Image early = Pill();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(40));
        Image middle = Pill();
        ui.RunAnimations();
        Image settled = Pill();

        CollectionAssert.AreNotEqual(before.Bytes, early.Bytes, "the checked colours apply at once");
        CollectionAssert.AreNotEqual(middle.Bytes, settled.Bytes,
            "the container's corners keep morphing after the colours swap");

        Point centre = UITest.CenterOf(toggle);
        Image resting = ui.Capture();
        ui.Window.Move(centre); ui.Window.Down(centre);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        CollectionAssert.AreNotEqual(resting.Bytes, ui.Capture().Bytes, "the shared ripple indicates the press");
        ui.Window.Up(centre);
        ui.RunAnimations();
    }

    [TestMethod]
    public void ContentOfTheCallersOwnSitsInTheSameContainer()
    {
        var on = new Signal<bool>(true);
        Node toggle = MaterialToggleButton.Create(
            Stack(Text("9").TextStyle(MaterialTypography.TitleMedium)).Width(96).Height(80).AlignItems(Align.Center),
            () => on.Value, value => on.Value = value, name: "Hour", height: 80);
        using var ui = UITest.Mount(() => Column(toggle).Theme(MaterialTheme.Light), new Size(240, 200));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(toggle);
        Assert.AreEqual(96, bounds.Width, 0.5f, "a custom content sets the container's width");
        Assert.AreEqual(80, bounds.Height, 0.5f, "the height the caller asked for");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.CheckBox, "Hour").Toggled);
    }
}

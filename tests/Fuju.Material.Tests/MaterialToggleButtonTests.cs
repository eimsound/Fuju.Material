using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>The shared toggle button the package's complex controls build their toggles on.</summary>
[TestClass]
public sealed class MaterialToggleButtonTests
{
    [TestMethod]
    public void TheContainerCrossesOverBetweenItsColours()
    {
        var on = new Signal<bool>(false);
        Node content = Stack(Text("AM")).Width(52).Height(34).AlignItems(Align.Center);
        var look = new MaterialToggleButtonLook(
            MaterialColors.SurfaceContainerHighest, MaterialColors.OnSurface,
            MaterialColors.Primary, MaterialColors.OnPrimary,
            uncheckedCorner: 17, checkedCorner: 12, pressedCorner: 12);
        Node toggle = MaterialUI.ToggleButton(content, () => on.Value, v => on.Value = v, name: "AM", look: look, height: 34);
        using UITest ui = UITest.Mount(() => Column(toggle).Padding(10).Theme(MaterialTheme.Light), new Size(200, 140));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(content);
        int x = (int)bounds.X + 16, y = (int)bounds.Y + (int)bounds.Height / 2;
        Pixel uncheckedFill = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHighest));
        Pixel checkedFill = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary));
        Pixel rest = ui.Capture()[x, y];
        on.Value = true;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        Pixel middle = ui.Capture()[x, y];
        ui.RunAnimations();
        Pixel settled = ui.Capture()[x, y];

        Assert.IsTrue(Pixel.Distance(rest, uncheckedFill) <= 1, "the unchecked container is the unselected role");
        Assert.IsTrue(Pixel.Distance(settled, checkedFill) <= 1, "the checked container settles on the selected role");
        Assert.IsGreaterThan(1, Pixel.Distance(middle, uncheckedFill), "the fill has left the unselected role by 80 ms");
        Assert.IsGreaterThan(1, Pixel.Distance(middle, checkedFill), "and has not reached the selected role yet");
    }

    [TestMethod]
    public void TheCheckedShapeSpringsFromTheUncheckedCorner()
    {
        var on = new Signal<bool>(false);
        Node content = Stack(Text("AM")).Width(52).Height(38).AlignItems(Align.Center);
        var look = new MaterialToggleButtonLook(
            MaterialColors.SurfaceContainerHighest, MaterialColors.OnSurface,
            MaterialColors.Primary, MaterialColors.OnPrimary,
            uncheckedCorner: 19, checkedCorner: 12, pressedCorner: 12);
        Node toggle = MaterialUI.ToggleButton(content, () => on.Value, v => on.Value = v, name: "AM", look: look, height: 38);
        using UITest ui = UITest.Mount(() => Column(toggle).Padding(10).Theme(MaterialTheme.Light), new Size(200, 140));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(content);
        int x = (int)bounds.X + 12, y = (int)bounds.Y + 1;
        Pixel before = ui.Capture()[x, y];
        on.Value = true;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(48));
        Pixel middle = ui.Capture()[x, y];
        ui.RunAnimations();
        Pixel settled = ui.Capture()[x, y];

        // The unchecked pill's stadium leaves this point outside its arc; the checked corner covers it. A snap would
        // paint it whole in the first frame — the spring instead moves the edge across it.
        Assert.IsGreaterThan(1, Pixel.Distance(before, settled), "the container reaches the checked corner");
        Assert.IsGreaterThan(1, Pixel.Distance(middle, settled), "the corner is still moving a frame later");
        Assert.IsGreaterThan(1, Pixel.Distance(before, middle), "and has already started moving");
    }

    [TestMethod]
    public void PressingAnUncheckedPillSquaresItsCorners()
    {
        var on = new Signal<bool>(false);
        Node content = Stack(Text("AM")).Width(52).Height(38).AlignItems(Align.Center);
        var look = new MaterialToggleButtonLook(
            MaterialColors.SurfaceContainerHighest, MaterialColors.OnSurface,
            MaterialColors.Primary, MaterialColors.OnPrimary,
            // Only the press differs, so a change at the corner can only come from the press shape.
            uncheckedCorner: 19, checkedCorner: 19, pressedCorner: 12);
        Node toggle = MaterialUI.ToggleButton(content, () => on.Value, v => on.Value = v, name: "AM", look: look, height: 38);
        using UITest ui = UITest.Mount(() => Column(toggle).Padding(10).Theme(MaterialTheme.Light), new Size(200, 140));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(content);
        int x = (int)bounds.X + 12, y = (int)bounds.Y + 1;
        Pixel rest = ui.Capture()[x, y];
        Point centre = new(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        ui.Window.Down(centre); // holds the press so the pressed shape can be sampled
        ui.RunAnimations();
        Pixel pressed = ui.Capture()[x, y];
        ui.Window.Up(centre);
        ui.RunAnimations();

        Assert.IsGreaterThan(1, Pixel.Distance(rest, pressed), "the pressed pill squares the corner its stadium leaves empty");
    }

    [TestMethod]
    public void TheStateLayerFollowsTheCornerThePillIsDrawnAt()
    {
        bool on = true;
        Node content = Stack(Text("AM")).Width(52).Height(38).AlignItems(Align.Center);
        var look = new MaterialToggleButtonLook(
            MaterialColors.SurfaceContainerHighest, MaterialColors.OnSurface,
            MaterialColors.Primary, MaterialColors.OnPrimary,
            uncheckedCorner: 19, checkedCorner: 12, pressedCorner: 12);
        Node toggle = MaterialUI.ToggleButton(content, () => on, value => on = value, name: "AM", look: look, height: 38);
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
    public void TheStateLayerStopsAtTheUncheckedCorner()
    {
        Node content = Stack(Text("AM")).Width(52).Height(38).AlignItems(Align.Center);
        var look = new MaterialToggleButtonLook(
            MaterialColors.SurfaceContainerHighest, MaterialColors.OnSurface,
            MaterialColors.Primary, MaterialColors.OnPrimary,
            uncheckedCorner: 19, checkedCorner: 12, pressedCorner: 12);
        Node toggle = MaterialUI.ToggleButton(content, () => false, _ => { }, name: "AM", look: look, height: 38);
        using UITest ui = UITest.Mount(() => Column(toggle).Padding(10).Theme(MaterialTheme.Light), new Size(200, 140));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(content);
        // Inside a twelve-pixel corner and outside the stadium an unchecked pill is drawn at.
        int x = (int)bounds.X + 10, y = (int)bounds.Y + 1;
        Pixel rest = ui.Capture()[x, y];
        ui.Hover(toggle);
        ui.RunAnimations();
        Pixel hovered = ui.Capture()[x, y];

        Assert.IsTrue(Pixel.Distance(rest, hovered) <= 1,
            "the unchecked pill's indication keeps the stadium it is drawn at, so it cannot paint a corner it has not got");
    }

    [TestMethod]
    public void CheckedContainerAndContentFollowTheToggleDefaults()
    {
        var on = new Signal<bool>(false);
        Node toggle = MaterialUI.ToggleButton(() => on.Value, value => on.Value = value, "Bold", name: "Bold");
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
        Node toggle = MaterialUI.ToggleButton(() => on.Value, value => on.Value = value, "Bold", size: MaterialButtonSize.Medium);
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
        Node toggle = MaterialUI.ToggleButton(
            Stack(Text("9").TextStyle(MaterialTypography.TitleMedium)).Width(96).Height(80).AlignItems(Align.Center),
            () => on.Value, value => on.Value = value, name: "Hour", height: 80);
        using var ui = UITest.Mount(() => Column(toggle).Theme(MaterialTheme.Light), new Size(240, 200));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(toggle);
        Assert.AreEqual(96, bounds.Width, 0.5f, "a custom content sets the container's width");
        Assert.AreEqual(80, bounds.Height, 0.5f, "the height the caller asked for");
        Assert.IsTrue(ui.FindAccessible(SemanticRole.CheckBox, "Hour").Toggled);
    }

    [TestMethod]
    public void DefaultLookHasToggleButtonDefaultsContentDisabledColoursAndHoverElevation()
    {
        // Source: ToggleButton.kt, defaultToggleButtonColors: content FilledButtonTokens.UnselectedPressedLabelTextColor
        // (onSurfaceVariant); disabled container onSurface at 0.10 and content onSurfaceVariant at 0.38, checked or not;
        // ToggleButtonDefaults.elevation(): FilledButtonTokens.HoveredContainerElevation (level 1).
        Theme theme = MaterialTheme.Light;
        Color surface = theme.Get(MaterialColors.SurfaceContainerLowest);
        Node label = MaterialUI.ToggleButton(static () => false, static _ => { }, "Bold");
        using (var ui = UITest.Mount(
            () => Column(label).Padding(20).Background(MaterialColors.SurfaceContainerLowest).Theme(theme), new Size(240, 160)))
        {
            ui.RunUntilIdle();
            Color content = theme.Get(MaterialColors.OnSurfaceVariant);
            bool found = false;
            foreach (MonoSprite sprite in ui.Scene.MonoSprites)
                found |= sprite.Color == content;
            Assert.IsTrue(found, "the unchecked label is on-surface-variant");

            float rest = 0, hovered = 0;
            foreach (ShadowPrimitive shadow in ui.Scene.Shadows)
                rest += shadow.Sigma;
            Assert.AreEqual(0, rest, 0.001f, "a toggle button rests flat");
            ui.Hover(label);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(200));
            foreach (ShadowPrimitive shadow in ui.Scene.Shadows)
                hovered += shadow.Sigma;
            Assert.IsGreaterThan(0, hovered, "a hovered toggle button rises to level 1");
        }

        foreach (bool isChecked in new[] { false, true })
        {
            Node toggle = MaterialUI.ToggleButton(() => isChecked, static _ => { }, "Bold").Enabled(false);
            using var ui = UITest.Mount(
                () => Column(toggle).Padding(20).Background(MaterialColors.SurfaceContainerLowest).Theme(theme), new Size(240, 160));
            ui.RunUntilIdle();
            Rect bounds = UITest.BoundsOf(toggle);
            Pixel fill = ui.Capture()[(int)(bounds.X + (bounds.Width / 2)), (int)(bounds.Y + 6)];
            Color expected = Over(MaterialStateLayer.Over(theme.Get(MaterialColors.OnSurface), MaterialStateLayer.DisabledContainer), surface);
            Assert.IsLessThanOrEqualTo(1, Pixel.Distance(Pixel.Of(expected), fill),
                $"checked={isChecked}: the disabled container is on-surface at 0.10 at full strength");
        }
    }

    private static Color Over(Color top, Color bottom) => new(
        (top.R * top.A) + (bottom.R * (1 - top.A)),
        (top.G * top.A) + (bottom.G * (1 - top.A)),
        (top.B * top.A) + (bottom.B * (1 - top.A)),
        1);
}

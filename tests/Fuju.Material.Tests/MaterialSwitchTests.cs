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
        RowLayout control = MaterialUI.SwitchWithIcon(() => value.Value, v => value.Value = v, "Wi-Fi");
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
        RowLayout control = MaterialUI.Switch(() => value.Value, v => value.Value = v);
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
    public void SpaceAndEnterToggleASwitch()
    {
        var value = new Signal<bool>(false);
        RowLayout control = MaterialUI.Switch(() => value.Value, v => value.Value = v, "Wi-Fi");
        using var ui = UITest.Mount(() => Column(control), new Size(200, 100));
        Assert.IsTrue(control.Focus());
        // Source: Clickable.kt, KeyEvent.isEnter: a toggleable takes Enter as it takes Space.
        ui.Press(Fuju.Key.Enter);
        Assert.IsTrue(value.Value, "Enter toggles the focused switch");
        ui.Press(Fuju.Key.Space);
        Assert.IsFalse(value.Value, "and so does Space");
    }

    [TestMethod]
    public void AHoverLeavesTheHandleItsColourAndLaysTheContentColourAroundIt()
    {
        var value = new Signal<bool>(false);
        RowLayout control = MaterialUI.Switch(() => value.Value, v => value.Value = v, "Wi-Fi");
        Color surface = MaterialTheme.Light.Get(MaterialColors.Surface);
        using var ui = UITest.Mount(
            () => Column(control).Background(surface).Theme(MaterialTheme.Light), new Size(200, 100));
        ui.RunUntilIdle();
        Rect thumb = UITest.BoundsOf(ui.FindByTestId("material-switch-thumb"));
        int x = (int)(thumb.X + (thumb.Width / 2)), y = (int)(thumb.Y + (thumb.Height / 2));
        Rect bounds = UITest.BoundsOf(control);

        ui.Window.Move(new Point(bounds.Right - 10, bounds.Y + (bounds.Height / 2)));
        ui.RunAnimations();
        Image hovered = ui.Capture();

        // Source: Switch.kt, SwitchImpl: the thumb's ripple is given no colour, so it takes the content colour. The
        // 40 px layer reaches above the 32 px track, where it lies over the bare surface.
        Color content = MaterialTheme.Light.Get(MaterialColors.OnSurface);
        Pixel Under(Color below) => Pixel.Of(new Color(
            (content.R * 0.08f) + (below.R * 0.92f),
            (content.G * 0.08f) + (below.G * 0.92f),
            (content.B * 0.08f) + (below.B * 0.92f), 1));
        Assert.IsLessThan(2, Pixel.Distance(hovered[x, y - 18], Under(surface)),
            "the hover layer is the content colour at 8%");

        // Source: Switch.kt, SwitchColors.thumbColor(enabled, checked): no interaction changes the handle's colour,
        // which shows through the layer drawn over it.
        Assert.IsLessThan(2, Pixel.Distance(hovered[x, y], Under(MaterialTheme.Light.Get(MaterialColors.Outline))),
            "a hovered unchecked handle keeps the outline role");

        value.Value = true;
        ui.RunAnimations();
        thumb = UITest.BoundsOf(ui.FindByTestId("material-switch-thumb"));
        x = (int)(thumb.X + (thumb.Width / 2));
        Assert.IsLessThan(2,
            Pixel.Distance(ui.Capture()[x, y], Under(MaterialTheme.Light.Get(MaterialColors.OnPrimary))),
            "a hovered checked handle keeps the on-primary role");
    }

    [TestMethod]
    public void ADisabledSwitchIsOpaqueInColoursMadeOverTheSurface()
    {
        RowLayout on = MaterialUI.Switch(static () => true, static _ => { }).Enabled(false);
        RowLayout off = MaterialUI.Switch(static () => false, static _ => { }).Enabled(false);
        Theme theme = MaterialTheme.Light;
        // The switches stand on a colour that is not the surface, which is where a translucent colour would show.
        using var ui = UITest.Mount(
            () => Column(on, off).Background(theme.Get(MaterialColors.Primary)).Theme(theme), new Size(120, 140));
        ui.RunUntilIdle();
        Image shot = ui.Capture();
        Color surface = theme.Get(MaterialColors.Surface);
        Pixel Over(ColorToken role, float opacity)
        {
            Color c = theme.Get(role);
            return Pixel.Of(new Color(
                (c.R * opacity) + (surface.R * (1 - opacity)),
                (c.G * opacity) + (surface.G * (1 - opacity)),
                (c.B * opacity) + (surface.B * (1 - opacity)), 1));
        }

        // Source: Switch.kt, SwitchDefaults.defaultSwitchColors: each disabled colour is compositeOver(surface).
        Rect track = UITest.BoundsOf(on.Children[0]);
        int y = (int)(track.Y + (track.Height / 2));
        Assert.IsLessThan(2, Pixel.Distance(shot[(int)track.X + 8, y], Over(MaterialColors.OnSurface, 0.12f)),
            "the disabled checked track is on-surface at 12% over the surface");

        track = UITest.BoundsOf(off.Children[0]);
        y = (int)(track.Y + (track.Height / 2));
        Assert.IsLessThan(2,
            Pixel.Distance(shot[(int)track.Right - 10, y], Over(MaterialColors.SurfaceContainerHighest, 0.12f)),
            "the disabled unchecked track is its role at 12% over the surface");
        Assert.IsLessThan(2, Pixel.Distance(shot[(int)track.X + 16, y], Over(MaterialColors.OnSurface, 0.38f)),
            "and its handle is on-surface at 38% over the surface, not over the track");
    }

    [TestMethod]
    public void ReducedMotionSnapsTheThumbToTheNewState()
    {
        AppTheme.ReducesMotion = true;
        var value = new Signal<bool>(false);
        RowLayout control = MaterialUI.Switch(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(control), new Size(100, 80));
        Node thumb = ui.FindByTestId("material-switch-thumb");
        float offX = UITest.BoundsOf(thumb).X;
        ui.Click(control);
        Assert.IsTrue(value.Value);
        Assert.AreNotEqual(offX, UITest.BoundsOf(thumb).X, "reduced motion reaches the new thumb position without interpolation");
    }
}

using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>The public scrim, against Scrim.kt's Scrim and ScrimDefaults.</summary>
[TestClass]
public sealed class MaterialScrimTests
{
    [TestMethod]
    public void AScrimFillsItsParentInTheScrimRoleAtItsOpacityTimesTheAlpha()
    {
        var alpha = new Signal<float>(1);
        Node scrim = MaterialUI.Scrim(alpha: () => alpha.Value).TestId("scrim");
        using var ui = UITest.Mount(() => Column(Stack(scrim).Width(300).Height(200)).Theme(MaterialTheme.Light), new Size(400, 300));
        Rect bounds = UITest.BoundsOf(scrim);
        Assert.AreEqual(300, bounds.Width, .01f, "fillMaxSize");
        Assert.AreEqual(200, bounds.Height, .01f);
        // The single quad carries the group's opacity in its alpha.
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.Scrim).WithAlpha(MaterialColors.ScrimOpacity), ui.Scene.Quads[0].Background);
        // Source: ScrimDefaults.color: ScrimTokens.ContainerColor at ContainerOpacity (0.32), drawn at alpha().
        Assert.AreEqual(MaterialColors.ScrimOpacity, scrim.GroupOpacity, .001f);
        alpha.Value = 0.5f;
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialColors.ScrimOpacity * 0.5f, scrim.GroupOpacity, .001f);
        alpha.Value = 3;
        ui.RunUntilIdle();
        Assert.AreEqual(MaterialColors.ScrimOpacity, scrim.GroupOpacity, .001f, "the alpha is coerced to 0..1");
        alpha.Value = -1;
        ui.RunUntilIdle();
        Assert.AreEqual(0, scrim.GroupOpacity, .001f);
    }

    [TestMethod]
    public void AScrimWithAClickIsOneNamedActionThatTakesNoFocus()
    {
        int clicks = 0;
        Node scrim = MaterialUI.Scrim(() => clicks++, "Close the panel");
        using var ui = UITest.Mount(() => Column(Stack(scrim).Width(300).Height(200)).Theme(MaterialTheme.Light), new Size(400, 300));
        ui.Click(scrim);
        Assert.AreEqual(1, clicks);
        AccessibleElement element = ui.FindAccessible(SemanticRole.Button, "Close the panel");
        ui.PerformAccessibilityAction(element, SemanticAction.Click);
        Assert.AreEqual(2, clicks);
        Assert.IsFalse(ui.Focus(scrim), "Scrim.kt: the scrim is not a focus stop");
    }

    [TestMethod]
    public void ADecorativeScrimIsHiddenFromAssistiveTechnologyAndTakesTheCallersColour()
    {
        Node scrim = MaterialUI.Scrim(color: MaterialColors.Primary);
        using var ui = UITest.Mount(() => Column(Stack(scrim).Width(300).Height(200)).Theme(MaterialTheme.Light), new Size(400, 300));
        Assert.IsNull(ui.AccessibleElementOf(scrim), "without onClick there is no click and no description");
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.Primary), ui.Scene.Quads[0].Background);
        Assert.AreEqual(1, scrim.GroupOpacity, .001f, "a caller's colour is drawn as it is, at the alpha");
    }

    [TestMethod]
    public void ADecorativeScrimLetsATapThroughAndAClickableOneTakesIt()
    {
        int below = 0, scrimClicks = 0;
        var show = new Signal<bool>(false);
        Node button = MaterialUI.FilledButton("Under", () => below++);
        using var ui = UITest.Mount(() => Column(Stack(button, Dynamic(() => show.Value
                ? MaterialUI.Scrim(() => scrimClicks++)
                : MaterialUI.Scrim())).Width(300).Height(200)).Theme(MaterialTheme.Light), new Size(400, 300));
        Point centre = UITest.CenterOf(button);
        ui.Window.Down(centre);
        ui.Window.Up(centre);
        Assert.AreEqual(1, below, "Scrim.kt: without onClick the scrim has no pointer input");
        show.Value = true;
        ui.RunUntilIdle();
        ui.Window.Down(centre);
        ui.Window.Up(centre);
        Assert.AreEqual(1, below);
        Assert.AreEqual(1, scrimClicks);
    }
}

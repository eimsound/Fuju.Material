using Fuju;
using Fuju.Animation;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>The controls move on the springs of the motion scheme in effect where they are, as MaterialTheme.motionScheme.</summary>
[TestClass]
public sealed class MaterialMotionTokenTests
{
    private static readonly Spring Slow = new(20, 1);
    private Design? _design;

    [TestInitialize]
    public void Animate()
    {
        _design = AppTheme.Design;
        MaterialDesign.Install();
        AppTheme.ReducesMotion = false;
    }

    [TestCleanup]
    public void Restore()
    {
        AppTheme.ReducesMotion = null;
        AppTheme.Design = _design!;
    }

    private static Theme SlowFast(Theme theme) => theme.With(b => b
        .Set(MaterialMotionTokens.SpatialFast, Slow)
        .Set(MaterialMotionTokens.EffectsFast, Slow));

    private static float ScaleOf(Node node) => node.BoundsInWindow.Width / node.SettledBoundsInWindow.Width;

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void AMenuEntersOnTheSpringsOfItsAnchorsTheme(bool slow)
    {
        Node anchor = Stack(Text("Menu")).Width(80).Height(40);
        MaterialMenus.Attach(anchor, () => [MaterialUI.MenuItem("Item", static () => { })]);
        Node page = Column(anchor).AlignItems(Align.Start).Padding(40);
        using var ui = UITest.Mount(() => Column(slow ? page.Theme(SlowFast(MaterialTheme.Light)) : page)
            .Theme(MaterialTheme.Light), new Size(480, 360));
        ui.Click(anchor);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        Node surface = MenuBehaviour.Of(anchor)!.Popup.Popup!.Root!;
        float scale = ScaleOf(surface);
        if (slow)
            Assert.IsLessThan(.9f, scale, $"a slow scheme above the anchor slows the menu ({scale})");
        else
            Assert.IsGreaterThan(.97f, scale, $"the Expressive fast spatial spring has nearly finished ({scale})");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ASnackbarEntersOnTheSpringsOfItsTheme(bool slow)
    {
        var host = new MaterialSnackbarHost();
        using var ui = UITest.Mount(() => Stack(host).Theme(slow ? SlowFast(MaterialTheme.Light) : MaterialTheme.Light),
            new Size(420, 240));
        _ = host.Show("Offline");
        ui.Window.Frame();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(80));
        Node surface = ((DynamicNode)host.Children[0]).Content!;
        float scale = ScaleOf(surface);
        if (slow)
            Assert.IsLessThan(.9f, scale, $"a slow scheme slows the snackbar ({scale})");
        else
            Assert.IsGreaterThan(.97f, scale, $"the Expressive fast spatial spring has nearly finished ({scale})");
    }

    [TestMethod]
    public void TheStandardSchemeSetsEveryToken()
    {
        Theme standard = MaterialMotionScheme.Standard.ApplyTo(MaterialTheme.Light);
        Assert.AreEqual(MaterialMotionScheme.Standard.FastSpatial, standard.Get(MaterialMotionTokens.SpatialFast));
        Assert.AreEqual(MaterialMotionScheme.Standard.DefaultSpatial, standard.Get(MaterialMotionTokens.SpatialDefault));
        Assert.AreEqual(MaterialMotionScheme.Standard.SlowSpatial, standard.Get(MaterialMotionTokens.SpatialSlow));
        Assert.AreEqual(MaterialMotion.SpatialFast, MaterialTheme.Light.Get(MaterialMotionTokens.SpatialFast),
            "the controls move on the Expressive scheme by default");
    }
}

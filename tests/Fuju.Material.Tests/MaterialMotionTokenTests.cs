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

    private static Theme SlowEverything(Theme theme) => theme.With(b => b
        .Set(MaterialMotionTokens.SpatialFast, Slow)
        .Set(MaterialMotionTokens.SpatialDefault, Slow)
        .Set(MaterialMotionTokens.EffectsFast, Slow)
        .Set(MaterialMotionTokens.EffectsDefault, Slow));

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void AListItemsContainerChangesColourOnTheSpringOfItsTheme(bool slow)
    {
        // Source: ListItem.kt InteractiveListItem, colorAnimationSpec = MotionSchemeKeyTokens.DefaultEffects.
        var selected = new Signal<bool>(false);
        Node item = MaterialUI.SelectableListItem(Text("Wi-Fi"), () => selected.Value, v => selected.Value = v);
        using var ui = UITest.Mount(() => Column(item).AlignItems(Align.Stretch)
            .Theme(slow ? SlowEverything(MaterialTheme.Light) : MaterialTheme.Light), new Size(320, 120));
        selected.Value = true;
        ui.Window.Frame();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(150));
        Rect bounds = UITest.BoundsOf(item);
        Pixel pixel = ui.Capture()[(int)bounds.Right - 12, (int)(bounds.Y + bounds.Height / 2)];
        Pixel target = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SecondaryContainer));
        int distance = Math.Abs(pixel.R - target.R) + Math.Abs(pixel.G - target.G) + Math.Abs(pixel.B - target.B);
        if (slow)
            Assert.IsGreaterThan(20, distance, $"a slow scheme slows the container's colour ({pixel})");
        else
            Assert.IsLessThan(4, distance, $"the Expressive default effects spring has nearly finished ({pixel})");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void AnApplicationsSchemeReachesEveryWindow(bool slow)
    {
        Theme previous = AppTheme.Light;
        try
        {
            AppTheme.Light = slow ? SlowEverything(MaterialTheme.Light) : MaterialTheme.Light;
            var value = new Signal<bool>(false);
            RowLayout control = MaterialUI.Switch(() => value.Value, v => value.Value = v);
            using var ui = UITest.Mount(() => Column(control), new Size(120, 80));
            Node thumb = ui.FindByTestId("material-switch-thumb");
            float off = thumb.Bounds.X;
            value.Value = true;
            ui.Window.Frame();
            ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
            float moved = (thumb.Bounds.X - off) / 20;
            if (slow)
                Assert.IsLessThan(.5f, moved, $"the application's slow scheme slows the handle ({moved})");
            else
                Assert.IsGreaterThan(.9f, moved, $"the Expressive fast spatial spring has nearly finished ({moved})");
        }
        finally { AppTheme.Light = previous; }
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void AnOverlayMovesOnTheSpringsOfWhereItWasOpened(bool slow)
    {
        // Source: ModalWideNavigationRail reads MaterialTheme.motionScheme where it is composed, inside the caller's theme.
        MaterialModalNavigationRailSession? session = null;
        Node trigger = Stack(Text("Open")).Focusable().Clickable(() => session = MaterialUI.ModalNavigationRail(
            WindowHost.Current!, () => 0, _ => { }, [MaterialNavigationRailEntry.Destination("Home")]));
        using UITest ui = UITest.Mount(() => Row(Stack(trigger).Theme(slow ? SlowEverything(MaterialTheme.Light) : MaterialTheme.Light),
            Spacer().Grow()), new Size(500, 360));
        ui.Host.Clock.ReducesMotion = false;
        ui.Click(trigger);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(150));
        Node panel = ui.FindByTestId("material-modal-navigation-rail-panel");
        Rect bounds = UITest.BoundsOf(panel);
        float shown = (bounds.X + bounds.Width) / bounds.Width;
        Assert.IsNotNull(session);
        if (slow)
            Assert.IsLessThan(.5f, shown, $"the rail opens on the slow spring of its trigger's theme ({shown})");
        else
            Assert.IsGreaterThan(.8f, shown, $"the default spatial spring has nearly opened it ({shown})");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ASwitchsHandleMovesOnTheSpringOfItsTheme(bool slow)
    {
        // Source: Switch.kt, ThumbNode: the offset animates on MotionSchemeKeyTokens.FastSpatial.
        var value = new Signal<bool>(false);
        RowLayout control = MaterialUI.Switch(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(control).Theme(slow ? SlowEverything(MaterialTheme.Light) : MaterialTheme.Light),
            new Size(120, 80));
        Node thumb = ui.FindByTestId("material-switch-thumb");
        float off = thumb.Bounds.X;
        value.Value = true;
        ui.Window.Frame();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        float moved = (thumb.Bounds.X - off) / 20;
        if (slow)
            Assert.IsLessThan(.5f, moved, $"a slow scheme slows the handle ({moved})");
        else
            Assert.IsGreaterThan(.9f, moved, $"the Expressive fast spatial spring has nearly finished ({moved})");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void AnAppBarSettlesOnTheSpringOfItsContentsTheme(bool slow)
    {
        // Source: AppBar.kt, TopAppBarDefaults.snapAnimationSpec = MotionSchemeKeyTokens.DefaultEffects.
        var behavior = MaterialAppBarScrollBehavior.ExitUntilCollapsed();
        Node bar = MaterialUI.MediumFlexibleAppBar(Text("Library"), scrollBehavior: behavior);
        ScrollViewNode scroll = behavior.Bind(ScrollView(
            Column(Enumerable.Range(0, 40).Select(i => (Node)Text("Line " + i)).ToArray()), ScrollAxes.Vertical));
        using var ui = UITest.Mount(() => Column(bar, scroll.Grow()).AlignItems(Align.Stretch)
            .Theme(slow ? SlowEverything(MaterialTheme.Light) : MaterialTheme.Light), new Size(360, 360));
        ui.AdvanceTime(TimeSpan.FromSeconds(5));
        ui.Scroll(scroll, 0, 30);
        Assert.AreEqual(30 / 48f, behavior.CollapsedFraction, 0.01f);
        ui.AdvanceTime(TimeSpan.FromMilliseconds(400));
        float fraction = behavior.CollapsedFraction;
        if (slow)
            Assert.IsLessThan(.9f, fraction, $"a slow scheme slows the settle ({fraction})");
        else
            Assert.IsGreaterThan(.99f, fraction, $"the Expressive default effects spring has nearly finished ({fraction})");
    }
}

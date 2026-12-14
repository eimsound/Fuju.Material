using Fuju;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>
/// One level is one shadow whatever casts it, and a higher level is a deeper one: the levels are
/// ElevationTokens.kt's, and each control's level is the one its Compose source names.
/// </summary>
[TestClass]
public sealed class MaterialElevationTests
{
    private bool? _previousReducedMotion;

    [TestInitialize]
    public void SaveMotionSetting()
    {
        _previousReducedMotion = AppTheme.ReducesMotion;
        AppTheme.ReducesMotion = true;
    }

    [TestCleanup]
    public void RestoreMotionSetting() => AppTheme.ReducesMotion = _previousReducedMotion;

    /// <summary>Each shadow in the scene as its blur and how far down it is moved, the least blurred first.</summary>
    private static (float Sigma, float Offset)[] Shadows(UITest ui)
    {
        var list = new List<(float Sigma, float Offset)>();
        foreach (ShadowPrimitive shadow in ui.Scene.Shadows)
            list.Add((MathF.Round(shadow.Sigma, 3), MathF.Round(shadow.ShapeBounds.Y - shadow.Bounds.Y, 3)));
        list.Sort();
        return [.. list];
    }

    private static (float Sigma, float Offset)[] ShadowsOf(Func<Node> build, bool hover = false)
    {
        Node? node = null;
        using UITest ui = UITest.Mount(() => Stack(node = build()).Padding(40).Theme(MaterialTheme.Light), new Size(400, 240));
        if (hover)
        {
            ui.Window.Move(UITest.CenterOf(node!));
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        }

        return Shadows(ui);
    }

    private static float Deepest((float Sigma, float Offset)[] shadows) => shadows.Length == 0 ? 0 : shadows[^1].Sigma;

    [TestMethod]
    public void ARestingFabAtLevelThreeCastsADeeperShadowThanAHoveredElevatedButtonAtLevelTwo()
    {
        // Source: FabPrimaryContainerTokens.ContainerElevation (Level3, 6 dp) and
        // ElevatedButtonTokens.HoveredContainerElevation (Level2, 3 dp).
        var fab = ShadowsOf(() => MaterialUI.Fab("Add", Glyphs.More, static () => { }));
        var button = ShadowsOf(() => MaterialUI.ElevatedButton("Go", static () => { }), hover: true);
        Assert.HasCount(2, fab);
        Assert.HasCount(2, button);
        Assert.IsGreaterThan(Deepest(button), Deepest(fab), "6 dp is deeper than 3 dp");
        Assert.IsGreaterThan(button[^1].Offset, fab[^1].Offset, "and is cast further down");
    }

    [TestMethod]
    public void EveryControlAtLevelTwoCastsTheSameShadow()
    {
        // Source: ElevatedButtonTokens.HoveredContainerElevation, ElevatedCardTokens.HoverContainerElevation,
        // AssistChipTokens.ElevatedHoverContainerElevation and FloatingToolbar.kt's
        // FloatingToolbarDefaults.StandardFloatingActionButton (defaultElevation = ElevationTokens.Level2).
        var button = ShadowsOf(() => MaterialUI.ElevatedButton("Go", static () => { }), hover: true);
        var card = ShadowsOf(() => MaterialUI.ElevatedCard(Text("Card").Padding(16), static () => { }, "Card"), hover: true);
        var chip = ShadowsOf(() => MaterialUI.ElevatedAssistChip("Chip", static () => { }), hover: true);
        var toolbarFab = ShadowsOf(() => MaterialUI.FloatingToolbarFab("Add", Glyphs.More, static () => { }));
        CollectionAssert.AreEqual(button, card, "a hovered elevated card");
        CollectionAssert.AreEqual(button, chip, "a hovered elevated chip");
        CollectionAssert.AreEqual(button, toolbarFab, "a toolbar's resting FAB");
    }

    [TestMethod]
    public void TheDialogCastsTheLevelThreeShadowASnackbarAndARestingFabCast()
    {
        // Source: DialogTokens.ContainerElevation, SnackbarTokens.ContainerElevation and
        // FabPrimaryContainerTokens.ContainerElevation, all ElevationTokens.Level3.
        var fab = ShadowsOf(() => MaterialUI.Fab("Add", Glyphs.More, static () => { }));
        var snackbar = ShadowsOf(() => Stack(MaterialUI.Snackbar("Saved")).Width(300));
        CollectionAssert.AreEqual(fab, snackbar);

        MaterialDialogSession? session = null;
        Node opener = Stack(Text("Open")).MinHeight(48).Clickable(() => session = MaterialUI.Dialog(WindowHost.Current!, "Title",
            Text("Text"), MaterialUI.TextButton("OK", static () => { })));
        using UITest ui = UITest.Mount(() => Column(opener).Theme(MaterialTheme.Light), new Size(640, 480));
        ui.Click(opener);
        Assert.IsTrue(session!.IsOpen);
        CollectionAssert.AreEqual(fab, Shadows(ui), "the dialog's surface");
    }

    [TestMethod]
    public void AMenuCastsTheLevelTwoShadow()
    {
        // Source: Menu.kt, MenuDefaults.ShadowElevation (MenuTokens.ContainerElevation, ElevationTokens.Level2), the
        // level of ElevatedButtonTokens.HoveredContainerElevation.
        Design previousDesign = AppTheme.Design;
        try
        {
            MaterialDesign.Install();
            var button = ShadowsOf(() => MaterialUI.ElevatedButton("Go", static () => { }), hover: true);
            Node? anchor = null;
            using UITest ui = UITest.Mount(() =>
            {
                anchor = Stack(Text("Actions")).Width(112).Height(48).Clickable(static () => { })
                    .Role(SemanticRole.Button).AccessibleName("Actions");
                MaterialMenus.Attach(anchor, () => [MaterialUI.MenuItem("Run", static () => { })]);
                return Column(anchor).Theme(MaterialTheme.Light);
            }, new Size(280, 180));
            ui.Click(anchor!);
            Assert.HasCount(1, ui.Window.Popups);
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            var list = new List<(float Sigma, float Offset)>();
            foreach (ShadowPrimitive shadow in ui.Window.Popups[0].TestRenderer.LastScene!.Shadows)
                list.Add((MathF.Round(shadow.Sigma, 3), MathF.Round(shadow.ShapeBounds.Y - shadow.Bounds.Y, 3)));
            list.Sort();
            CollectionAssert.AreEqual(button, list.ToArray(), "the menu's container");
        }
        finally
        {
            AppTheme.Design = previousDesign;
        }
    }
}

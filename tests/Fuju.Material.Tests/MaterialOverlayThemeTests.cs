using Fuju;
using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>A modal layer opened from a themed subtree paints with that subtree's theme, as if it were placed inside it.</summary>
[TestClass]
public sealed class MaterialOverlayThemeTests
{
    [TestInitialize]
    public void ReduceMotion() => AppTheme.ReducesMotion = true;

    [TestCleanup]
    public void RestoreMotion() => AppTheme.ReducesMotion = null;

    private static bool Paints(UITest ui, Node node, Color color)
    {
        Rect bounds = UITest.BoundsOf(node);
        foreach (Quad quad in ui.Scene.Quads)
        {
            if (quad.Background == color && MathF.Abs(quad.Bounds.Width - bounds.Width) < 1
                && MathF.Abs(quad.Bounds.Height - bounds.Height) < 1)
                return true;
        }
        return false;
    }

    [TestMethod]
    public void ADialogOpenedInADarkSubtreeIsDarkAndFollowsTheSubtreeWhileOpen()
    {
        var theme = new Signal<Theme>(MaterialTheme.Dark);
        Node open = MaterialUI.TextButton("Open", static () => { });
        using var ui = UITest.Mount(() => Column(Text("Page"), Column(open).Theme(theme)).Theme(MaterialTheme.Light),
            new Size(400, 600));
        Assert.IsTrue(ui.Focus(open));
        using var dialog = MaterialUI.Dialog(ui.Host, "Title", Text("Body"), MaterialUI.TextButton("OK", static () => { }));
        ui.RunAnimations();
        Node surface = ui.FindByTestId("material-dialog-surface");
        Assert.IsTrue(Paints(ui, surface, MaterialTheme.Dark.Get(MaterialColors.SurfaceContainerHigh)),
            "the dialog takes the dark theme of the button that opened it");

        theme.Value = MaterialTheme.Light;
        ui.RunUntilIdle();
        Assert.IsTrue(Paints(ui, surface, MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHigh)),
            "and follows that subtree's theme while it is open");
    }

    [TestMethod]
    public void AModalBottomSheetTakesTheThemeOfTheSubtreeItWasOpenedFrom()
    {
        Node open = MaterialUI.TextButton("Open", static () => { });
        using var ui = UITest.Mount(() => Column(Text("Page"), Column(open).Theme(MaterialTheme.Dark)).Theme(MaterialTheme.Light),
            new Size(400, 600));
        Assert.IsTrue(ui.Focus(open));
        using var sheet = MaterialUI.ModalBottomSheet(ui.Host, Text("Content"));
        ui.RunAnimations();
        Assert.IsTrue(Paints(ui, ui.FindByTestId("material-bottom-sheet"), MaterialTheme.Dark.Get(MaterialColors.SurfaceContainerLow)));
    }
}

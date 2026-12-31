using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>The core's scroll bars as <see cref="MaterialDesign"/> draws them.</summary>
[TestClass]
public sealed class MaterialScrollBarPresenterTests
{
    private readonly Design _design = AppTheme.Design;

    [TestCleanup]
    public void Cleanup()
    {
        AppTheme.ScrollBars = null;
        AppTheme.Design = _design;
    }

    [TestMethod]
    public void AScrollersOwnBarIsAThumbInTheOutlineRoleThatStillDrags()
    {
        MaterialDesign.Install();
        AppTheme.ScrollBars = ScrollBarMode.AlwaysShown;
        // A scheme other than the baseline, whose colours nothing can hold as constants.
        Theme theme = MaterialTheme.Dynamic(Color.Hex(0x00695C), ThemeVariant.Light); // Ours: any seed that is not the baseline's.
        ScrollViewNode scroller = null!;
        using var ui = UITest.Mount(() => Column(scroller = ScrollView(Stack().Width(100).Height(4000)).Grow()).AlignItems(Align.Stretch).Theme(theme), new Size(200, 300));
        ui.RunUntilIdle();

        Color outline = theme.Get(MaterialColors.Outline).WithAlpha(MaterialScrollbarDefaults.ThumbOpacity);
        Quad thumb = ui.Scene.Quads.ToArray().Single(quad => quad.Bounds.Left > 180);
        Assert.AreEqual(outline, thumb.Background, "nothing but the thumb is drawn");
        Assert.AreEqual(MaterialScrollbarDefaults.ThumbMinLength, thumb.Bounds.Height, 0.01f);

        var press = new Point(thumb.Bounds.Left + 1, thumb.Bounds.Top + 10);
        ui.Window.Down(press);
        ui.Window.Move(new Point(press.X, press.Y + 100));
        ui.Window.Up(new Point(press.X, press.Y + 100));
        Assert.IsGreaterThan(500, scroller.ScrollOffset.Y);
    }
}

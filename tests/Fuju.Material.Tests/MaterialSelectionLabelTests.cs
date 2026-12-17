using Fuju.Accessibility;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialSelectionLabelTests
{
    [TestMethod]
    [DataRow(SemanticRole.Switch)]
    [DataRow(SemanticRole.CheckBox)]
    [DataRow(SemanticRole.RadioButton)]
    public void ALongLabelWrapsInsideTheSameClickableRowInEitherDirection(SemanticRole role)
    {
        const string label = "Use the system accent colour for controls and other highlights in this window";
        var selected = new Signal<bool>(false);
        Node control = role switch
        {
            SemanticRole.Switch => MaterialUI.Switch(() => selected.Value, value => selected.Value = value, label),
            SemanticRole.CheckBox => MaterialUI.Checkbox(() => selected.Value, value => selected.Value = value, label),
            _ => MaterialUI.RadioButton(() => selected.Value, () => selected.Value = true, label),
        };
        using var ui = UITest.Mount(() => Column(control).Padding(16).AlignItems(Align.Start), new Size(220, 300));
        foreach (var direction in new[] { LayoutDirection.LeftToRight, LayoutDirection.RightToLeft })
        {
            selected.Value = false;
            ui.Host.AppWindow.Direction = direction;
            ui.RunUntilIdle();
            Rect row = UITest.BoundsOf(control);
            Rect text = UITest.BoundsOf(ui.FindByText(label));
            Assert.IsTrue(text.X >= row.X && text.Right <= row.Right, "the text stays inside its target");
            Assert.IsTrue(text.Height > 48 && text.Y >= row.Y && text.Bottom <= row.Bottom,
                "the row grows to include every line");

            var lastLine = new Point(text.X + text.Width / 2, text.Bottom - 6);
            ui.Window.Down(lastLine);
            ui.Window.Up(lastLine);
            ui.RunUntilIdle();
            Assert.IsTrue(selected.Value);
            Assert.AreEqual(true, ui.FindAccessible(role, label).Toggled);
        }
    }
}

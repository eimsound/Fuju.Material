using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>Disabled colours that Compose derives from the scheme's roles at an opacity follow a generated scheme.</summary>
[TestClass]
public sealed class MaterialDisabledColorsTests
{
    private static bool HasBorder(UITest ui, Node node, Color color)
    {
        Rect bounds = UITest.BoundsOf(node);
        foreach (Quad quad in ui.Scene.Quads)
            if (quad.BorderColor == color && quad.Bounds.X >= bounds.X - 1 && quad.Bounds.Right <= bounds.Right + 1 &&
                quad.Bounds.Y >= bounds.Y - 1 && quad.Bounds.Bottom <= bounds.Bottom + 1)
                return true;
        return false;
    }

    private static bool HasText(UITest ui, Node node, Color color)
    {
        Rect bounds = UITest.BoundsOf(node);
        foreach (MonoSprite sprite in ui.Scene.MonoSprites)
            if (sprite.Color == color && sprite.Bounds.X >= bounds.X - 1 && sprite.Bounds.Right <= bounds.Right + 1)
                return true;
        return false;
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void DisabledOutlinesAndContentFollowAGeneratedScheme(bool dark)
    {
        Color seed = Color.Hex(0x00A040);
        MaterialColorScheme scheme = MaterialColorScheme.Expressive(seed, dark);
        Theme theme = MaterialTheme.With(scheme);
        Assert.AreNotEqual(MaterialTheme.Light.Get(MaterialColors.OnSurface), scheme.OnSurface, "the seed moves the roles");
        Node button = MaterialUI.OutlinedButton("Send", static () => { }).Enabled(false);
        Node icon = MaterialUI.OutlinedToggleIconButton("Pin", Glyphs.Add, static () => false, static _ => { }).Enabled(false);
        Node segmented = MaterialUI.MultiChoiceSegmentedButton(() => new HashSet<int>(), static (_, _) => { },
            new MaterialSegmentedButtonItem("Week", enabled: false));
        Node chip = MaterialUI.AssistChip("Book", static () => { }).Enabled(false);
        using var ui = UITest.Mount(() => Column(button, icon, segmented, chip).Padding(8).Theme(theme), new Size(320, 320));
        ui.RunAnimations();

        // Source: ButtonDefaults.outlinedButtonBorder(enabled = false): outlineVariant at 0.10.
        Assert.IsTrue(HasBorder(ui, button, scheme.OutlineVariant.WithAlpha(0.10f)), "the outlined button's disabled outline");
        // Source: IconButtonDefaults.outlinedIconToggleButtonVibrantBorder(enabled = false, checked = false): outlineVariant at 0.38.
        Assert.IsTrue(HasBorder(ui, icon, scheme.OutlineVariant.WithAlpha(0.38f)), "an unchecked outlined toggle icon button's disabled outline");
        // Source: SegmentedButtonDefaults.colors: outline at 0.12 and on-surface at 0.38.
        Assert.IsTrue(HasBorder(ui, segmented, scheme.Outline.WithAlpha(0.12f)), "the segment's disabled outline");
        Assert.IsTrue(HasText(ui, segmented, scheme.OnSurface.WithAlpha(0.38f)), "the segment's disabled label");
        // Source: AssistChipDefaults.assistChipBorder(enabled = false): on-surface at 0.12.
        Assert.IsTrue(HasBorder(ui, chip, scheme.OnSurface.WithAlpha(0.12f)), "the chip's disabled outline");
    }

    [TestMethod]
    public void TheBaselineThemesKeepTheBaselineDisabledColours()
    {
        foreach (Theme theme in new[] { MaterialTheme.Light, MaterialTheme.Dark })
        {
            Assert.AreEqual(theme.Get(MaterialColors.OnSurface).WithAlpha(0.12f), theme.Get(MaterialDisabledColors.OnSurfaceOutline));
            Assert.AreEqual(theme.Get(MaterialColors.OnSurface).WithAlpha(0.38f), theme.Get(MaterialDisabledColors.OnSurfaceContent));
            Assert.AreEqual(theme.Get(MaterialColors.Outline).WithAlpha(0.12f), theme.Get(MaterialDisabledColors.OutlineFaint));
            Assert.AreEqual(theme.Get(MaterialColors.OutlineVariant).WithAlpha(0.10f), theme.Get(MaterialDisabledColors.OutlineVariantFaint));
            Assert.AreEqual(theme.Get(MaterialColors.OutlineVariant).WithAlpha(0.38f), theme.Get(MaterialDisabledColors.OutlineVariantDimmed));
        }
    }
}

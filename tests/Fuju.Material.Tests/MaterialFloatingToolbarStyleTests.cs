using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>The colours, padding, shape and shadows a caller gives a floating toolbar, against FloatingToolbar.kt's
/// <c>colors</c>, <c>contentPadding</c>, <c>shape</c>, <c>expandedShadowElevation</c> and
/// <c>collapsedShadowElevation</c>.</summary>
[TestClass]
public sealed class MaterialFloatingToolbarStyleTests
{
    private static readonly MaterialFloatingToolbarColors Tertiary = new(MaterialColors.TertiaryContainer,
        MaterialColors.OnTertiaryContainer, MaterialColors.Secondary, MaterialColors.OnSecondary);

    private static Quad SurfaceOf(UITest ui, Node node)
    {
        Rect bounds = UITest.BoundsOf(node);
        foreach (Quad quad in ui.Scene.Quads)
            if (MathF.Abs(quad.Bounds.X - bounds.X) < .5f && MathF.Abs(quad.Bounds.Y - bounds.Y) < .5f &&
                MathF.Abs(quad.Bounds.Width - bounds.Width) < .5f && MathF.Abs(quad.Bounds.Height - bounds.Height) < .5f)
                return quad;
        Assert.Fail($"no quad at {bounds}");
        return default;
    }

    private static bool CastsShadow(UITest ui, Node node)
    {
        Rect bounds = UITest.BoundsOf(node);
        foreach (ShadowPrimitive s in ui.Scene.Shadows)
            if (MathF.Abs(s.ShapeBounds.X - bounds.X) < 2 && MathF.Abs(s.ShapeBounds.Width - bounds.Width) < 3)
                return true;
        return false;
    }

    private static bool Painted(UITest ui, Node node, Color color)
    {
        Rect bounds = UITest.BoundsOf(node);
        foreach (MonoSprite s in ui.Scene.MonoSprites)
            if (s.Color == color && s.Bounds.X >= bounds.X - 1 && s.Bounds.Right <= bounds.Right + 1)
                return true;
        return false;
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void AToolbarTakesTheCallersColoursPaddingCornerAndShadows(bool vertical)
    {
        var expanded = new Signal<bool>(true);
        Node action = Text("Go").TestId("go");
        Node[] content = [action];
        Node toolbar = vertical
            ? MaterialUI.VerticalFloatingToolbar(() => expanded.Value, content, colors: Tertiary,
                contentPadding: new Insets(20, 4, 12, 6), cornerRadius: MaterialCorners.Medium,
                expandedShadowElevation: 6, collapsedShadowElevation: 0)
            : MaterialUI.HorizontalFloatingToolbar(() => expanded.Value, content, colors: Tertiary,
                contentPadding: new Insets(20, 4, 12, 6), cornerRadius: MaterialCorners.Medium,
                expandedShadowElevation: 6, collapsedShadowElevation: 0);
        using var ui = UITest.Mount(() => Column(toolbar).Padding(20), new Size(400, 400));
        ui.RunAnimations();
        Quad surface = SurfaceOf(ui, toolbar);
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.TertiaryContainer), surface.Background);
        Assert.AreEqual(12, surface.CornerRadii.TopLeft, .01f, "the corner is the caller's");
        Assert.IsTrue(Painted(ui, action, MaterialTheme.Light.Get(MaterialColors.OnTertiaryContainer)), "the content colour is the caller's");
        Rect box = UITest.BoundsOf(toolbar), go = UITest.BoundsOf(action);
        if (vertical)
        {
            Assert.AreEqual(4, go.Y - box.Y, .5f, "the top padding is the caller's");
            Assert.AreEqual(6, box.Bottom - go.Bottom, .5f, "the bottom padding is the caller's");
            Assert.AreEqual(go.X - box.X - 20, box.Right - go.Right - 12, .5f, "the content is centred within the start and end padding");
        }
        else
        {
            Assert.AreEqual(20, go.X - box.X, .5f, "the start padding is the caller's");
            Assert.AreEqual(12, box.Right - go.Right, .5f, "the end padding is the caller's");
        }
        Assert.IsTrue(CastsShadow(ui, toolbar), "an expanded toolbar casts the expanded shadow");
        expanded.Value = false;
        ui.RunAnimations();
        Assert.IsFalse(CastsShadow(ui, toolbar), "a collapsed one casts the collapsed shadow, none");
    }

    [TestMethod]
    public void AToolbarWithAFabTakesTheCallersColoursPaddingCornerAndShadows()
    {
        var expanded = new Signal<bool>(true);
        Node action = Text("Go").TestId("go");
        Node fab = MaterialUI.FloatingToolbarFab("Add", Glyphs.Add, () => { }, colors: Tertiary).TestId("fab");
        MaterialFloatingToolbarNode toolbar = MaterialUI.HorizontalFloatingToolbarWithFab(() => expanded.Value, fab, [action],
            colors: Tertiary, contentPadding: new Insets(20, 4, 12, 6), cornerRadius: MaterialCorners.Small,
            expandedShadowElevation: 0, collapsedShadowElevation: 3);
        using var ui = UITest.Mount(() => Column(toolbar).Padding(20), new Size(400, 300));
        ui.RunAnimations();
        Node surface = toolbar.Children[0];
        Quad quad = SurfaceOf(ui, surface);
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.TertiaryContainer), quad.Background);
        Assert.AreEqual(8, quad.CornerRadii.TopLeft, .01f);
        Assert.IsTrue(Painted(ui, action, MaterialTheme.Light.Get(MaterialColors.OnTertiaryContainer)));
        Rect box = UITest.BoundsOf(surface), go = UITest.BoundsOf(action);
        Assert.AreEqual(20, go.X - box.X, .5f, "the start padding is the caller's");
        Assert.AreEqual(12, box.Right - go.Right, .5f, "the end padding is the caller's");
        Assert.AreEqual(go.Y - box.Y - 4, box.Bottom - go.Bottom - 6, .5f,
            "the content is centred across the toolbar within the caller's top and bottom padding");
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.Secondary), SurfaceOf(ui, fab).Background,
            "the FAB takes the colours' FAB container");
        Assert.IsFalse(CastsShadow(ui, surface), "the expanded shadow is the caller's, none");
        expanded.Value = false;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.IsTrue(UITest.BoundsOf(surface).Width > 4, $"the toolbar is still narrowing, {UITest.BoundsOf(surface).Width}");
        Assert.IsTrue(CastsShadow(ui, surface), "the collapsing toolbar moves toward the caller's collapsed shadow");
    }

    [TestMethod]
    public void TheDefaultsAreTheStandardAndVibrantColours()
    {
        Assert.AreEqual(MaterialColors.SurfaceContainer, MaterialFloatingToolbarColors.Standard.ToolbarContainer);
        Assert.AreEqual(MaterialColors.OnSurface, MaterialFloatingToolbarColors.Standard.ToolbarContent);
        Assert.AreEqual(MaterialColors.PrimaryContainer, MaterialFloatingToolbarColors.Standard.FabContainer);
        Assert.AreEqual(MaterialColors.PrimaryContainer, MaterialFloatingToolbarColors.Vibrant.ToolbarContainer);
        Assert.AreEqual(MaterialColors.TertiaryContainer, MaterialFloatingToolbarColors.Vibrant.FabContainer);
        Assert.AreEqual(MaterialColors.OnTertiaryContainer, MaterialFloatingToolbarColors.Vibrant.FabContent);
    }

    [TestMethod]
    public void ANegativeOrUnboundedPaddingOrElevationIsRefused()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            MaterialUI.HorizontalFloatingToolbar(() => true, [Text("a")], contentPadding: new Insets(-1)));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            MaterialUI.HorizontalFloatingToolbar(() => true, [Text("a")], expandedShadowElevation: float.NaN));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            MaterialUI.HorizontalFloatingToolbarWithFab(() => true, Text("f"), [Text("a")], collapsedShadowElevation: -2));
    }
}

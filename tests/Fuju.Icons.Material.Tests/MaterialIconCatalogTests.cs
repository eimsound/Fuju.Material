namespace Fuju.Icons.Material.Tests;

[TestClass]
public sealed class MaterialIconCatalogTests
{
    [TestMethod]
    public void EveryPinnedNameIsListedOnceInOrderAndDecodesForEachStyle()
    {
        foreach (MaterialIconStyle style in Enum.GetValues<MaterialIconStyle>())
        {
            Assert.AreEqual(4304, MaterialIconCatalog.Count(style), style.ToString());
            string? previous = null;
            for (int i = 0; i < MaterialIconCatalog.Count(style); i++)
            {
                string name = MaterialIconCatalog.NameAt(style, i);
                if (previous is not null)
                    Assert.IsLessThan(0, string.CompareOrdinal(previous, name), $"{style}/{name}");
                previous = name;

                VectorPath path = MaterialIconCatalog.Get(style, i);
                Assert.IsFalse(path.IsEmpty, $"{style}/{name}");
                Assert.AreEqual(new Rect(0, 0, 24, 24), path.ViewBox, $"{style}/{name}");
                Rect bounds = path.Bounds;
                Assert.IsTrue(float.IsFinite(bounds.X) && float.IsFinite(bounds.Y) &&
                              float.IsFinite(bounds.Width) && float.IsFinite(bounds.Height) &&
                              bounds.Width > 0 && bounds.Height > 0, $"{style}/{name}: invalid bounds");
                Assert.AreSame(path, MaterialIconCatalog.Get(style, name), $"{style}/{name}");
            }
        }
    }

    [TestMethod]
    public void RepresentativeStylesAndAliasesResolveToTheirProperties()
    {
        Assert.AreEqual(MaterialIcons.Outlined.Home,
            MaterialIconCatalog.Get(MaterialIconStyle.Outlined, "Home"));
        Assert.AreEqual(MaterialIcons.Rounded.Settings,
            MaterialIconCatalog.Get(MaterialIconStyle.Rounded, "Settings"));
        Assert.AreEqual(MaterialIcons.Sharp.ArrowBack,
            MaterialIconCatalog.Get(MaterialIconStyle.Sharp, "ArrowBack"));
        Assert.AreEqual(MaterialIcons.Outlined.AccessAlarm, MaterialIcons.Outlined.AccessAlarms);
        int homeIndex = MaterialIconCatalog.IndexOf(MaterialIconStyle.Outlined, "Home");
        Assert.IsTrue(homeIndex >= 0);
        Assert.AreEqual("Home", MaterialIconCatalog.NameAt(MaterialIconStyle.Outlined, homeIndex));
        Assert.IsNull(MaterialIconCatalog.TryGet(MaterialIconStyle.Sharp, "home"));
    }

}

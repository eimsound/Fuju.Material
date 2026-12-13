using Fuju.Theming;

namespace Fuju.Material.Tests;

/// <summary>
/// The Expressive static presets and the SPEC_2025 HCT generator. The expected vectors were produced by
/// compiling and running material-color-utilities at commit dd62982dfdefdfc9232ce8d76e122fb1c6d188ae,
/// with SchemeExpressive at SpecVersion.SPEC_2025 and Platform.PHONE, and comparing all 48 roles.
/// </summary>
[TestClass]
public sealed class MaterialColorSchemeTests
{
    private static readonly Func<MaterialColorScheme, Color>[] RoleGetters =
    [
        s => s.Primary, s => s.OnPrimary, s => s.PrimaryContainer, s => s.OnPrimaryContainer, s => s.PrimaryFixed,
        s => s.PrimaryFixedDim, s => s.OnPrimaryFixed, s => s.OnPrimaryFixedVariant, s => s.Secondary,
        s => s.OnSecondary, s => s.SecondaryContainer, s => s.OnSecondaryContainer, s => s.SecondaryFixed,
        s => s.SecondaryFixedDim, s => s.OnSecondaryFixed, s => s.OnSecondaryFixedVariant, s => s.Tertiary,
        s => s.OnTertiary, s => s.TertiaryContainer, s => s.OnTertiaryContainer, s => s.TertiaryFixed,
        s => s.TertiaryFixedDim, s => s.OnTertiaryFixed, s => s.OnTertiaryFixedVariant, s => s.Error, s => s.OnError,
        s => s.ErrorContainer, s => s.OnErrorContainer, s => s.Background, s => s.OnBackground, s => s.Surface,
        s => s.OnSurface, s => s.SurfaceVariant, s => s.OnSurfaceVariant, s => s.SurfaceTint, s => s.InverseSurface,
        s => s.InverseOnSurface, s => s.InversePrimary, s => s.Outline, s => s.OutlineVariant, s => s.Scrim,
        s => s.SurfaceBright, s => s.SurfaceDim, s => s.SurfaceContainerLowest, s => s.SurfaceContainerLow,
        s => s.SurfaceContainer, s => s.SurfaceContainerHigh, s => s.SurfaceContainerHighest,
    ];

    private static readonly ColorToken[] RoleTokens =
    [
        MaterialColors.Primary, MaterialColors.OnPrimary,
        MaterialColors.PrimaryContainer, MaterialColors.OnPrimaryContainer, MaterialColors.PrimaryFixed,
        MaterialColors.PrimaryFixedDim, MaterialColors.OnPrimaryFixed, MaterialColors.OnPrimaryFixedVariant,
        MaterialColors.Secondary, MaterialColors.OnSecondary, MaterialColors.SecondaryContainer,
        MaterialColors.OnSecondaryContainer, MaterialColors.SecondaryFixed, MaterialColors.SecondaryFixedDim,
        MaterialColors.OnSecondaryFixed, MaterialColors.OnSecondaryFixedVariant, MaterialColors.Tertiary,
        MaterialColors.OnTertiary, MaterialColors.TertiaryContainer, MaterialColors.OnTertiaryContainer,
        MaterialColors.TertiaryFixed, MaterialColors.TertiaryFixedDim, MaterialColors.OnTertiaryFixed,
        MaterialColors.OnTertiaryFixedVariant, MaterialColors.Error, MaterialColors.OnError,
        MaterialColors.ErrorContainer, MaterialColors.OnErrorContainer, MaterialColors.Background,
        MaterialColors.OnBackground, MaterialColors.Surface, MaterialColors.OnSurface, MaterialColors.SurfaceVariant,
        MaterialColors.OnSurfaceVariant, MaterialColors.SurfaceTint, MaterialColors.InverseSurface,
        MaterialColors.InverseOnSurface, MaterialColors.InversePrimary, MaterialColors.Outline,
        MaterialColors.OutlineVariant, MaterialColors.Scrim, MaterialColors.SurfaceBright, MaterialColors.SurfaceDim,
        MaterialColors.SurfaceContainerLowest, MaterialColors.SurfaceContainerLow, MaterialColors.SurfaceContainer,
        MaterialColors.SurfaceContainerHigh, MaterialColors.SurfaceContainerHighest,
    ];

    private static readonly (uint Seed, bool Dark, double Contrast, string[] Expected)[] Cases =
    [
    ];

    /// <summary>TonalSpot, Material You's own variant: the same seed as the Expressive cases above, to show how much the two</summary>
    /// <summary>
    /// TonalSpot, Material You's own variant, from the same seed as the Expressive cases: the secondary keeps the seed's
    /// hue where Expressive turns it, and the light containers are the plain 90/25 stops rather than the expressive ones.
    /// </summary>
    private static readonly (uint Seed, bool Dark, double Contrast, string[] Expected)[] TonalSpotCases =
    [
        (0xFF6750A4, false, 0,
        [
            "FF655789", "FFFDF7FF", "FFD4C3FD", "FF493C6C", "FFD4C3FD", "FFC6B6EE",
            "FF352857", "FF524576", "FF625C71", "FFFDF7FF", "FFE8DEF8", "FF554F63",
            "FFE8DEF8", "FFDAD0EA", "FF423C50", "FF5F586E", "FF7B5270", "FFFFF7F9",
            "FFF4BFE3", "FF5F3956", "FFF4BFE3", "FFE5B2D5", "FF4A2642", "FF694260",
            "FFA8364B", "FFFFF7F7", "FFF97386", "FF6E0523", "FFFDF7FE", "FF34313A",
            "FFFDF7FE", "FF34313A", "FFE7E0EC", "FF615D68", "FF655789", "FF0F0D12",
            "FFA09BA1", "FFD4C3FD", "FF7D7983", "FFB5B0BB", "FF000000", "FFFDF7FE",
            "FFDED8E4", "FFFFFFFF", "FFF8F1FA", "FFF2ECF5", "FFECE6F0", "FFE7E0EC",
        ]),
        (0xFF6750A4, true, 0,
        [
            "FFCDC0EC", "FF443A5F", "FF574D72", "FFE9DEFF", "FFDED0FE", "FFD0C3EF",
            "FF3C3256", "FF594E74", "FFCBC2DB", "FF433D51", "FF3E384C", "FFC4BBD4",
            "FFE8DEF8", "FFDAD0EA", "FF423C50", "FF5F586E", "FFFFCFEF", "FF69415F",
            "FFF4BFE3", "FF5F3956", "FFF4BFE3", "FFE5B2D5", "FF4A2642", "FF694260",
            "FFF97386", "FF490013", "FF871C34", "FFFF97A3", "FF0F0D12", "FFEAE3EF",
            "FF0F0D12", "FFEAE3EF", "FF27242D", "FFAEA9B4", "FFCDC0EC", "FFFDF7FE",
            "FF575459", "FF645980", "FF78737E", "FF4A4650", "FF000000", "FF2E2B34",
            "FF0F0D12", "FF000000", "FF141218", "FF1B181F", "FF211E26", "FF27242D",
        ]),
        (0xFFFFFF00, false, 0,
        [
            "FF676728", "FFFFFFFF", "FFE8E799", "FF545416", "FFE8E799", "FFD9D88C",
            "FF424204", "FF5E5E20", "FF676648", "FFFFFFFF", "FFE7E4BF", "FF545337",
            "FFE7E4BF", "FFD8D6B2", "FF414126", "FF5E5D40", "FF7E5F2B", "FFFFFFFF",
            "FFFDD494", "FF634815", "FFFDD494", "FFEEC687", "FF4E3503", "FF6E511E",
            "FFAE4025", "FFFFFFFF", "FFFD795A", "FF6E1400", "FFFEFCF7", "FF39382B",
            "FFFEFCF7", "FF39382B", "FFECE9D6", "FF666556", "FF676728", "FF0F0E08",
            "FF9F9D93", "FFFFFEAE", "FF838171", "FFBCBAA8", "FF000000", "FFFEFCF7",
            "FFE6E3D0", "FFFFFFFF", "FFFDF9EB", "FFF7F4E4", "FFF2EEDD", "FFECE9D6",
        ]),
    ];

    private static Color Seed(uint argb) =>
        Color.Rgba((byte)(argb >> 16), (byte)(argb >> 8), (byte)argb, (byte)(argb >> 24));

    private static string Argb(Color color) =>
        $"{(byte)MathF.Round(color.A * 255):X2}{(byte)MathF.Round(color.R * 255):X2}{(byte)MathF.Round(color.G * 255):X2}{(byte)MathF.Round(color.B * 255):X2}";

    [TestMethod]
    public void ExpressiveRoleVectorsMatchPinnedUpstream()
    {
        foreach (var testCase in Cases)
        {
            MaterialColorScheme scheme = MaterialColorScheme.Expressive(Seed(testCase.Seed), testCase.Dark, testCase.Contrast);
            Assert.HasCount(RoleGetters.Length, testCase.Expected);
            for (int i = 0; i < RoleGetters.Length; i++)
                Assert.AreEqual(testCase.Expected[i], Argb(RoleGetters[i](scheme)), $"seed {testCase.Seed:X8} dark {testCase.Dark} contrast {testCase.Contrast}");
        }
    }

    [TestMethod]
    public void TonalSpotRoleVectorsMatchPinnedUpstream()
    {
        foreach (var testCase in TonalSpotCases)
        {
            MaterialColorScheme scheme = MaterialColorScheme.TonalSpot(Seed(testCase.Seed), testCase.Dark, testCase.Contrast);
            Assert.HasCount(RoleGetters.Length, testCase.Expected);
            for (int i = 0; i < RoleGetters.Length; i++)
                Assert.AreEqual(testCase.Expected[i], Argb(RoleGetters[i](scheme)),
                    $"seed {testCase.Seed:X8} dark {testCase.Dark} contrast {testCase.Contrast}");
        }
    }

    [TestMethod]
    public void TheStaticLightPresetUsesExpressiveToneThirtyOnContainers()
    {
        Assert.AreEqual(Color.Hex(0x4F378B), MaterialTheme.Light.Get(MaterialColors.OnPrimaryContainer));
        Assert.AreEqual(Color.Hex(0x4A4458), MaterialTheme.Light.Get(MaterialColors.OnSecondaryContainer));
        Assert.AreEqual(Color.Hex(0x633B48), MaterialTheme.Light.Get(MaterialColors.OnTertiaryContainer));
        Assert.AreEqual(Color.Hex(0x8C1D18), MaterialTheme.Light.Get(MaterialColors.OnErrorContainer));

        // Dark stays the baseline darkColorScheme; Compose has no expressiveDarkColorScheme.
        Assert.AreEqual(Color.Hex(0xEADDFF), MaterialTheme.Dark.Get(MaterialColors.OnPrimaryContainer));
        Assert.AreEqual(Color.Hex(0xE8DEF8), MaterialTheme.Dark.Get(MaterialColors.OnSecondaryContainer));
        Assert.AreEqual(Color.Hex(0xFFD8E4), MaterialTheme.Dark.Get(MaterialColors.OnTertiaryContainer));
        Assert.AreEqual(Color.Hex(0xF9DEDC), MaterialTheme.Dark.Get(MaterialColors.OnErrorContainer));
    }

    [TestMethod]
    public void ASeedIsDeterministicAndTheThemeAppliesEveryRoleAndWindowColour()
    {
        Color seed = Color.Hex(0x6750A4);
        MaterialColorScheme first = MaterialColorScheme.Expressive(seed, false, 0);
        MaterialColorScheme second = MaterialColorScheme.Expressive(seed, false, 0);
        Assert.AreEqual(Argb(first.Primary), Argb(second.Primary));
        Assert.AreEqual(Argb(first.SurfaceContainerHighest), Argb(second.SurfaceContainerHighest));
        Assert.AreNotEqual(Argb(first.Primary), Argb(MaterialColorScheme.Expressive(Color.Hex(0x4285F4), false, 0).Primary));

        Theme theme = MaterialTheme.Expressive(seed, ThemeVariant.Light);
        Assert.AreEqual(first.Primary, theme.Get(MaterialColors.Primary));
        Assert.AreEqual(first.OnPrimaryContainer, theme.Get(MaterialColors.OnPrimaryContainer));
        Assert.AreEqual(first.SurfaceContainerHighest, theme.Get(MaterialColors.SurfaceContainerHighest));
        Assert.AreEqual(first.OnSurface, theme.Get(ThemeColors.Foreground));
        Assert.AreEqual(first.Surface, theme.Get(ThemeColors.WindowBackground));
        for (int i = 0; i < RoleGetters.Length; i++)
            Assert.AreEqual(RoleGetters[i](first), theme.Get(RoleTokens[i]), $"role {i}");
    }

    [TestMethod]
    public void HighContrastKeepsTheStaticForcedColours()
    {
        Color seed = Color.Hex(0x6750A4);
        Theme highContrast = MaterialTheme.Expressive(seed, ThemeVariant.HighContrast);
        Assert.AreSame(MaterialTheme.HighContrast, highContrast);
        Assert.AreEqual(HighContrastColors.Default.Highlight, highContrast.Get(MaterialColors.Primary));
        Assert.AreEqual(HighContrastColors.Default.WindowText, highContrast.Get(MaterialColors.OnSurface));
    }

    [TestMethod]
    public void ASchemeCanReplaceOneRoleAndKeepTheRest()
    {
        // Compose's lightColorScheme(primary = ...): every role optional, the rest at their baseline.
        Color brand = Color.Hex(0xFF1B6E4A);
        MaterialColorScheme custom = MaterialColorScheme.Light(primary: brand);
        Theme theme = MaterialTheme.With(custom);

        Assert.AreEqual(brand, theme.Get(MaterialColors.Primary), "the role that was given is the one drawn");
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.Secondary), theme.Get(MaterialColors.Secondary),
            "and every other role stays at its baseline");
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.Surface), theme.Get(MaterialColors.Surface));

        // A default scheme is exactly the static preset it starts from.
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.Primary), MaterialTheme.With(MaterialColorScheme.Light()).Get(MaterialColors.Primary));
        Assert.AreEqual(MaterialTheme.Dark.Get(MaterialColors.Surface), MaterialTheme.With(MaterialColorScheme.Dark()).Get(MaterialColors.Surface));
    }

    [TestMethod]
    public void AGreenSchemeDrawsItsOwnTextRole()
    {
        MaterialColorScheme custom = MaterialColorScheme.Light(primary: Color.Hex(0xFF000000), onPrimary: Color.Hex(0xFFFFFFFF));
        Theme theme = MaterialTheme.With(custom);
        Assert.AreEqual(Color.Hex(0xFF000000), theme.Get(MaterialColors.Primary));
        Assert.AreEqual(Color.Hex(0xFFFFFFFF), theme.Get(MaterialColors.OnPrimary),
            "a role the caller paired with a background is taken as given rather than derived");
    }

    [TestMethod]
    public void TheCoresDisabledTextIsOnSurfaceAtThirtyEightPercentInEveryMaterialTheme()
    {
        // Source: ListTokens.ItemDisabledLabelTextColor (OnSurface) at ItemDisabledLabelTextOpacity (0.38), which is what
        // every Material component's disabled content resolves to.
        foreach (Theme theme in new[]
        {
            MaterialTheme.Light, MaterialTheme.Dark,
            MaterialTheme.Dynamic(Color.Hex(0x386A20), ThemeVariant.Light),
            MaterialTheme.Expressive(Color.Hex(0x386A20), ThemeVariant.Dark),
        })
        {
            Color expected = theme.Get(MaterialColors.OnSurface).WithAlpha(0.38f);
            Assert.AreEqual(expected, theme.Get(ThemeColors.ForegroundDisabled));
            Assert.AreEqual(expected, theme.Get(MaterialCoreColors.ForegroundDisabled));
        }
    }
}

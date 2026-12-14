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
        // Yellow hues are the palette's one special case: the tone 99 the light surfaces take is the average of tones 98
        // and 100 rather than a computed tone, and that average rounds its channels — mcu's Math.round — where the first
        // port of it truncated them, which put every yellow-seeded light surface a shade dark.
        (0xFFFFFF00, false, 0,
        [
            "FF3E3E00", "FFC5C550", "FFE9E870", "FF555500", "FFE9E870", "FFDADA63",
            "FF424200", "FF5F5F00", "FF566483", "FFFFFFFF", "FFD8E2FF", "FF445270",
            "FFD8E2FF", "FFC6D4F8", "FF313F5C", "FF4D5B7A", "FF4261AF", "FFFFFFFF",
            "FF9EB7FF", "FF05317F", "FF9EB7FF", "FF8BA9FC", "FF001C53", "FF163B88",
            "FFB23D21", "FFFFFFFF", "FFFA7150", "FF671200", "FFFFFDE8", "FF3A3A00",
            "FFFFFDE8", "FF3A3A00", "FFEEED86", "FF68680B", "FF3E3E00", "FF0F0F00",
            "FFA09F79", "FFFDFD81", "FF84842A", "FFBEBE5D", "FF000000", "FFFFFDE8",
            "FFE9E86E", "FFFFFFFF", "FFFEFCC3", "FFF9F7B1", "FFF3F29C", "FFEEED86",
        ]),
        (0xFFFFFF00, true, 0,
        [
            "FFF9F89E", "FF5F5F15", "FF4C4C01", "FFD9D882", "FFE8E78F", "FFDAD982",
            "FF424200", "FF5E5E15", "FFBFC6DC", "FF384052", "FF1E2636", "FF9CA4B9",
            "FFE0E8FF", "FFD2DAF0", "FF3B4355", "FF575F72", "FFB3C5FF", "FF173B88",
            "FF9EB7FF", "FF05317F", "FF9EB7FF", "FF8BA9FC", "FF001C53", "FF163B88",
            "FFFE7453", "FF450900", "FF881F05", "FFFF9B82", "FF0F0F07", "FFEAE8BD",
            "FF0F0F07", "FFEAE8BD", "FF272712", "FFAEAD86", "FFF9F89E", "FFFDF9EC",
            "FF57554B", "FF626219", "FF787754", "FF4A492A", "FF000000", "FF2D2D14",
            "FF0F0F07", "FF000000", "FF14140A", "FF1A1A0D", "FF212010", "FF272712",
        ]),
        (0xFFFFFF00, false, -1,
        [
            "FF686800", "FFFFFFFF", "FFE9E870", "FF555500", "FFE9E870", "FFDADA63",
            "FF424200", "FF5F5F00", "FF566483", "FFFFFFFF", "FFD8E2FF", "FF445270",
            "FFD8E2FF", "FFC6D4F8", "FF313F5C", "FF4D5B7A", "FF4261AF", "FFFFFFFF",
            "FF9EB7FF", "FF05317F", "FF9EB7FF", "FF8BA9FC", "FF001C53", "FF163B88",
            "FFB23D21", "FFFFFFFF", "FFFA7150", "FF671200", "FFFFFDE8", "FF3A3A00",
            "FFFFFDE8", "FF3A3A00", "FFEEED86", "FF68680B", "FF686800", "FF0F0F00",
            "FFA09F79", "FF959525", "FF84842A", "FFBEBE5D", "FF000000", "FFFFFDE8",
            "FFE9E86E", "FFFFFFFF", "FFFEFCC3", "FFF9F7B1", "FFF3F29C", "FFEEED86",
        ]),
        (0xFF6750A4, false, -1,
        [
            "FF6850A5", "FFFDF7FF", "FFCAB6FF", "FF442C7F", "FFCAB6FF", "FFBEA5FF", "FF2F1369", "FF4D3689", "FF4D6645",
            "FFEBFFE0", "FFD3F1C7", "FF435B3C", "FFD3F1C7", "FFC5E2BA", "FF31492B", "FF4D6645", "FF376B21", "FFECFFDC",
            "FFC2FFA2", "FF31641B", "FFC2FFA2", "FFB4F095", "FF1E5107", "FF3B6F24", "FFAC3149", "FFFFF7F7", "FFF76A80",
            "FF68001F", "FFFFF7FF", "FF3D2A51", "FFFFF7FF", "FF3D2A51", "FFEFDBFF", "FF6B5681", "FF6850A5", "FF130A1E",
            "FFA697B2", "FF9A82DB", "FF88729E", "FFC1A8D8", "FF000000", "FFFFF7FF", "FFE9D1FF", "FFFFFFFF", "FFFBF0FF",
            "FFF7E9FF", "FFF3E2FF", "FFEFDBFF",
        ]),
        (0xFF6750A4, false, 0,
        [
            "FF6850A5", "FFFDF7FF", "FFCAB6FF", "FF442C7F", "FFCAB6FF", "FFBEA5FF", "FF2F1369", "FF4D3689", "FF4D6645",
            "FFEBFFE0", "FFD3F1C7", "FF435B3C", "FFD3F1C7", "FFC5E2BA", "FF31492B", "FF4D6645", "FF376B21", "FFECFFDC",
            "FFC2FFA2", "FF31641B", "FFC2FFA2", "FFB4F095", "FF1E5107", "FF3B6F24", "FFAC3149", "FFFFF7F7", "FFF76A80",
            "FF68001F", "FFFFF7FF", "FF3D2A51", "FFFFF7FF", "FF3D2A51", "FFEFDBFF", "FF6B5681", "FF6850A5", "FF130A1E",
            "FFA697B2", "FFBBA2FE", "FF88729E", "FFC1A8D8", "FF000000", "FFFFF7FF", "FFE9D1FF", "FFFFFFFF", "FFFBF0FF",
            "FFF7E9FF", "FFF3E2FF", "FFEFDBFF",
        ]),
        (0xFF6750A4, false, 1,
        [
            "FF2B0D66", "FFE1D3FF", "FF5A4397", "FFFFFFFF", "FF5A4397", "FF4E378A", "FFFFFFFF", "FFFFFFFF", "FF12290F",
            "FFC5E2BA", "FF405839", "FFFFFFFF", "FF405839", "FF354D2E", "FFFFFFFF", "FFFFFFFF", "FF092A00", "FFAEEA90",
            "FF2A5D14", "FFFFFFFF", "FF2A5D14", "FF1E5107", "FFFFFFFF", "FFFFFFFF", "FF500016", "FFFFCED2", "FF9A243D",
            "FFFFFFFF", "FFFFF7FF", "FF000000", "FFFFF7FF", "FF000000", "FFEFDBFF", "FF2D1B42", "FF2B0D66", "FF130A1E",
            "FFFFFFFF", "FFCEBAFF", "FF4E3A63", "FF5E4A73", "FF000000", "FFFFF7FF", "FFE9D1FF", "FFFFFFFF", "FFFBF0FF",
            "FFF7E9FF", "FFF3E2FF", "FFEFDBFF",
        ]),
        (0xFF6750A4, true, 0,
        [
            "FFC7B4F5", "FF403168", "FF4D3D75", "FFD8C8FF", "FFC9B7F8", "FFBCAAEA", "FF2D1D54", "FF4B3C74", "FFBBCBB2",
            "FF364431", "FF1C2918", "FF98A990", "FFE5F6DB", "FFD7E8CD", "FF3D4C38", "FF596953", "FFEDFFDF", "FF376B21",
            "FFBFFCA0", "FF2F6219", "FFC2FFA2", "FFB4F095", "FF1E5107", "FF3B6F24", "FFFD6F85", "FF490013", "FF8A1632",
            "FFFF97A3", "FF120B1A", "FFF1DFFF", "FF120B1A", "FFF1DFFF", "FF2D203C", "FFB7A4C7", "FFC7B4F5", "FFFFF7FF",
            "FF5B5163", "FF65568F", "FF7F6F90", "FF504260", "FF000000", "FF342545", "FF120B1A", "FF000000", "FF181021",
            "FF1F152A", "FF261A33", "FF2D203C",
        ]),
        (0xFF4285F4, false, 0,
        [
            "FF325DA9", "FFF9F8FF", "FFA4C1FF", "FF003A80", "FFA4C1FF", "FF8EB3FF", "FF002658", "FF0C438D", "FF3E6757",
            "FFE5FFF1", "FFCEFBE5", "FF396252", "FFCEFBE5", "FFC0ECD7", "FF274F40", "FF446C5C", "FF006D4A", "FFE6FFEE",
            "FF8BF8C4", "FF005E3F", "FF8BF8C4", "FF7DE9B6", "FF004931", "FF006947", "FFAC3434", "FFFFF7F6", "FFF56965",
            "FF65000B", "FFF9F9FF", "FF1F3256", "FFF9F9FF", "FF1F3256", "FFD8E2FF", "FF4C5F86", "FF325DA9", "FF050E20",
            "FF949DB5", "FF85ADFE", "FF687BA3", "FF9FB2DD", "FF000000", "FFF9F9FF", "FFCBDAFF", "FFFFFFFF", "FFF1F3FF",
            "FFE9EDFF", "FFE0E8FF", "FFD8E2FF",
        ]),
        (0xFFFF0000, false, 0.5,
        [
            "FF78271D", "FFFFCEC7", "FFB85749", "FFFFFFFF", "FFB85749", "FFA94C3E", "FFFFFFFF", "FFFFFFFF", "FF204757",
            "FFB8E0F3", "FF547A8B", "FFFFFFFF", "FF547A8B", "FF486D7E", "FFFFFFFF", "FFFFFFFF", "FF00495B", "FF9AE4FF",
            "FF007F9B", "FFFFFFFF", "FF007F9B", "FF00728B", "FFFFFFFF", "FFFFFFFF", "FF85112F", "FFFFCDD1", "FFC8475D",
            "FFFFFFFF", "FFFFF8F6", "FF401809", "FFFFF8F6", "FF401809", "FFFFDBCF", "FF663624", "FF78271D", "FF1D0803",
            "FFE9BBAC", "FFF88978", "FF88513E", "FFA86C57", "FF000000", "FFFFF8F6", "FFFFD0C0", "FFFFFFFF", "FFFFF1ED",
            "FFFFE9E3", "FFFFE2D9", "FFFFDBCF",
        ]),
    ];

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
        Assert.HasCount(9, Cases);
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
        // Source: ColorScheme.kt, lightColorScheme: `surfaceTint: Color = primary`.
        Assert.AreEqual(brand, custom.SurfaceTint, "the surface tint follows the primary it was given");
        Assert.AreEqual(Color.Hex(0xFF112233), MaterialColorScheme.Dark(primary: brand, surfaceTint: Color.Hex(0xFF112233)).SurfaceTint);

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

    [TestMethod]
    public void TheTextSelectionIsPrimaryAtFortyPercentWithOnSurfaceTextInEveryMaterialTheme()
    {
        // Source: MaterialTheme.kt, rememberTextSelectionColors: backgroundColor = primary.copy(alpha =
        // TextSelectionBackgroundOpacity), 0.4. Compose leaves the selected text in its own colour; the core repaints it
        // in one colour, which is on-surface here.
        Assert.AreEqual(0.4f, MaterialCoreColors.SelectionBackgroundOpacity);
        foreach (Theme theme in new[]
        {
            MaterialTheme.Light, MaterialTheme.Dark,
            MaterialTheme.Dynamic(Color.Hex(0x386A20), ThemeVariant.Light),
            MaterialTheme.Expressive(Color.Hex(0x386A20), ThemeVariant.Dark),
            MaterialTheme.With(MaterialColorScheme.Light(primary: Color.Hex(0x006A60))),
        })
        {
            Color expected = theme.Get(MaterialColors.Primary).WithAlpha(0.4f);
            Assert.AreEqual(expected, theme.Get(ThemeColors.SelectionBackground));
            Assert.AreEqual(expected, theme.Get(MaterialCoreColors.SelectionBackground));
            Assert.AreEqual(theme.Get(MaterialColors.OnSurface), theme.Get(ThemeColors.SelectionForeground));
        }
    }
}

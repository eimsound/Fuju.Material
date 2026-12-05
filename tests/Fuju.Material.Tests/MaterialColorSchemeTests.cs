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
}


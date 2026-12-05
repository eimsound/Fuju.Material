using System.Runtime.CompilerServices;
using System.Globalization;
using Fuju;
using Fuju.Accessibility;
using Fuju.Material;
using Fuju.Theming;
using static Fuju.UI;
using static MaterialGallery.Examples;
using Icons = Fuju.MaterialIcons.Outlined;

namespace MaterialGallery;

static class Examples
{
    private static readonly FontFamily CodeFont = new("Cascadia Mono", "Menlo", "DejaVu Sans Mono");

    public static Node Example(string title, Node demo, [CallerArgumentExpression(nameof(demo))] string source = "")
    {
        source = FormatSource(source);
        var showSource = new Signal<bool>(Gallery.ShowCode.Get()());
        Node copy = MaterialUI.TextButton("Copy", static () => { }, Icons.ContentCopy).Clickable(async () =>
        {
            AppWindow window = AppWindow.Current;
            if (window.Clipboard is { } clipboard && await clipboard.SetTextAsync(source))
                window.Announce("Code copied");
        });
        return Column(
                Text(title).TextStyle(MaterialTypography.TitleMedium).Heading(2).Wrap(),
                Column(
                    Stack(demo).AlignItems(Align.Stretch).Padding(16)
                        .Background(MaterialColors.SurfaceContainerLowest),
                    Column(
                        Row(
                            MaterialUI.FilledTonalToggleButton("Code", () => showSource.Value, value => showSource.Value = value, Icons.Code)
                                .AccessibleName("Show code"),
                            Spacer().Grow(), copy)
                            .AlignItems(Align.Center).Padding(8, 4),
                        Show(() => showSource.Value, () =>
                            ScrollView(Text(source).Font(CodeFont).FontSize(13).Selectable()
                                    .AccessibleName("Example source code"), ScrollAxes.Horizontal)
                                .ScrollBars(true).Padding(16, 0, 16, 12)
                                .Direction(LayoutDirection.LeftToRight)))
                        .AlignItems(Align.Stretch)
                        .Background(MaterialColors.SurfaceContainerLow)
                        .Border(new Insets(0, 1, 0, 0), MaterialColors.OutlineVariant))
                    .AlignItems(Align.Stretch)
                    .Border(1, MaterialColors.OutlineVariant).CornerRadius(MaterialCorners.Medium).Clip())
            .AlignItems(Align.Stretch).Gap(8);
    }

    public static ColumnLayout Sections(params Node[] sections) =>
        Column(sections).AlignItems(Align.Stretch).Gap(24);

    private static string FormatSource(string source)
    {
        string[] lines = source.ReplaceLineEndings("\n").Split('\n');
        if (lines.Length == 1)
            return source;

        // CallerArgumentExpression starts at the first token, but preserves the call site's indent on later lines.
        string last = lines[^1];
        int indent = Math.Max(0, last.Length - last.TrimStart().Length);
        for (int i = 1; i < lines.Length; i++)
        {
            int leading = lines[i].Length - lines[i].TrimStart().Length;
            lines[i] = lines[i][Math.Min(indent, leading)..];
        }
        return string.Join('\n', lines);
    }
}

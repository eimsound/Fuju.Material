using System.Runtime.CompilerServices;
using Fuju;
using Fuju.Accessibility;
using Fuju.Material;
using Fuju.Theming;
using static Fuju.UI;
using Icons = Fuju.MaterialIcons.Outlined;

namespace MaterialGallery;

/// <summary>The gallery's shared page furniture: a page header, example cards and sections.</summary>
static class Examples
{
    private static readonly FontFamily CodeFont = new("Cascadia Mono", "Menlo", "DejaVu Sans Mono");

    /// <summary>A page's introduction: its category, title and one sentence on what the page demonstrates.</summary>
    public static Node PageHeader(string group, string title, string description) =>
        Column(
            Row(
                MaterialUI.Surface(Text(group).TextStyle(MaterialTypography.LabelLarge).Color(MaterialColors.OnPrimaryContainer))
                    .Fill(MaterialColors.PrimaryContainer).Corner(MaterialCorners.Full).Padding(new Insets(12, 5)),
                Spacer().Grow(),
                Text("Material 3 Expressive").TextStyle(MaterialTypography.LabelMedium).Color(MaterialColors.OnSurfaceVariant))
                .AlignItems(Align.Center),
            Text(title).TextStyle(MaterialTypography.DisplaySmall).Heading(1).Wrap().TestId("page-title"),
            Text(description).TextStyle(MaterialTypography.BodyLarge).Wrap().Color(MaterialColors.OnSurfaceVariant))
            .Gap(12).AlignItems(Align.Stretch);

    /// <summary>Includes local state and setup in the source shown for a multi-statement example.</summary>
    public static Node Example(string title, Func<Node> build, string description,
        [CallerArgumentExpression(nameof(build))] string source = "") =>
        Example(title, build(), description, source);

    /// <summary>One interactive example: its demo, a short explanation and the C# that built the demo.</summary>
    /// <param name="title">The example's title.</param>
    /// <param name="demo">The demo node.</param>
    /// <param name="description">An optional sentence under the title.</param>
    /// <param name="source">The call site's own expression, captured by the compiler.</param>
    /// <param name="edgeToEdge">Use the full card width for examples with a preferred width of 360 dp.</param>
    public static Node Example(string title, Node demo, string? description = null,
        [CallerArgumentExpression(nameof(demo))] string source = "", bool edgeToEdge = false)
    {
        source = FormatSource(source);
        var showSource = new Signal<bool>(Gallery.ShowCode.Get()());
        Node copy = MaterialUI.TextButton("Copy", static () => { }, Icons.ContentCopy).Clickable(async () =>
        {
            AppWindow window = AppWindow.Current;
            if (window.Clipboard is { } clipboard && await clipboard.SetTextAsync(source))
                window.Announce("Code copied");
        });
        Node heading = Column(
                Text(title).TextStyle(MaterialTypography.TitleMedium).Heading(2).Wrap(),
                Show(() => description is not null,
                    () => Text(description!).TextStyle(MaterialTypography.BodyMedium).Wrap()
                        .Color(MaterialColors.OnSurfaceVariant)))
            .Gap(4).AlignItems(Align.Stretch);
        Node demoBlock = Stack(demo).AlignItems(Align.Stretch).Padding(edgeToEdge ? 0 : 20, 20)
            .Background(MaterialColors.SurfaceContainerLowest);
        Node codeBlock = Column(
                Row(
                    MaterialUI.FilledTonalToggleButton("Code", () => showSource.Value, value => showSource.Value = value, Icons.Code)
                        .AccessibleName("Show code"),
                    Text("C#").TextStyle(MaterialTypography.LabelMedium).Color(MaterialColors.OnSurfaceVariant),
                    Spacer().Grow(), copy)
                    .Gap(10).AlignItems(Align.Center).Padding(8, 4),
                Show(() => showSource.Value, () =>
                    ScrollView(Text(source).Font(CodeFont).FontSize(13).Selectable()
                            .AccessibleName("Example source code"), ScrollAxes.Horizontal)
                        .ScrollBars(true).Padding(16, 0, 16, 12)
                        .Direction(LayoutDirection.LeftToRight)))
            .AlignItems(Align.Stretch)
            .Background(MaterialColors.SurfaceContainerLow)
            .Border(new Insets(0, 1, 0, 0), MaterialColors.OutlineVariant);
        Node card = Column(demoBlock, codeBlock)
            .AlignItems(Align.Stretch)
            .Border(1, MaterialColors.OutlineVariant).CornerRadius(MaterialCorners.ExtraLarge).Clip();
        return Column(heading, card).AlignItems(Align.Stretch).Gap(10);
    }

    /// <summary>A titled group of examples.</summary>
    public static ColumnLayout Section(string title, params Node[] content) =>
        SectionCore(title, null, content);

    /// <summary>A titled group of examples with a sentence under the title.</summary>
    public static ColumnLayout Section(string title, string? description, params Node[] content) =>
        SectionCore(title, description, content);

    private static ColumnLayout SectionCore(string title, string? description, Node[] content) =>
        Column(
            Column(
                Text(title).TextStyle(MaterialTypography.TitleLarge).Heading(2).Wrap(),
                Show(() => description is not null,
                    () => Text(description!).TextStyle(MaterialTypography.BodyMedium).Wrap()
                        .Color(MaterialColors.OnSurfaceVariant)))
                .Gap(4).AlignItems(Align.Stretch),
            Column(content).Gap(16).AlignItems(Align.Stretch))
            .Gap(14).AlignItems(Align.Stretch);

    /// <summary>A page's examples, one under another.</summary>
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

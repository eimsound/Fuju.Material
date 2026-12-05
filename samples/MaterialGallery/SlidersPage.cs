using System.Globalization;
using System.Runtime.CompilerServices;
using Fuju;
using Fuju.Accessibility;
using Fuju.Material;
using Fuju.Theming;
using Icons = Fuju.MaterialIcons.Outlined;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

sealed partial class SlidersPage : Component
{
    [State] private partial double Level { get; set; } = 0.35;
    [State] private partial double Step { get; set; } = 0.5;
    [State] private partial double Start { get; set; } = 0.25;
    [State] private partial double End { get; set; } = 0.75;
    [State] private partial double Upright { get; set; } = 0.4;
    [State] private partial double Balance { get; set; }
    [State] private partial double HandleLength { get; set; } = 52;
    [State] private partial double TrackHeight { get; set; } = 40;

    private Node GeometryProbe(string label, Func<double> value, Action<double> setValue, double minimum,
        double maximum) =>
        Row(Text(label).Width(150).TextStyle(MaterialTypography.LabelMedium),
                MaterialSlider.Create(value, setValue, minimum, maximum, name: label).Grow(),
                Text(() => $"{value():0} dp").Width(56).TextStyle(MaterialTypography.LabelMedium))
            .Gap(12).AlignItems(Align.Center);

    private Node Geometry(string label, MaterialSliderMetrics metrics) =>
        Row(Text(label).Width(150).TextStyle(MaterialTypography.LabelMedium),
                MaterialSlider.Create(() => Level, value => Level = value, name: label, metrics: metrics)
                    .TestId($"slider-geometry-{metrics.HandleLength}-{metrics.TrackHeight}").Grow())
            .Gap(12).AlignItems(Align.Center);

    private static Node Sized(double value, MaterialSliderSize size, string label) =>
        Row(Text(label).Width(28).TextStyle(MaterialTypography.LabelMedium),
            MaterialSlider.Create(() => value, static _ => { }, name: $"{label} slider", size: size).Grow())
            .Gap(12).AlignItems(Align.Center);

    protected override Node Build() => Sections(
        Example("Continuous",
            Column(MaterialSlider.Create(() => Level, value => Level = value, name: "Volume"), Text(() => $"{Level:P0}"))
                .MaxWidth(560).Gap(8)),
        Example("Discrete",
            Column(MaterialSlider.Create(() => Step, value => Step = value, steps: 3, name: "Brightness"), Text(() => $"{Step:P0}"))
                .MaxWidth(560).Gap(8)),
        Example("Range",
            Column(MaterialSlider.Range(() => Start, value => Start = value, () => End, value => End = value),
                Text(() => $"{Start:P0} – {End:P0}")).MaxWidth(560).Gap(8)),
        Example("A geometry of the caller's own", Column(
            Text("A size gives a whole set of measurements; a slider can take that set and change one. Drag the two probes: "
                + "the handle's length and the track's thickness move independently, and every other measurement stays the "
                + "Medium set's.").Wrap(),
            GeometryProbe("Handle height", () => HandleLength, value => HandleLength = value, 44, 88),
            GeometryProbe("Track height", () => TrackHeight, value => TrackHeight = value, 16, 56),
            Dynamic(() => Column(
                Geometry("Medium (the size)", MaterialSliderMetrics.For(MaterialSliderSize.Medium)),
                Geometry($"Medium, handle {(int)HandleLength}",
                    MaterialSliderMetrics.For(MaterialSliderSize.Medium).With(handleLength: (float)HandleLength)),
                Geometry($"Medium, track {(int)TrackHeight}",
                    MaterialSliderMetrics.For(MaterialSliderSize.Medium).With(trackHeight: (float)TrackHeight,
                        trackCorner: MathF.Min(12f, (float)TrackHeight / 2))))
                .Gap(10))).MaxWidth(460).Gap(12)),
        Example("Inset icon and value label", Column(
            Text("The icon reports the stage the value is in: muted, low or high, 16 dp in from the track's end."),
            MaterialSlider.Create(() => Level, value => Level = value, name: "Volume", size: MaterialSliderSize.Medium)
                .InsetIconForValue(value => value <= 0.001 ? Icons.VolumeOff : value < 0.5 ? Icons.VolumeDown : Icons.VolumeUp),
            MaterialSlider.Create(() => Level, value => Level = value, name: "Volume with label", size: MaterialSliderSize.Large)
                .InsetIconForValue(value => value <= 0.001 ? Icons.VolumeOff : value < 0.5 ? Icons.VolumeDown : Icons.VolumeUp)
                .ValueLabel(() => $"{Level:P0}")).MaxWidth(560).Gap(16)),
        Example("Sizes", Column(
            Sized(0.6, MaterialSliderSize.XSmall, "XS"),
            Sized(0.6, MaterialSliderSize.Small, "S"),
            Sized(0.6, MaterialSliderSize.Medium, "M"),
            Sized(0.6, MaterialSliderSize.Large, "L"),
            Sized(0.6, MaterialSliderSize.XLarge, "XL")).MaxWidth(560).Gap(4)),
        Example("Disabled", Column(
            Text("A disabled slider keeps its shape and takes no input. Its active track and handle take the 38 percent "
                + "disabled role, its inactive track and stop marks 12 percent, and its inset icon the disabled content ink "
                + "rather than a track's fainter one.").Wrap(),
            MaterialSlider.Create(() => Level, static _ => { }, name: "Disabled volume", size: MaterialSliderSize.Medium)
                .InsetIconForValue(value => value <= 0.001 ? Icons.VolumeOff : value < 0.5 ? Icons.VolumeDown : Icons.VolumeUp)
                .Enabled(false).TestId("slider-disabled-icon"),
            MaterialSlider.Create(() => Step, static _ => { }, steps: 3, name: "Disabled brightness").Enabled(false),
            MaterialSlider.Range(() => Start, static _ => { }, () => End, static _ => { },
                    startName: "Disabled range start", endName: "Disabled range end").Enabled(false),
            MaterialSlider.Centered(() => Balance, static _ => { }, name: "Disabled balance").Enabled(false),
            Text("The values above are fixed: a disabled slider ignores the pointer and the keyboard."))
            .MaxWidth(560).Gap(12).AlignItems(Align.Stretch)),
        Example("Centered", Column(
            MaterialSlider.Centered(() => Balance, value => Balance = value, name: "Balance"),
            Text(() => Balance.ToString("0.00", CultureInfo.CurrentCulture))).MaxWidth(560).Gap(8)),
        Example("Vertical",
            Row(
                Column(MaterialSlider.CreateVertical(() => Upright, value => Upright = value, name: "Height").Height(160),
                    Text(() => $"{Upright:P0}")).Gap(8),
                Column(MaterialSlider.CreateVertical(() => Upright, value => Upright = value, 0, 1, 0, "Inverted height",
                    topToBottom: false).Height(160), Text(() => $"{Upright:P0}")).Gap(8)).Gap(32)));
}

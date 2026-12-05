using System.Globalization;
using System.Runtime.CompilerServices;
using Fuju;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Material;
using Fuju.Theming;
using Icons = Fuju.MaterialIcons.Outlined;
using static Fuju.UI;
using static MaterialGallery.Examples;

namespace MaterialGallery;

sealed partial class ProgressPage : Component
{
    [State] private partial double Progress { get; set; } = 0.35;

    protected override Node Build() => Sections(
        Example("Determinate indicators",
            Column(
                MaterialUI.TextButton("Advance progress", () => Progress = Progress >= 1 ? 0 : Math.Min(1, Progress + 0.2))
                    .AlignSelf(Align.Start),
                Text(() => $"{Progress:P0}"),
                MaterialUI.LinearProgress(() => Progress).AccessibleName("Linear progress"),
                MaterialUI.WavyLinearProgress(() => Progress).AccessibleName("Wavy linear progress"),
                Wrap(MaterialUI.CircularProgress(() => Progress).AccessibleName("Circular progress"),
                    MaterialUI.WavyCircularProgress(() => Progress).AccessibleName("Wavy circular progress")).Gap(16)).Gap(12)),
        Example("Track thickness",
            Column(
                Text("A flat indicator's stroke and the space before its stop mark follow the thickness it is given; the stop mark keeps its own size, and a circular indicator's stroke follows it too.").Wrap(),
                MaterialUI.LinearProgress(() => Progress).SetThickness(8).AccessibleName("Thick linear progress"),
                Wrap(MaterialUI.CircularProgress(() => Progress).SetThickness(6).AccessibleName("Thick circular progress")).Gap(16))
                .Gap(12).AlignItems(Align.Start)),
        Example("Colours and caps", Column(
                Text("The active, track and stop roles are the caller's; a butt cap closes the active ends and lets the gap be the only space before the track.").Wrap(),
                MaterialUI.LinearProgress(() => Progress)
                    .SetColors(new MaterialProgressColors(MaterialColors.Tertiary))
                    .AccessibleName("Tertiary linear progress"),
                MaterialUI.WavyLinearProgress(() => Progress)
                    .SetColors(new MaterialProgressColors(MaterialColors.Error, MaterialColors.ErrorContainer, MaterialColors.Error))
                    .AccessibleName("Error wavy linear progress"),
                MaterialUI.LinearProgress(() => Progress)
                    .SetTrackVisible(false).AccessibleName("Trackless linear progress"),
                Wrap(
                    MaterialUI.CircularProgress(() => Progress)
                        .SetColors(new MaterialProgressColors(MaterialColors.Tertiary)).AccessibleName("Tertiary circular progress"),
                    MaterialUI.CircularProgress(() => Progress)
                        .SetStrokeCap(StrokeCap.Butt).SetGap(0).AccessibleName("Butt circular progress")).Gap(16))
                .Gap(12)),
        Example("Sizes", Column(
                Text("Circular indicators scale from 24 to 240; a linear one fills the width it is given.").Wrap(),
                Wrap(
                    MaterialUI.CircularProgress(() => Progress).Width(24).Height(24).AccessibleName("Small circular progress"),
                    MaterialUI.CircularProgress(() => Progress).Width(40).Height(40).AccessibleName("Default circular progress"),
                    MaterialUI.CircularProgress(() => Progress).Width(96).Height(96).AccessibleName("Large circular progress"))
                    .Gap(16).AlignItems(Align.Center),
                MaterialUI.LinearProgress(() => Progress).Width(420).AccessibleName("Wide linear progress"))
                .Gap(12).AlignItems(Align.Start)),
        Example("Wave geometry", Column(
                Text("The wavy forms take a share of the default amplitude and their own wavelength; speed defaults to one wavelength per second.").Wrap(),
                MaterialUI.WavyLinearProgress(() => Progress)
                    .SetWaveAmplitude(.4f).SetWaveLength(24).AccessibleName("Gentle wavy linear progress"),
                MaterialUI.WavyCircularProgress(() => Progress)
                    .SetWaveAmplitude(.5f).SetWaveLength(10).AccessibleName("Gentle wavy circular progress"))
                .Gap(12).AlignItems(Align.Start)),
        Example("Indeterminate indicators",
            Column(
                MaterialUI.LinearProgress().AccessibleName("Indeterminate linear progress"),
                MaterialUI.WavyLinearProgress().AccessibleName("Indeterminate wavy linear progress"),
                Wrap(MaterialUI.CircularProgress().AccessibleName("Indeterminate circular progress"),
                    MaterialUI.WavyCircularProgress().AccessibleName("Indeterminate wavy circular progress")).Gap(16)).Gap(12)));
}

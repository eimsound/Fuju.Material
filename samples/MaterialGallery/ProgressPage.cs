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
                Text("A flat indicator's stroke, its stop mark and the space before it follow the thickness it is given; a circular indicator's stroke does too.").Wrap(),
                MaterialUI.LinearProgress(() => Progress).SetThickness(8).AccessibleName("Thick linear progress"),
                Wrap(MaterialUI.CircularProgress(() => Progress).SetThickness(6).AccessibleName("Thick circular progress")).Gap(16))
                .Gap(12).AlignItems(Align.Start)),
        Example("Indeterminate indicators",
            Column(
                MaterialUI.LinearProgress().AccessibleName("Indeterminate linear progress"),
                MaterialUI.WavyLinearProgress().AccessibleName("Indeterminate wavy linear progress"),
                Wrap(MaterialUI.CircularProgress().AccessibleName("Indeterminate circular progress"),
                    MaterialUI.WavyCircularProgress().AccessibleName("Indeterminate wavy circular progress")).Gap(16)).Gap(12)));
}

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
                MaterialButton.Text("Advance progress", () => Progress = Progress >= 1 ? 0 : Math.Min(1, Progress + 0.2))
                    .AlignSelf(Align.Start),
                Text(() => $"{Progress:P0}"),
                MaterialProgress.Linear(() => Progress).AccessibleName("Linear progress"),
                MaterialProgress.LinearWavy(() => Progress).AccessibleName("Wavy linear progress"),
                Wrap(MaterialProgress.Circular(() => Progress).AccessibleName("Circular progress"),
                    MaterialProgress.CircularWavy(() => Progress).AccessibleName("Wavy circular progress")).Gap(16)).Gap(12)),
        Example("Track thickness",
            Column(
                Text("A flat indicator's stroke, its stop mark and the space before it follow the thickness it is given; a circular indicator's stroke does too.").Wrap(),
                MaterialProgress.Linear(() => Progress).SetThickness(8).AccessibleName("Thick linear progress"),
                Wrap(MaterialProgress.Circular(() => Progress).SetThickness(6).AccessibleName("Thick circular progress")).Gap(16))
                .Gap(12).AlignItems(Align.Start)),
        Example("Indeterminate indicators",
            Column(
                MaterialProgress.Linear().AccessibleName("Indeterminate linear progress"),
                MaterialProgress.LinearWavy().AccessibleName("Indeterminate wavy linear progress"),
                Wrap(MaterialProgress.Circular().AccessibleName("Indeterminate circular progress"),
                    MaterialProgress.CircularWavy().AccessibleName("Indeterminate wavy circular progress")).Gap(16)).Gap(12)));
}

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

sealed partial class LoadingIndicatorPage : Component
{
    [State] private partial double Progress { get; set; } = 0.35;
    [State] private partial bool RightToLeft { get; set; }

    protected override Node Build() => Sections(
        Example("Determinate progress", Column(
            Row(MaterialButton.Text("− 10%", () => Progress = Math.Max(0, Progress - .1)),
                MaterialButton.Text("+ 10%", () => Progress = Math.Min(1, Progress + .1)),
                Text(() => $"{Progress:P0}")).Gap(8).AlignItems(Align.Center),
            Row(MaterialLoadingIndicator.Determinate(() => Progress).TestId("loading-determinate-uncontained"),
                MaterialLoadingIndicator.ContainedDeterminate(() => Progress).TestId("loading-determinate-contained")).Gap(16),
            Row(MaterialButton.FilledTonalToggle("Right to left", () => RightToLeft, value => RightToLeft = value))
                .Direction(() => RightToLeft ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight))
            .Gap(8).AlignItems(Align.Start)),
        Example("Indeterminate morph and rotation", Row(
            MaterialLoadingIndicator.Indeterminate().TestId("loading-indeterminate-uncontained"),
            MaterialLoadingIndicator.ContainedIndeterminate().TestId("loading-indeterminate-contained"))
            .Gap(16).AlignItems(Align.Center)));
}

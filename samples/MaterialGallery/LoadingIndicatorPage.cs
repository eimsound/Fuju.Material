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
            Row(MaterialUI.TextButton("− 10%", () => Progress = Math.Max(0, Progress - .1)),
                MaterialUI.TextButton("+ 10%", () => Progress = Math.Min(1, Progress + .1)),
                Text(() => $"{Progress:P0}")).Gap(8).AlignItems(Align.Center),
            Row(MaterialUI.DeterminateLoadingIndicator(() => Progress).TestId("loading-determinate-uncontained"),
                MaterialUI.ContainedDeterminateLoadingIndicator(() => Progress).TestId("loading-determinate-contained")).Gap(16),
            Row(MaterialUI.FilledTonalToggleButton("Right to left", () => RightToLeft, value => RightToLeft = value))
                .Direction(() => RightToLeft ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight))
            .Gap(8).AlignItems(Align.Start)),
        Example("Sizes", Column(
                Text("The container scales from 24 to 240 while the shape keeps its share of it.").Wrap(),
                Row(
                    MaterialUI.ContainedDeterminateLoadingIndicator(() => Progress).Width(24).Height(24),
                    MaterialUI.ContainedDeterminateLoadingIndicator(() => Progress).Width(48).Height(48),
                    MaterialUI.ContainedDeterminateLoadingIndicator(() => Progress).Width(96).Height(96),
                    MaterialUI.ContainedDeterminateLoadingIndicator(() => Progress).Width(48).Height(48)
                        .SetContainerShape(MaterialShapes.Square))
                    .Gap(16).AlignItems(Align.End)).Gap(12).AlignItems(Align.Start)),
        Example("Colours", Column(
                Text("The active shape, and the contained form's container and shape, take the caller's roles.").Wrap(),
                Row(
                    MaterialUI.ContainedDeterminateLoadingIndicator(() => Progress)
                        .SetColors(new MaterialLoadingIndicatorColors(MaterialColors.OnTertiaryContainer,
                            MaterialColors.TertiaryContainer, MaterialColors.OnTertiaryContainer))
                        .TestId("loading-colors-contained"),
                    MaterialUI.IndeterminateLoadingIndicator()
                        .SetColors(new MaterialLoadingIndicatorColors(MaterialColors.Error))
                        .TestId("loading-colors-uncontained")).Gap(16).AlignItems(Align.Center))
                .Gap(12).AlignItems(Align.Start)),
        Example("Indeterminate morph and rotation", Row(
            MaterialUI.IndeterminateLoadingIndicator().TestId("loading-indeterminate-uncontained"),
            MaterialUI.ContainedIndeterminateLoadingIndicator().TestId("loading-indeterminate-contained"))
            .Gap(16).AlignItems(Align.Center)));
}

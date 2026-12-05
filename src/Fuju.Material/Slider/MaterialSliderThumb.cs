using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;


/// <summary>
/// The handle's hit area, focus ring and semantics. The pill itself is painted by the track node, with the segments
/// that break off around it, so a frame cannot show a handle and a track taken from different values.
/// </summary>
internal sealed class MaterialSliderThumb(MaterialSliderMetrics metrics) : Node
{
    /// <summary>The geometry this handle belongs to.</summary>
    public MaterialSliderMetrics Metrics { get; } = metrics;

    /// <summary>Whether the handle runs down the slider rather than across it.</summary>
    public bool IsVertical { get; init; }

    protected override Size MeasureContent(LayoutPass pass, in Constraints constraints, in Edges padding) =>
        constraints.Constrain(IsVertical
            ? new Size(Metrics.HandleLength, MaterialSliderMetrics.HandleWidth)
            : new Size(MaterialSliderMetrics.HandleWidth, Metrics.HandleLength));
}

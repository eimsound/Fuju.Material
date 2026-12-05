using Fuju.Animation;
using Fuju.Input;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Scroll-linked app bar state that a scroll host can bind to with <see cref="Bind(Node)"/>.</summary>
public sealed class MaterialAppBarScrollBehavior
{
    private readonly Signal<float> _collapse = new(0);
    private float _limit = 88;

    internal void SetCollapseDistance(float distance) => _limit = Math.Max(0, distance);
    /// <summary>Gets the collapse fraction from zero (expanded) to one (collapsed).</summary>
    public float CollapseFraction => _limit == 0 ? 0 : _collapse.Value / _limit;
    /// <summary>Gets the current vertical offset, clamped at the collapse distance.</summary>
    public float Offset => _collapse.Value;
    /// <summary>Whether upward content scroll collapses the bar until fully collapsed.</summary>
    public bool ExitUntilCollapsed { get; init; } = true;

    /// <summary>Attaches scroll deltas from a Fuju host node to this bar behavior.</summary>
    public Node Bind(Node host)
    {
        ArgumentNullException.ThrowIfNull(host);
        return host.OnScroll(e =>
        {
            if (ExitUntilCollapsed)
                _collapse.Value = Math.Clamp(_collapse.Value + e.DeltaY, 0, _limit);
        }, first: true);
    }

    internal float Progress(float distance) => Math.Clamp(_collapse.Value / Math.Max(1, distance), 0, 1);
}

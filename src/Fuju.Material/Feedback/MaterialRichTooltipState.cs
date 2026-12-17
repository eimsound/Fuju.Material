namespace Fuju.Material;

/// <summary>A tooltip state that leaves time to reach the actions inside a rich tooltip.</summary>
public sealed class MaterialRichTooltipState : MaterialTooltipState
{
    /// <summary>Creates a persistent rich tooltip state, optionally initially open.</summary>
    public MaterialRichTooltipState(bool initiallyOpen = false)
        : base(initiallyOpen, isPersistent: true)
    {
    }
}

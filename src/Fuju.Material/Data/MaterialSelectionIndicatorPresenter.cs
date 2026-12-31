using Fuju.Animation;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The bar of <c>UI.SelectionIndicator(...)</c> as a tab row's primary indicator: 3 dp thick, in primary.</summary>
public class MaterialSelectionIndicatorPresenter : SelectionIndicatorPresenter
{
    /// <inheritdoc/>
    public override float Thickness => 3; // Source: PrimaryNavigationTabTokens.ActiveIndicatorHeight.

    /// <inheritdoc/>
    public override float Length(float itemLength) => MathF.Min(24, itemLength); // Source: TabRowDefaults.PrimaryIndicator, width = 24.dp.

    /// <inheritdoc/>
    public override ColorToken Color(bool isEnabled) =>
        isEnabled ? MaterialColors.Primary : MaterialCoreColors.ForegroundDisabled; // Source: PrimaryNavigationTabTokens.ActiveIndicatorColor.

    /// <inheritdoc/>
    // Ours: TabRow.kt moves its indicator on the default spatial spring. The core's bar moves on timed curves, and this
    // one takes as long as that spring does to arrive.
    public override Motion LeadingMotion(Theme theme) => new(MaterialMotion.Medium2, MaterialMotion.Emphasized);
}

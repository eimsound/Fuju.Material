using Fuju.Graphics;
using Fuju.Theming;

namespace Fuju.Material;

/// <remarks>
/// The shape springs between the corners the look names on <see cref="MaterialMotionTokens.SpatialFast"/>, as
/// <c>ToggleButton.kt</c>'s <c>rememberAnimatedShape</c> does. The container colour crosses over on
/// <see cref="MaterialMotionTokens.EffectsDefault"/> instead of swapping: the reference hands the colour straight to its
/// Surface, which reads as a flash, and a deliberate deviation smooths it into a change of state.
/// </remarks>
/// <summary>
/// A Material 3 Expressive toggle button: presses like a button, keeps a checked state, and morphs its container between
/// the unselected circle and the checked square corner.
/// </summary>
/// <remarks>
/// Built on the same foundation as every other Material control — the shared <see cref="MaterialButtonMetrics"/> sizes,
/// the shared <see cref="MaterialRipple"/> press indication and focus ring, the state-layer opacities and the motion
/// tokens — so a toggle anywhere in the package behaves and reads like the rest.
/// Source: androidx.compose.material3 1.5.0 ToggleButton.kt and ToggleButtonDefaults; its unselected container is
/// <c>FilledButtonTokens.UnselectedContainerColor</c> (surface container) and its checked container and labels are the
/// primary pair; its shapes are <c>ContainerShapeRound</c> (full), <c>PressedContainerShape</c> (corner small) and
/// <c>SelectedContainerShapeSquare</c> (corner medium), which are the button sizes' own corner values.
/// </remarks>
/// <summary>
/// The colour roles and corner rule of one toggle button: the reference lets a caller replace
/// <c>ToggleButtonDefaults.colors</c> and <c>ToggleButtonShapes</c>, and so do the package's own complex controls — the
/// time picker's period pills keep the picker's roles while using the shared toggle shell for its press indication,
/// focus ring and shape transition.
/// </summary>
/// <remarks>The roles and corners a caller may replace, as <c>ToggleButtonDefaults</c> allows.</remarks>
public readonly struct MaterialToggleButtonLook : IEquatable<MaterialToggleButtonLook>
{
    /// <summary>Creates a look from its roles and corners.</summary>
    /// <inheritdoc cref="MaterialToggleButtonLook"/>
    public MaterialToggleButtonLook(ColorToken uncheckedContainer, ColorToken uncheckedContent,
        ColorToken checkedContainer, ColorToken checkedContent,
        float uncheckedCorner, float checkedCorner, float pressedCorner, MaterialPolygon? shape = null)
    {
        Shape = shape;
        UncheckedContainer = uncheckedContainer;
        UncheckedContent = uncheckedContent;
        CheckedContainer = checkedContainer;
        CheckedContent = checkedContent;
        UncheckedCorner = uncheckedCorner;
        CheckedCorner = checkedCorner;
        PressedCorner = pressedCorner;
    }

    /// <summary>The container role when unchecked.</summary>
    public ColorToken UncheckedContainer { get; }
    /// <summary>The content role when unchecked.</summary>
    public ColorToken UncheckedContent { get; }
    /// <summary>The container role when checked.</summary>
    public ColorToken CheckedContainer { get; }
    /// <summary>The content role when checked.</summary>
    public ColorToken CheckedContent { get; }
    /// <summary>The container's corner radius when unchecked, in logical pixels.</summary>
    public float UncheckedCorner { get; }
    /// <summary>The container's corner radius when checked, in logical pixels.</summary>
    public float CheckedCorner { get; }
    /// <summary>The container's corner radius while pressed, in logical pixels.</summary>
    public float PressedCorner { get; }

    /// <summary>
    /// The polygon the container is drawn as, or <see langword="null"/> for the corner morph.
    /// </summary>
    /// <remarks>
    /// ToggleButton.kt morphs between its <c>ToggleButtonShapes</c> only while all three are <c>CornerBasedShape</c>s, which
    /// this package's look writes as corners; any other shape is drawn as it is, without a morph. A polygon is such a
    /// shape: the container is drawn as it in every state, and the content and the indication are clipped to it, as the
    /// button's Surface clips them.
    /// </remarks>
    public MaterialPolygon? Shape { get; }

    /// <inheritdoc/>
    public bool Equals(MaterialToggleButtonLook other) =>
        UncheckedContainer.Equals(other.UncheckedContainer) &&
        UncheckedContent.Equals(other.UncheckedContent) &&
        CheckedContainer.Equals(other.CheckedContainer) &&
        CheckedContent.Equals(other.CheckedContent) &&
        UncheckedCorner.Equals(other.UncheckedCorner) &&
        CheckedCorner.Equals(other.CheckedCorner) &&
        PressedCorner.Equals(other.PressedCorner) &&
        Equals(Shape, other.Shape);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialToggleButtonLook other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() =>
        HashCode.Combine(
            HashCode.Combine(UncheckedContainer, UncheckedContent, CheckedContainer, CheckedContent),
            HashCode.Combine(UncheckedCorner, CheckedCorner, PressedCorner, Shape));

    /// <summary>Whether two looks are equal.</summary>
    public static bool operator ==(MaterialToggleButtonLook left, MaterialToggleButtonLook right) => left.Equals(right);

    /// <summary>Whether two looks differ.</summary>
    public static bool operator !=(MaterialToggleButtonLook left, MaterialToggleButtonLook right) => !left.Equals(right);
}

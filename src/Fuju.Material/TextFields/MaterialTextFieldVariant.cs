

namespace Fuju.Material;

/// <summary>Which of Material 3's two text-field treatments a <see cref="MaterialTextFieldNode"/> draws.</summary>
public enum MaterialTextFieldVariant : byte
{
    /// <summary>
    /// A filled field: a surface-container-highest fill with rounded top corners and a bottom indicator that is
    /// <c>OnSurfaceVariant</c> at rest and <c>Primary</c> while focused. The label rests in the input row and floats to
    /// the top of the fill.
    /// </summary>
    Filled = 0,

    /// <summary>
    /// An outlined field: a transparent fill, an <c>Outline</c> stroke with rounded corners that becomes
    /// <c>Primary</c> and 2 px while focused, and a label that rests in the input row and floats into a measured gap in
    /// the top stroke.
    /// </summary>
    Outlined = 1,
}

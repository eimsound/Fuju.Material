

namespace Fuju.Material;

/// <summary>
/// Where a text field's label sits: inside the container as Material's default, floating to its top when the field is
/// focused or filled, or in its own row above the container, where it never moves (1.5.0's
/// <c>TextFieldLabelPosition.Above</c>).
/// </summary>
public enum MaterialTextFieldLabelPosition : byte
{
    /// <summary>The label sits in the input row and floats into the container's top edge (the default).</summary>
    Inside = 0,

    /// <summary>The label has its own row above the container and stays there.</summary>
    Above = 1,
}

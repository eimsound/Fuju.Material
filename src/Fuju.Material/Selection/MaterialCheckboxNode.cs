using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using static Fuju.Material.MaterialMath;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A checkbox. <see cref="Invalid"/> marks it as failing validation: the box and its mark take the error roles, and
/// assistive technology hears that it is invalid. Ours: Checkbox.kt takes no error state; CheckboxTokens.kt names the
/// roles of one, and those are the roles used.
/// </summary>
public sealed class MaterialCheckboxNode : Layout
{
    private bool _invalid;

    internal MaterialCheckboxNode(Node row) => AddChild(row);

    /// <summary>Whether the checkbox is marked invalid.</summary>
    public bool IsInvalid => _invalid;

    /// <summary>Marks the checkbox valid or invalid.</summary>
    /// <param name="invalid">Whether it fails validation.</param>
    public MaterialCheckboxNode Invalid(bool invalid = true)
    {
        if (_invalid == invalid)
            return this;
        _invalid = invalid;
        Modifiers.Semantics(this, builder => builder.Invalid(IsInvalid));
        InvalidatePaint();
        return this;
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = children[0].Measure(constraints);
        children[0].Place(0, 0);
        return size;
    }
}

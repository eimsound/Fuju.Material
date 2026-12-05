using Fuju.Accessibility;

namespace Fuju.Material;

/// <summary>The selected option as the combo box's value, read again whenever the selection changes.</summary>
internal sealed class SelectedOptionSemantics(Func<string> value) : ISemanticBehaviour
{
    void ISemanticBehaviour.Describe(SemanticsBuilder semantics) => semantics.Value(value());

    bool ISemanticBehaviour.Perform(Node node, in SemanticActionRequest request) => false;
}

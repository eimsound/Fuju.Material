namespace Fuju.Material;

/// <summary>
/// The frame of a time input field: TimeInputTokens.TimeFieldContainerWidth by TimeFieldContainerHeight, with the editor
/// filling it. The frame carries the field's container and outline.
/// </summary>
internal sealed class MaterialTimePickerInputFrame : Layout
{
    public MaterialTimePickerInputFrame(TextEditorNode editor) => AddChild(editor);

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(MaterialTimePickerTokens.TimeSegmentWidth, MaterialTimePickerTokens.TimeInputFieldHeight));
        LayoutChild editor = children[0];
        editor.Measure(Constraints.Tight(size));
        editor.Place(0, 0);
        return size;
    }
}

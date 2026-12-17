namespace Fuju.Material;

/// <summary>
/// A dialog's buttons, from AlertDialog.kt's <c>AlertDialogFlowRow</c>: side by side with the confirm button
/// last, or, when they do not fit, one under the other with the confirm button first, at the end either way.
/// </summary>
internal sealed class MaterialDialogButtons : Layout
{
    // Source: AlertDialog.kt, ButtonsMainAxisSpacing: 8.dp.
    private const float MainAxisSpacing = 8;

    // Source: AlertDialog.kt, AlertDialogImpl: crossAxisSpacing = (ButtonsCrossAxisSpacing - buttonPaddingFromMICS)
    // .coerceIn(0.dp, ButtonsCrossAxisSpacing), where ButtonsCrossAxisSpacing is 8 dp and buttonPaddingFromMICS is
    // the 48 dp minimum interactive size less ButtonDefaults.MinHeight (40 dp): nothing is added between stacked
    // buttons, because their 48 dp targets already leave 8 dp between their 40 dp containers. A Material button
    // here is laid out as its 48 dp target too.
    private const float CrossAxisSpacing = 0;

    private readonly int _confirm;

    public MaterialDialogButtons(Node confirm, Node? dismiss, bool dismissFirst = false)
    {
        // Source: AlertDialog.kt, AlertDialogFlowRow gives focus to confirm first. TimePickerDialog.kt,
        // TimePickerDialogLayout and VibrantTimePickerDialogLayout supply dismiss first.
        // DatePickerDialog.android.kt, DatePickerDialog gives dismiss the earlier Tab stop too.
        if (dismissFirst && dismiss is not null)
        {
            _confirm = 1;
            AddChild(dismiss);
            AddChild(confirm);
        }
        else
        {
            AddChild(confirm);
            if (dismiss is not null)
                AddChild(dismiss);
        }
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // Each button is measured once, at its own width up to the row's.
        var loose = new Constraints(0, constraints.MaxWidth, 0, float.PositiveInfinity);
        Size confirm = children[_confirm].Measure(loose);
        if (children.Count == 1)
        {
            children[_confirm].Place(0, 0);
            return constraints.Constrain(confirm);
        }

        Size dismiss = children[1 - _confirm].Measure(loose);
        if (confirm.Width + MainAxisSpacing + dismiss.Width <= constraints.MaxWidth)
        {
            // Source: AlertDialogFlowRow: the row runs against the layout direction, so confirm
            // is at the end and dismiss before it. FlowRow aligns a line's children to its top.
            children[1 - _confirm].Place(0, 0);
            children[_confirm].Place(dismiss.Width + MainAxisSpacing, 0);
            return constraints.Constrain(new Size(confirm.Width + MainAxisSpacing + dismiss.Width,
                Math.Max(confirm.Height, dismiss.Height)));
        }

        // Stacked: confirm above dismiss, each line starting at the end edge.
        float width = Math.Max(confirm.Width, dismiss.Width);
        children[_confirm].Place(width - confirm.Width, 0);
        children[1 - _confirm].Place(width - dismiss.Width, confirm.Height + CrossAxisSpacing);
        return constraints.Constrain(new Size(width, confirm.Height + CrossAxisSpacing + dismiss.Height));
    }
}

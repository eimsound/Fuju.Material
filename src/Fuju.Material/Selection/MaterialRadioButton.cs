using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Controls;
using Fuju.Graphics;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 Expressive radio buttons bound to a selection.</summary>
public static class MaterialRadioButton
{
    // Source: androidx.compose.material3 1.5.0, tokens/RadioButtonTokens.kt and RadioButton.kt.
    // The measurements a caller reads off the control, kept here rather than in the styles, which draw with them
    // and declare no constants of their own.
    /// <summary>The visible radio circle side.</summary>
    public const float CircleSize = 20;
    /// <summary>
    /// Half the selected dot's size. The dot is drawn half a stroke smaller, so its drawn radius is 5.
    /// </summary>
    // Source: RadioButton.kt, RadioButtonDotSize / 2 and RadioButtonImpl's "animatedDotRadius.toPx() - strokeWidth / 2".
    public const float DotRadius = 6;
    /// <summary>The circle outline width.</summary>
    public const float StrokeWidth = 2;
    /// <summary>The unbounded indication diameter.</summary>
    public const float StateLayerSize = 40;
    /// <summary>The minimum interactive target side.</summary>
    public const float TouchTargetSize = 48;

    private const float RippleExtent = CircleSize + (2 * 2);

    /// <summary>Creates a standalone radio button.</summary>
    internal static RowLayout Create(Func<bool> isSelected, Action select, string? label = null)
    {
        ArgumentNullException.ThrowIfNull(isSelected);
        ArgumentNullException.ThrowIfNull(select);
        RowLayout target = Row().MinWidth(MaterialRadioButton.TouchTargetSize)
            .MinHeight(MaterialRadioButton.TouchTargetSize).AlignItems(Align.Center)
            // Source: Clickable.kt, KeyEvent.isEnter: Enter selects as Space does.
            .Style(MaterialRadioButtonStyles.Root).Selectable(isSelected, select, enterSelects: true);
        if (label is not null)
            target.AccessibleName(label);

        var icon = new MaterialRadioIndicator(isSelected)
            .Width(MaterialRadioButton.StateLayerSize).Height(MaterialRadioButton.StateLayerSize);
        // Source: RadioButton.kt, RadioButtonImpl: ripple(bounded = false, radius = StateLayerSize / 2,
        // focusRingShape = CircleShape) on a node that is the circle and its RadioButtonPadding.
        MaterialRipple ripple = SelectionIndication.Create(MaterialRadioButton.StateLayerSize, RippleExtent);
        Node indication = ripple.Wrap(icon, target);
        SelectionIndication.FollowPress(ripple, target);
        target.Add(Stack(indication).Width(MaterialRadioButton.TouchTargetSize).Height(MaterialRadioButton.TouchTargetSize).AlignItems(Align.Center));
        if (label is not null)
            target.Add(SelectionIndication.Label(label));
        return target;
    }

    /// <summary>Adds a radio button to a Fuju radio group.</summary>
    internal static RowLayout Add(RadioGroup group, Func<bool> isSelected, Action select, string? label = null, Func<bool>? isEnabled = null)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(isSelected);
        ArgumentNullException.ThrowIfNull(select);
        RowLayout row = Create(isSelected, select, label);
        return group.Add(row, isSelected, select, isEnabled);
    }

    internal static void Paint(CanvasContext context, Color color, float dotRadius)
    {
        float left = (context.Size.Width - MaterialRadioButton.CircleSize) / 2;
        float top = (context.Size.Height - MaterialRadioButton.CircleSize) / 2;
        var bounds = new Rect(left, top, MaterialRadioButton.CircleSize, MaterialRadioButton.CircleSize);
        context.DrawRect(bounds, Color.Transparent, color, MaterialRadioButton.StrokeWidth, new CornerRadii(MaterialRadioButton.CircleSize / 2));
        if (dotRadius > 0)
        {
            var centre = new Point(
                left + (MaterialRadioButton.CircleSize / 2),
                top + (MaterialRadioButton.CircleSize / 2));
            context.FillCircle(centre, dotRadius - (MaterialRadioButton.StrokeWidth / 2), color);
        }
    }
}

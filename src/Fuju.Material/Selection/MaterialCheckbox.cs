using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using static Fuju.Material.MaterialMath;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 Expressive checkbox, including its three-state parent form.</summary>
public static class MaterialCheckbox
{
    // Source: androidx.compose.material3 1.5.0, Checkbox.kt and tokens/CheckboxTokens.kt. Checkbox.kt reads
    // ComposeMaterial3Flags.isCheckboxStylingFixEnabled, which is false by default, so the box is CheckboxSize, the check
    // path is the wider one and the ripple takes the content colour.
    // The measurements a caller reads off the control, kept here rather than in the styles, which draw with them
    // and declare no constants of their own.
    /// <summary>The visible container side.</summary>
    // Source: Checkbox.kt, CheckboxSize.
    public const float BoxSize = 20;
    /// <summary>The unbounded indication diameter.</summary>
    public const float StateLayerSize = 40;
    /// <summary>The checkbox stroke width.</summary>
    public const float StrokeWidth = 2;
    /// <summary>The checkbox's rounded corner size.</summary>
    public const float CornerRadius = 2;
    /// <summary>The minimum interactive target side.</summary>
    public const float TouchTargetSize = 48;
    /// <summary>The disabled selected container opacity.</summary>
    public const float DisabledContainerOpacity = 0.38f;
    /// <summary>The disabled outline opacity.</summary>
    public const float DisabledContentOpacity = 0.38f;
    /// <summary>The checked path's cross point y fraction.</summary>
    // Source: Checkbox.kt, drawCheck, the values of the flag's default.
    public const float CheckCrossY = 0.7f;
    /// <summary>The checked path's start x fraction.</summary>
    public const float CheckLeftX = 0.2f;
    /// <summary>The checked path's end x fraction.</summary>
    public const float CheckRightX = 0.8f;

    /// <summary>Delay before the checkmark snaps away when unchecked.</summary>
    // Source: Checkbox.kt, SnapAnimationDelay.
    public static readonly TimeSpan UncheckDelay = TimeSpan.FromMilliseconds(100);

    // Source: Checkbox.kt, CheckboxDefaultPadding: the node the ripple is attached to is the box and this padding.
    private const float RippleExtent = BoxSize + (2 * 2);

    /// <summary>Creates a two-state checkbox with an optional label.</summary>
    internal static MaterialCheckboxNode Create(Func<bool> isChecked, Action<bool> setChecked, string? label = null)
    {
        ArgumentNullException.ThrowIfNull(isChecked);
        ArgumentNullException.ThrowIfNull(setChecked);
        MaterialCheckboxNode node = Build(() => isChecked(), label);
        // Source: Clickable.kt, KeyEvent.isEnter: Enter toggles as Space does.
        node.Checkable(isChecked, setChecked).ClicksOnEnter();
        return node;
    }

    /// <summary>Creates a checkbox whose state is unchecked, checked, or indeterminate.</summary>
    // Ours: Checkbox.kt's TriStateCheckbox has no cycle, only onClick. A setter is given what the reference's own
    // sample does with a parent checkbox: everything off when everything is on, and on otherwise. A click never proposes
    // the indeterminate state, which is what the children show, not what a click asks for.
    internal static MaterialCheckboxNode Create(Func<bool?> state, Action<bool?> setState, string? label = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(setState);
        return Create(state, () => setState(state() != true), label);
    }

    /// <summary>Creates a checkbox whose state is unchecked, checked, or indeterminate and whose click is the caller's.</summary>
    // Source: Checkbox.kt, TriStateCheckbox(state, onClick).
    internal static MaterialCheckboxNode Create(Func<bool?> state, Action onClick, string? label = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(onClick);
        MaterialCheckboxNode node = Build(state, label);
        node.Checkable(state, _ => onClick()).ClicksOnEnter();
        return node;
    }

    private static MaterialCheckboxNode Build(Func<bool?> state, string? label)
    {
        RowLayout row = Row().MinWidth(MaterialCheckbox.TouchTargetSize)
            .MinHeight(MaterialCheckbox.TouchTargetSize).AlignItems(Align.Center)
            .Style(MaterialCheckboxStyles.Root);
        var node = new MaterialCheckboxNode(row);
        node.Role(SemanticRole.CheckBox);
        if (label is not null)
            node.AccessibleName(label);

        var indicator = new MaterialCheckboxIndicator(state, () => node.IsInvalid)
            .Width(MaterialCheckbox.StateLayerSize).Height(MaterialCheckbox.StateLayerSize);
        // Source: Checkbox.kt, CheckboxImpl: ripple(bounded = false, radius = StateLayerSize / 2,
        // focusRingShape = RoundedCornerShape(25)); the state layer is the circle, the ring the rounded square.
        // Ours: the ring, which only an application that opts into the inset ring sees, goes around the 40 px layer
        // with a quarter of that as its corner. The sources read here do not include the code that sizes the ring.
        MaterialRipple ripple = SelectionIndication.Create(MaterialCheckbox.StateLayerSize, RippleExtent,
            static () => new CornerRadii(MaterialCheckbox.StateLayerSize * 0.25f));
        Node indication = ripple.Wrap(indicator, node);
        SelectionIndication.FollowPress(ripple, node);
        row.Add(Stack(indication).Width(MaterialCheckbox.TouchTargetSize).Height(MaterialCheckbox.TouchTargetSize).AlignItems(Align.Center));
        if (label is not null)
            row.Add(SelectionIndication.Label(label));
        return node;
    }

    internal static void Paint(CanvasContext context, Color box, Color border, Color mark, float progress, float centerShift)
    {
        float left = (context.Size.Width - MaterialCheckbox.BoxSize) / 2;
        float top = (context.Size.Height - MaterialCheckbox.BoxSize) / 2;
        var bounds = new Rect(left, top, MaterialCheckbox.BoxSize, MaterialCheckbox.BoxSize);
        // Source: Checkbox.kt, drawBox: one fill when the box and its border are the same colour, otherwise the box
        // inside the border's stroke.
        if (box == border)
        {
            context.FillRoundedRect(bounds, new CornerRadii(MaterialCheckbox.CornerRadius), box);
        }
        else
        {
            if (box.A > 0)
            {
                context.FillRoundedRect(
                    new Rect(left + MaterialCheckbox.StrokeWidth, top + MaterialCheckbox.StrokeWidth,
                        MaterialCheckbox.BoxSize - (2 * MaterialCheckbox.StrokeWidth),
                        MaterialCheckbox.BoxSize - (2 * MaterialCheckbox.StrokeWidth)),
                    new CornerRadii(MathF.Max(0, MaterialCheckbox.CornerRadius - MaterialCheckbox.StrokeWidth)), box);
            }

            context.DrawRect(bounds, Color.Transparent, border, MaterialCheckbox.StrokeWidth,
                new CornerRadii(MaterialCheckbox.CornerRadius));
        }

        if (!(mark.A > 0) || !(progress > 0))
            return;
        // Source: Checkbox.kt, drawCheck.
        float crossX = left + Lerp(0.4f, 0.5f, centerShift) * MaterialCheckbox.BoxSize;
        float crossY = top + Lerp(MaterialCheckbox.CheckCrossY, 0.5f, centerShift) * MaterialCheckbox.BoxSize;
        float leftX = left + MaterialCheckbox.CheckLeftX * MaterialCheckbox.BoxSize;
        float leftY = top + 0.5f * MaterialCheckbox.BoxSize;
        float rightX = left + MaterialCheckbox.CheckRightX * MaterialCheckbox.BoxSize;
        float rightY = top + Lerp(0.3f, 0.5f, centerShift) * MaterialCheckbox.BoxSize;
        DrawFraction(context, new Point(leftX, leftY), new Point(crossX, crossY), new Point(rightX, rightY), mark,
            MaterialCheckbox.StrokeWidth, progress);
    }

    private static void DrawFraction(CanvasContext context, Point start, Point middle, Point end, Color color, float width, float fraction)
    {
        float first = Length(start, middle);
        float second = Length(middle, end);
        float distance = Math.Clamp(fraction, 0, 1) * (first + second);
        if (distance <= first)
        {
            if (first > 0)
                context.DrawLine(start, LerpPoint(start, middle, distance / first), color, width, StrokeCap.Square);
        }
        else
        {
            context.DrawLine(start, middle, color, width, StrokeCap.Square);
            if (second > 0)
                context.DrawLine(middle, LerpPoint(middle, end, (distance - first) / second), color, width, StrokeCap.Square);
        }
    }

    private static float Length(Point a, Point b)
    {
        float x = b.X - a.X, y = b.Y - a.Y;
        return MathF.Sqrt((x * x) + (y * y));
    }

    private static Point LerpPoint(Point a, Point b, float amount) =>
        new(a.X + ((b.X - a.X) * amount), a.Y + ((b.Y - a.Y) * amount));
}


using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using static Fuju.Material.MaterialMath;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 Expressive checkbox, including its three-state parent form.</summary>
public static class MaterialCheckbox
{
    // Source: androidx.compose.material3 1.5.0, tokens/CheckboxTokens.kt and Checkbox.kt: the container, its
    // indication, stroke, corner, target and the check path's proportions.
    // The measurements a caller reads off the control, kept here rather than in the styles, which draw with them
    // and declare no constants of their own.
    /// <summary>The visible container side.</summary>
    public const float BoxSize = 18;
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
    public const float CheckCrossY = 0.65f;
    /// <summary>The checked path's start x fraction.</summary>
    public const float CheckLeftX = 0.25f;
    /// <summary>The checked path's end x fraction.</summary>
    public const float CheckRightX = 0.75f;

    /// <summary>Delay before the checkmark snaps away when unchecked.</summary>
    // Source: Checkbox.kt, SnapAnimationDelay.
    public static readonly TimeSpan UncheckDelay = TimeSpan.FromMilliseconds(100);

    /// <summary>Creates a two-state checkbox with an optional label.</summary>
    internal static MaterialCheckboxNode Create(Func<bool> isChecked, Action<bool> setChecked, string? label = null)
    {
        ArgumentNullException.ThrowIfNull(isChecked);
        ArgumentNullException.ThrowIfNull(setChecked);
        MaterialCheckboxNode node = Build(() => isChecked(), label);
        node.Checkable(isChecked, setChecked);
        return node;
    }

    /// <summary>Creates a checkbox whose state is unchecked, checked, or indeterminate.</summary>
    internal static MaterialCheckboxNode Create(Func<bool?> state, Action<bool?> setState, string? label = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(setState);
        MaterialCheckboxNode node = Build(state, label);
        node.Checkable(state, setState);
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
        var ripple = new MaterialRipple(MaterialColors.Primary, MaterialCorners.Full)
        {
            Shape = () => new CornerRadii(10),
            ContentColorSource = () => state() == true || state() is null ? MaterialColors.Primary : MaterialColors.OnSurface,
        };
        Node indication = ripple.Wrap(indicator, node);
        row.Add(Stack(indication).Width(MaterialCheckbox.TouchTargetSize).Height(MaterialCheckbox.TouchTargetSize).AlignItems(Align.Center));
        if (label is not null)
            row.Add(Text(label).Padding(start: 8));
        return node;
    }

    internal static void Paint(CanvasContext context, Func<bool?> state, float progress, float centerShift, bool invalid)
    {
        bool? value = state();
        float left = (context.Size.Width - MaterialCheckbox.BoxSize) / 2;
        float top = (context.Size.Height - MaterialCheckbox.BoxSize) / 2;
        var bounds = new Rect(left, top, MaterialCheckbox.BoxSize, MaterialCheckbox.BoxSize);
        bool disabled = context.IsDisabled;
        // The error state is the official checkbox spec's, absent from the pinned source: the outline, the container and
        // the mark take the error roles while the checkbox still shows unchecked, checked or indeterminate.
        Color surface = context.Resolve(MaterialColors.Surface);
        Color outline = context.Resolve(disabled ? MaterialColors.OnSurface : invalid ? MaterialColors.Error : MaterialColors.OnSurfaceVariant);
        Color box = value == false ? Color.Transparent
            : context.Resolve(disabled ? MaterialColors.OnSurface : invalid ? MaterialColors.Error : MaterialColors.Primary);
        Color mark = progress > 0
            ? context.Resolve(disabled ? MaterialColors.Surface : invalid ? MaterialColors.OnError : MaterialColors.OnPrimary)
            : Color.Transparent;
        if (disabled)
        {
            box = box.WithAlpha(box.A * MaterialCheckbox.DisabledContainerOpacity);
            outline = outline.WithAlpha(outline.A * MaterialCheckbox.DisabledContentOpacity);
        }

        if (value == false || (disabled && value == false))
            context.DrawRect(bounds, surface.WithAlpha(0), outline, MaterialCheckbox.StrokeWidth, new CornerRadii(MaterialCheckbox.CornerRadius));
        else
            context.FillRoundedRect(bounds, new CornerRadii(MaterialCheckbox.CornerRadius), box);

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


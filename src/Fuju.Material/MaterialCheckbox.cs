using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 Expressive checkbox, including its three-state parent form.</summary>
public static class MaterialCheckbox
{
    /// <summary>Creates a two-state checkbox with an optional label.</summary>
    public static RowLayout Create(Func<bool> isChecked, Action<bool> setChecked, string? label = null)
    {
        ArgumentNullException.ThrowIfNull(isChecked);
        ArgumentNullException.ThrowIfNull(setChecked);
        return Build(() => isChecked(), label).Checkable(isChecked, setChecked);
    }

    /// <summary>Creates a checkbox whose state is unchecked, checked, or indeterminate.</summary>
    public static RowLayout Create(Func<bool?> state, Action<bool?> setState, string? label = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(setState);
        return Build(state, label).Checkable(state, setState);
    }

    private static RowLayout Build(Func<bool?> state, string? label)
    {
        RowLayout target = Row().MinWidth(MaterialCheckboxStyles.TouchTargetSize)
            .MinHeight(MaterialCheckboxStyles.TouchTargetSize).AlignItems(Align.Center)
            .Style(MaterialCheckboxStyles.Root).Role(SemanticRole.CheckBox);
        if (label is not null)
            target.AccessibleName(label);

        var indicator = new MaterialCheckboxIndicator(state)
            .Width(MaterialCheckboxStyles.StateLayerSize).Height(MaterialCheckboxStyles.StateLayerSize);
        var ripple = new MaterialRipple(MaterialColors.Primary, MaterialShapes.Full)
        {
            Shape = () => new CornerRadii(10),
            ContentColorSource = () => state() == true || state() is null ? MaterialColors.Primary : MaterialColors.OnSurface,
        };
        Node indication = ripple.Wrap(indicator, target);
        target.Add(Stack(indication).Width(MaterialCheckboxStyles.TouchTargetSize).Height(MaterialCheckboxStyles.TouchTargetSize).AlignItems(Align.Center));
        if (label is not null)
            target.Add(Text(label).Padding(start: 8));
        return target;
    }

    internal static void Paint(CanvasContext context, Func<bool?> state, float progress, float centerShift)
    {
        bool? value = state();
        float left = (context.Size.Width - MaterialCheckboxStyles.BoxSize) / 2;
        float top = (context.Size.Height - MaterialCheckboxStyles.BoxSize) / 2;
        var bounds = new Rect(left, top, MaterialCheckboxStyles.BoxSize, MaterialCheckboxStyles.BoxSize);
        bool disabled = context.IsDisabled;
        Color surface = context.Resolve(MaterialColors.Surface);
        Color outline = context.Resolve(disabled ? MaterialColors.OnSurface : MaterialColors.OnSurfaceVariant);
        Color box = value == false ? Color.Transparent : context.Resolve(disabled ? MaterialColors.OnSurface : MaterialColors.Primary);
        Color mark = progress > 0 ? context.Resolve(disabled ? MaterialColors.Surface : MaterialColors.OnPrimary) : Color.Transparent;
        if (disabled)
        {
            box = box.WithAlpha(box.A * MaterialCheckboxStyles.DisabledContainerOpacity);
            outline = outline.WithAlpha(outline.A * MaterialCheckboxStyles.DisabledContentOpacity);
        }

        if (value == false || (disabled && value == false))
            context.DrawRect(bounds, surface.WithAlpha(0), outline, MaterialCheckboxStyles.StrokeWidth, new CornerRadii(MaterialCheckboxStyles.CornerRadius));
        else
            context.FillRoundedRect(bounds, new CornerRadii(MaterialCheckboxStyles.CornerRadius), box);

        float crossX = left + Lerp(0.4f, 0.5f, centerShift) * MaterialCheckboxStyles.BoxSize;
        float crossY = top + Lerp(MaterialCheckboxStyles.CheckCrossY, 0.5f, centerShift) * MaterialCheckboxStyles.BoxSize;
        float leftX = left + MaterialCheckboxStyles.CheckLeftX * MaterialCheckboxStyles.BoxSize;
        float leftY = top + 0.5f * MaterialCheckboxStyles.BoxSize;
        float rightX = left + MaterialCheckboxStyles.CheckRightX * MaterialCheckboxStyles.BoxSize;
        float rightY = top + Lerp(0.3f, 0.5f, centerShift) * MaterialCheckboxStyles.BoxSize;
        DrawFraction(context, new Point(leftX, leftY), new Point(crossX, crossY), new Point(rightX, rightY), mark,
            MaterialCheckboxStyles.StrokeWidth, progress);
    }

    private static float Lerp(float from, float to, float amount) => from + ((to - from) * amount);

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

internal sealed class MaterialCheckboxIndicator : Layout
{
    private readonly Func<bool?> _state;
    private readonly Animated<float> _progress;
    private readonly Animated<float> _centerShift;
    private readonly DelayedOffSnap _offSnap;

    public MaterialCheckboxIndicator(Func<bool?> state)
    {
        _state = state;
        bool? value = state();
        _progress = Animated.Create(value == false ? 0 : 1);
        _centerShift = Animated.Create(value is null ? 1 : 0);
        CanvasNode canvas = Canvas(context => MaterialCheckbox.Paint(context, _state, _progress.Value, _centerShift.Value))
            .Width(MaterialCheckboxStyles.StateLayerSize).Height(MaterialCheckboxStyles.StateLayerSize);
        AddChild(canvas);
        _offSnap = new DelayedOffSnap(this);
        Binding<bool?>.Start(this, state, static (node, value) => ((MaterialCheckboxIndicator)node).Retarget(value));
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(MaterialCheckboxStyles.StateLayerSize, MaterialCheckboxStyles.StateLayerSize));
        children[0].Measure(Constraints.Tight(size));
        children[0].Place(0, 0);
        return size;
    }

    private void Retarget(bool? value)
    {
        if (value == false && (_progress.Value > 0 || _centerShift.Value > 0))
        {
            if (WindowHost is { IsShowing: true } host && !host.Clock.ReducesMotion)
            {
                host.WakeAt(_offSnap, host.Clock.Now + MaterialCheckboxStyles.UncheckDelay);
                return;
            }

            _progress.SnapTo(0);
            _centerShift.SnapTo(0);
            return;
        }

        float progress = value == false ? 0 : 1;
        float shift = value is null ? 1 : 0;
        if (_progress.Target != progress)
            _ = _progress.AnimateTo(progress, MaterialMotion.SpatialDefault);
        if (_centerShift.Target != shift)
            _ = _centerShift.AnimateTo(shift, MaterialMotion.SpatialDefault);
    }

    private void FinishDelayedOff()
    {
        if (_state() == false)
        {
            _progress.SnapTo(0);
            _centerShift.SnapTo(0);
        }
    }

    private sealed class DelayedOffSnap(MaterialCheckboxIndicator owner) : IAnimator
    {
        public bool Tick(TimeSpan now, bool reduceMotion)
        {
            owner.FinishDelayedOff();
            return false;
        }
    }
}

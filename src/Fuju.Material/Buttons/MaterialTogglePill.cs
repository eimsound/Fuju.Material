using System.Numerics;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The toggle button's container: the pill ToggleButton.kt hands to a Surface, painted here so its corners can spring
/// between the ones its look names — <c>rememberAnimatedShape</c>'s motion, which a style swap cannot carry.
/// </summary>
internal sealed class MaterialTogglePill : Layout, IAnimator
{
    private readonly Node _content;
    private readonly Func<bool> _isChecked;
    private readonly MaterialToggleButtonLook _look;
    private readonly Node _interactionSource;
    private readonly CanvasNode _container;
    private Track _corner;
    private float _cornerTarget;
    private Track _fill;
    private float _fillTarget;
    private AnimationClock? _clock;

    /// <summary>The corner the container is drawn at, which the indication follows.</summary>
    internal float CurrentCorner => _corner.Value.X;

    /// <summary>Runs after the corner moves, so the overlays over the container paint again at the new one.</summary>
    internal Action? ShapeChanged;

    internal MaterialTogglePill(Node content, Func<bool> isChecked, MaterialToggleButtonLook look, Node interactionSource)
    {
        _content = content;
        _isChecked = isChecked;
        _look = look;
        _interactionSource = interactionSource;
        _cornerTarget = Corner(isChecked());
        _corner.SnapTo(new Vector4(_cornerTarget, 0, 0, 0));
        _fillTarget = isChecked() ? 1 : 0;
        _fill.SnapTo(new Vector4(_fillTarget, 0, 0, 0));
        _container = UI.Canvas(PaintContainer);
        AddChild(_container);
        if (look.Shape is { } shape)
        {
            // ToggleButton.kt's Surface clips its content to its shape.
            var clip = new MaterialShapeClip(content);
            clip.SetShape(shape);
            AddChild(clip);
        }
        else
        {
            AddChild(content);
        }
        // Source: ToggleButton.kt, ToggleButtonColors.contentColor(enabled, checked): the checked or unchecked content
        // role, and when disabled FilledButtonTokens.DisabledLabelTextColor (onSurfaceVariant) at DisabledLabelTextOpacity
        // (0.38) whatever the checked state. The disabled container is the ripple's fill, so the pill paints none and the
        // opacity here fades the content alone.
        _uncheckedStyle = ContentStyle(look.UncheckedContent);
        _checkedStyle = ContentStyle(look.CheckedContent);
        this.Style(() => _isChecked() ? _checkedStyle : _uncheckedStyle);
    }

    private readonly Style _uncheckedStyle;
    private readonly Style _checkedStyle;

    private static Style ContentStyle(ColorToken content)
    {
        Style style = new Style().Foreground(content)
            .Disabled(static s => s.Foreground(MaterialColors.OnSurfaceVariant).Opacity(MaterialStateLayer.Disabled));
        style.Freeze();
        return style;
    }

    /// <summary>Follows the checked state: each change repaints the colours and springs the corners.</summary>
    internal void Bind(Func<bool> isChecked) =>
        Binding<bool>.Start(this, isChecked, static (node, _) => ((MaterialTogglePill)node).Retarget());

    /// <summary>Follows a press: ToggleButton.kt's pressed shape squares the corners while the press is held.</summary>
    internal void RetargetFromInteraction() => Retarget();

    private void Retarget()
    {
        bool pressed = _interactionSource.GetInteraction() is { IsPressed: true } or { IsKeyPressed: true };
        float cornerTarget = _look.Shape is not null ? 0 : pressed ? _look.PressedCorner : Corner(_isChecked());
        // The fill crosses over on the effects motion rather than swapping, so the switch of states reads as a change
        // rather than a flash; the shape keeps ToggleButton.kt's own spring.
        float fillTarget = _isChecked() ? 1 : 0;
        bool cornerMoves = cornerTarget != _cornerTarget;
        bool fillMoves = fillTarget != _fillTarget;
        if (!cornerMoves && !fillMoves)
        {
            _container.InvalidatePaint();
            return;
        }

        AnimationClock? clock = WindowHost is { IsShowing: true } host ? host.Clock : null;
        if (clock is null || clock.ReducesMotion)
        {
            _clock?.Remove(this);
            _clock = null;
            if (cornerMoves)
                _corner.SnapTo(new Vector4(cornerTarget, 0, 0, 0));
            if (fillMoves)
                _fill.SnapTo(new Vector4(fillTarget, 0, 0, 0));
        }
        else
        {
            if (cornerMoves)
                _corner.StartSpring(_corner.Value, new Vector4(cornerTarget, 0, 0, 0), MaterialMotionTokens.SpatialFast.At(this));
            if (fillMoves)
                _fill.StartSpring(_fill.Value, new Vector4(fillTarget, 0, 0, 0), MaterialMotionTokens.EffectsDefault.At(this));
            _clock = clock;
            if (!clock.IsAnimating(this))
                clock.Add(this);
        }

        _cornerTarget = cornerTarget;
        _fillTarget = fillTarget;
        _container.InvalidatePaint();
        ShapeChanged?.Invoke();
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        bool shape = _corner.Advance(now, reduceMotion);
        bool fill = _fill.Advance(now, reduceMotion);
        _container.InvalidatePaint();
        if (shape)
            ShapeChanged?.Invoke();
        if (!shape && !fill)
            _clock = null;
        return shape || fill;
    }

    protected override void OnUnmount()
    {
        _clock?.Remove(this);
        _clock = null;
        base.OnUnmount();
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(children[1].Measure(constraints));
        children[0].Measure(Constraints.Tight(size));
        children[0].Place(0, 0);
        children[1].Place(0, 0);
        return size;
    }

    private float Corner(bool on) => on ? _look.CheckedCorner : _look.UncheckedCorner;

    private void PaintContainer(CanvasContext context)
    {
        Size size = context.Size;
        if (!(size.Width > 0) || !(size.Height > 0))
            return;
        // Source: ToggleButton.kt, ToggleButtonColors.containerColor(enabled, checked): the disabled container replaces
        // the checked and unchecked ones. The shared ripple paints it (onSurface at 0.10) under the pill, so the pill
        // paints nothing while disabled.
        if (context.IsDisabled)
            return;
        Color fill = Blend(context.Resolve(_look.UncheckedContainer), context.Resolve(_look.CheckedContainer), _fill.Value.X);
        if (fill.A == 0)
            return;
        if (_look.Shape is { } shape)
        {
            PathBuilder path = context.NewPath();
            shape.AddTo(path, new Rect(0, 0, size.Width, size.Height));
            context.FillPath(path, fill);
            return;
        }

        context.FillRoundedRect(new Rect(0, 0, size.Width, size.Height), new CornerRadii(_corner.Value.X), fill);
    }

    private static Color Blend(Color from, Color to, float amount)
    {
        amount = Math.Clamp(amount, 0, 1);
        return new Color(
            from.R + ((to.R - from.R) * amount),
            from.G + ((to.G - from.G) * amount),
            from.B + ((to.B - from.B) * amount),
            from.A + ((to.A - from.A) * amount));
    }
}

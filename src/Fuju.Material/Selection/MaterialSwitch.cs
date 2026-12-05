using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Controls;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 Expressive switch with the standard and checked-icon configurations supported by Compose.</summary>
public static class MaterialSwitch
{
    // Source: androidx.compose.material3 1.5.0, tokens/SwitchTokens.kt and Switch.kt.
    // The measurements a caller reads off the control, kept here rather than in the styles, which draw with them
    // and declare no constants of their own.
    /// <summary>The track width.</summary>
    public const float TrackWidth = 52;
    /// <summary>The track height.</summary>
    public const float TrackHeight = 32;
    /// <summary>The thumb indication diameter.</summary>
    public const float StateLayerSize = 40;
    /// <summary>The unselected handle size.</summary>
    public const float UnselectedHandleSize = 16;
    /// <summary>The selected and icon handle size.</summary>
    public const float SelectedHandleSize = 24;
    /// <summary>The pressed handle size.</summary>
    public const float PressedHandleSize = 28;
    /// <summary>The track outline width.</summary>
    public const float TrackOutlineWidth = 2;
    /// <summary>The minimum interactive target side.</summary>
    public const float TouchTargetSize = 48;
    /// <summary>The unselected thumb's start offset, centered within the track.</summary>
    public const float UncheckedOffset = 8;
    /// <summary>The selected thumb's start offset.</summary>
    public const float CheckedOffset = 24;
    /// <summary>The pressed unselected thumb's start offset.</summary>
    public const float PressedUncheckedOffset = 2;
    /// <summary>The pressed selected thumb's start offset.</summary>
    public const float PressedCheckedOffset = 22;
    /// <summary>The disabled track opacity.</summary>
    public const float DisabledTrackOpacity = 0.12f;

    /// <summary>Creates a standard switch with an optional accessible label.</summary>
    internal static RowLayout Create(Func<bool> isChecked, Action<bool> setChecked, string? label = null) => Build(isChecked, setChecked, label, false);
    /// <summary>Creates a switch that shows the Compose-supported check icon in its selected thumb.</summary>
    internal static RowLayout WithIcon(Func<bool> isChecked, Action<bool> setChecked, string? label = null) => Build(isChecked, setChecked, label, true);

    private static RowLayout Build(Func<bool> isChecked, Action<bool> setChecked, string? label, bool withIcon)
    {
        ArgumentNullException.ThrowIfNull(isChecked);
        ArgumentNullException.ThrowIfNull(setChecked);
        RowLayout target = Row().MinWidth(MaterialSwitch.TouchTargetSize)
            .MinHeight(MaterialSwitch.TouchTargetSize).AlignItems(Align.Center)
            .Style(MaterialSwitchStyles.Root).Checkable(isChecked, setChecked, keypad: false).Role(SemanticRole.Switch);
        if (label is not null)
            target.AccessibleName(label);

        var track = new MaterialSwitchTrack(isChecked, target, withIcon)
            .Width(MaterialSwitch.TrackWidth).Height(MaterialSwitch.TrackHeight);
        var trackFeedback = new MaterialRipple(MaterialColors.Secondary, MaterialCorners.Full)
        {
            KeyboardRipple = false,
            FocusIndicator = MaterialFocusIndicator.InsetRing,
        };
        Node visual = trackFeedback.Wrap(track, target);
        target.Add(visual);
        target.OnPointerPressed(track.RememberPress);
        if (label is not null)
            target.Add(Text(label).Padding(start: 8));
        return target;
    }
}

internal sealed class MaterialSwitchTrack : Layout, IAnimator
{
    private readonly Func<bool> _checked;
    private readonly Node _interactionSource;
    private readonly bool _withIcon;
    private Track _handle;
    private Vector4 _handleTarget;
    private AnimationClock? _animationClock;
    private readonly CanvasNode _thumbCanvas;
    private readonly MaterialRipple _thumbRipple;
    private readonly Node _thumbRippleSurface;
    private bool _thumbRippleActive;
    private Point _pressPosition;
    private bool _hasPressPosition;

    public MaterialSwitchTrack(Func<bool> isChecked, Node interactionSource, bool withIcon)
    {
        _checked = isChecked;
        _interactionSource = interactionSource;
        _withIcon = withIcon;
        bool on = isChecked();
        _handleTarget = new Vector4(on ? MaterialSwitch.CheckedOffset : MaterialSwitch.UncheckedOffset,
            on ? MaterialSwitch.SelectedHandleSize : MaterialSwitch.UnselectedHandleSize, 0, 0);
        _handle.SnapTo(_handleTarget);

        CanvasNode trackCanvas = Canvas(context => PaintTrack(context, _checked))
            .Width(MaterialSwitch.TrackWidth).Height(MaterialSwitch.TrackHeight)
            .TestId("material-switch-track");
        _thumbCanvas = Canvas(PaintThumb).Width(MaterialSwitch.StateLayerSize).Height(MaterialSwitch.StateLayerSize)
            .TestId("material-switch-thumb-canvas");
        _thumbRipple = new MaterialRipple(MaterialColors.OnPrimaryContainer, MaterialCorners.Full)
        {
            ContentColorSource = () => _checked() ? MaterialColors.OnPrimaryContainer : MaterialColors.SurfaceContainerHighest,
            FocusIndicator = MaterialFocusIndicator.Opacity,
        };
        Node rippleSource = Stack(); // Press indication only; the track carries the switch's inset focus ring.
        _thumbRippleSurface = _thumbRipple.Wrap(_thumbCanvas, rippleSource).TestId("material-switch-thumb");
        AddChild(trackCanvas);
        AddChild(_thumbRippleSurface);
        this.InteractionStateFrom(interactionSource);
        Binding<bool>.Start(this, isChecked, static (node, value) => ((MaterialSwitchTrack)node).Retarget(value));
        Retarget(on);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(MaterialSwitch.TrackWidth, MaterialSwitch.TrackHeight));
        children[0].Measure(Constraints.Tight(size));
        children[0].Place(0, 0);
        float d = _handle.Value.Y;
        children[1].Measure(Constraints.Tight(new Size(MaterialSwitch.StateLayerSize, MaterialSwitch.StateLayerSize)));
        children[1].Place(_handle.Value.X + d / 2 - (MaterialSwitch.StateLayerSize / 2), (size.Height - MaterialSwitch.StateLayerSize) / 2);
        return size;
    }

    protected override void OnStateSourceChanged()
    {
        base.OnStateSourceChanged();
        Retarget(_checked());
        UpdateThumbRipple();
    }

    internal void RememberPress(PointerEventArgs e)
    {
        if (e.Button != PointerButton.Primary)
            return;
        _pressPosition = ToThumbLocal(e.WindowPosition);
        _hasPressPosition = true;
    }

    private void UpdateThumbRipple()
    {
        bool pressed = _interactionSource.GetInteraction() is { IsPressed: true } or { IsKeyPressed: true };
        if (pressed == _thumbRippleActive)
            return;
        _thumbRippleActive = pressed;
        if (pressed)
        {
            Point center = new(_thumbRippleSurface.Bounds.Width / 2, _thumbRippleSurface.Bounds.Height / 2);
            _thumbRipple.Press(_hasPressPosition ? _pressPosition : center);
        }
        else
        {
            _thumbRipple.Release();
            _hasPressPosition = false;
        }
    }

    private Point ToThumbLocal(Point windowPosition)
    {
        float x = 0, y = 0;
        for (Node? node = _thumbRippleSurface; node is not null; node = node.Parent)
        {
            x += node.Bounds.X;
            y += node.Bounds.Y;
        }
        return new Point(windowPosition.X - x, windowPosition.Y - y);
    }

    private void Retarget(bool on)
    {
        bool pressed = _interactionSource.GetInteraction() is { IsPressed: true } or { IsKeyPressed: true };
        float targetSize = pressed ? MaterialSwitch.PressedHandleSize : on ? MaterialSwitch.SelectedHandleSize : MaterialSwitch.UnselectedHandleSize;
        float targetOffset = pressed
            ? on ? MaterialSwitch.PressedCheckedOffset : MaterialSwitch.PressedUncheckedOffset
            : on ? MaterialSwitch.CheckedOffset : MaterialSwitch.UncheckedOffset;
        Vector4 target = new(targetOffset, targetSize, 0, 0);
        AnimationClock? clock = WindowHost is { IsShowing: true } host ? host.Clock : null;
        if (_handleTarget == target)
            return;
        _handleTarget = target;
        if (clock is null || clock.ReducesMotion || pressed)
        {
            _animationClock?.Remove(this);
            _animationClock = null;
            _handle.SnapTo(target);
        }
        else
        {
            _handle.StartSpring(_handle.Value, target, MaterialMotion.SpatialFast);
            _animationClock = clock;
            clock.Add(this);
        }
        InvalidateLayout();
        InvalidatePaint();
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        bool running = _handle.Advance(now, reduceMotion);
        InvalidateLayout();
        if (!running)
            _animationClock = null;
        return running;
    }

    protected override void OnUnmount()
    {
        _animationClock?.Remove(this);
        _animationClock = null;
        _handle.SnapTo(_handleTarget);
        if (_thumbRippleActive)
        {
            _thumbRipple.Cancel();
            _thumbRippleActive = false;
        }
        base.OnUnmount();
    }

    private void PaintThumb(CanvasContext context)
    {
        float diameter = _handle.Value.Y;
        float left = (context.Size.Width - diameter) / 2;
        float top = (context.Size.Height - diameter) / 2;
        bool on = _checked();
        bool disabled = context.IsDisabled;
        Color fill = context.Resolve(on ? MaterialColors.OnPrimary : MaterialColors.Outline);
        bool active = _interactionSource.GetInteraction() is { IsHovered: true } or { IsFocusVisible: true } or { IsPressed: true } or { IsKeyPressed: true };
        if (disabled)
            fill = on ? context.Resolve(MaterialColors.Surface) : context.Resolve(MaterialColors.OnSurface).WithAlpha(0.38f);
        if (!disabled && active)
            fill = context.Resolve(on ? MaterialColors.PrimaryContainer : MaterialColors.OnSurfaceVariant);
        context.FillRoundedRect(new Rect(left, top, diameter, diameter), new CornerRadii(diameter / 2), fill);
        if (_withIcon && on)
        {
            Color icon = context.Resolve(disabled ? MaterialColors.OnSurface : MaterialColors.OnPrimaryContainer);
            if (disabled) icon = icon.WithAlpha(0.38f);
            float cx = context.Size.Width / 2;
            float cy = context.Size.Height / 2;
            context.DrawLine(new Point(cx - 4, cy), new Point(cx - 1, cy + 3), icon, 2, StrokeCap.Square);
            context.DrawLine(new Point(cx - 1, cy + 3), new Point(cx + 5, cy - 3), icon, 2, StrokeCap.Square);
        }
    }

    private static void PaintTrack(CanvasContext context, Func<bool> isChecked)
    {
        bool on = isChecked();
        bool disabled = context.IsDisabled;
        Color fill = context.Resolve(on ? MaterialColors.Primary : MaterialColors.SurfaceContainerHighest);
        Color border = on ? Color.Transparent : context.Resolve(MaterialColors.Outline);
        if (disabled)
        {
            fill = context.Resolve(on ? MaterialColors.OnSurface : MaterialColors.SurfaceContainerHighest).WithAlpha(MaterialSwitch.DisabledTrackOpacity);
            border = on ? Color.Transparent : context.Resolve(MaterialColors.OnSurface).WithAlpha(MaterialSwitch.DisabledTrackOpacity);
        }
        context.DrawRect(new Rect(0, 0, context.Size.Width, context.Size.Height), fill, border,
            on ? 0 : MaterialSwitch.TrackOutlineWidth,
            new CornerRadii(context.Size.Height / 2));
    }
}

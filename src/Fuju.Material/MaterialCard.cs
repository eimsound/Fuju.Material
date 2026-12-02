// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The Material 3 Expressive elevated, filled and outlined card containers.</summary>
/// <remarks>
/// <para>Cards hold app supplied content. Passive cards have no input behavior; clickable cards expose a named button.</para>
/// <para>
/// The normative component sources are <see href="https://m3.material.io/components/cards/specs">card specs</see>,
/// <see href="https://m3.material.io/components/cards/guidelines">card guidelines</see> and
/// <see href="https://m3.material.io/components/cards/accessibility">card accessibility</see>. Values follow the
/// pinned <see href="https://github.com/androidx/androidx/blob/919e948eaa351c590e7e6fc89d4014fad7a6e78c/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/Card.kt">Compose Card.kt</see>
/// and the Material card tokens. Clickable cards paint their ripple and state layers after their app content, preserving
/// input to nested controls.
/// </para>
/// </remarks>
public static class MaterialCard
{
    /// <summary>Creates a passive elevated card with app supplied content.</summary>
    public static Node Elevated(Node content) => Create(MaterialCardVariant.Elevated, content, null, null, true);

    /// <summary>Creates a clickable elevated card.</summary>
    /// <param name="content">The app supplied content.</param>
    /// <param name="onClick">The action invoked by pointer, keyboard or assistive technology.</param>
    /// <param name="accessibleName">The card's accessible name.</param>
    /// <param name="enabled">Whether the card responds to activation.</param>
    public static Node Elevated(Node content, Action onClick, string accessibleName, bool enabled = true) =>
        Create(MaterialCardVariant.Elevated, content, onClick, accessibleName, enabled);

    /// <summary>Creates a passive filled card with app supplied content.</summary>
    public static Node Filled(Node content) => Create(MaterialCardVariant.Filled, content, null, null, true);

    /// <summary>Creates a clickable filled card.</summary>
    /// <param name="content">The app supplied content.</param>
    /// <param name="onClick">The action invoked by pointer, keyboard or assistive technology.</param>
    /// <param name="accessibleName">The card's accessible name.</param>
    /// <param name="enabled">Whether the card responds to activation.</param>
    public static Node Filled(Node content, Action onClick, string accessibleName, bool enabled = true) =>
        Create(MaterialCardVariant.Filled, content, onClick, accessibleName, enabled);

    /// <summary>Creates a passive outlined card with app supplied content.</summary>
    public static Node Outlined(Node content) => Create(MaterialCardVariant.Outlined, content, null, null, true);

    /// <summary>Creates a clickable outlined card.</summary>
    /// <param name="content">The app supplied content.</param>
    /// <param name="onClick">The action invoked by pointer, keyboard or assistive technology.</param>
    /// <param name="accessibleName">The card's accessible name.</param>
    /// <param name="enabled">Whether the card responds to activation.</param>
    public static Node Outlined(Node content, Action onClick, string accessibleName, bool enabled = true) =>
        Create(MaterialCardVariant.Outlined, content, onClick, accessibleName, enabled);

    private static Node Create(MaterialCardVariant variant, Node content, Action? onClick, string? accessibleName, bool enabled)
    {
        ArgumentNullException.ThrowIfNull(content);
        bool clickable = onClick is not null;
        if (clickable)
        {
            ArgumentNullException.ThrowIfNull(accessibleName);
            if (accessibleName.Length == 0)
                throw new ArgumentException("The accessible name must not be empty.", nameof(accessibleName));
        }

        Node card = new MaterialCardNode(variant, content).Style(MaterialCardStyles.Get(variant, clickable));
        if (clickable)
        {
            card.Clickable(onClick!).AccessibleName(accessibleName!).Enabled(enabled);
            ((MaterialCardNode)card).EnableFeedback();
        }

        return card;
    }
}

internal enum MaterialCardVariant : byte
{
    Elevated,
    Filled,
    Outlined,
}

/// <summary>A card surface whose feedback is painted after its children without joining hit testing.</summary>
internal sealed class MaterialCardNode : Layout, IAnimator
{
    // Source: androidx.compose.material3 1.5.0, material3-ripple/RippleAnimation.kt: bounded ripple grows for 225 ms
    // on FastOutSlowIn, starts at 30% of the long side and ends 10 dp beyond half the diagonal; alpha enters for 75 ms
    // and fades for 150 ms, linearly. State layer timing follows Ripple.kt: hover in 15 ms, focus in 45 ms and out
    // 15 ms. Reduced motion snaps each track to its endpoint.
    private static readonly Motion RippleRadiusMotion = Motion.Milliseconds(225, MaterialMotion.Legacy); // Source: RippleAnimation.kt, RadiusAnimationSpec.
    private static readonly Motion RippleCenterMotion = Motion.Milliseconds(225, Easing.Linear); // Source: RippleAnimation.kt, CenterAnimationSpec.
    private static readonly Motion HoverInMotion = Motion.Milliseconds(15, Easing.Linear); // Source: Ripple.kt, Hovered state layer.
    private static readonly Motion FocusInMotion = Motion.Milliseconds(45, Easing.Linear); // Source: Ripple.kt, Focused state layer.
    private static readonly Motion StateOutMotion = Motion.Milliseconds(15, Easing.Linear); // Source: Ripple.kt, exited state layer.

    // Source: Ripple.kt's inset focus ring: outer Secondary stroke 2 dp at inset 0; inner OnSecondary stroke 3 dp at inset 1.
    private const float FocusOuterWidth = 2;
    private const float FocusInnerWidth = 3;
    private const float FocusInnerInset = 1;
    private const float RippleExtraRadius = 10; // Source: RippleAnimation.kt, BoundedRippleExtraRadius.

    private readonly MaterialCardVariant _variant;
    private readonly Node _content;
    private Track _layerTrack;
    private Track _focusTrack;
    private List<Ripple>? _ripples;
    private AnimationClock? _clock;
    private bool _clickable;
    private bool _animatorRegistered;
    private bool _hover;
    private bool _focus;
    private bool _pressed;
    private Point _pressPoint;
    private bool _hasPressPoint;
    private LayerState _layer;

    public MaterialCardNode(MaterialCardVariant variant, Node content)
    {
        _variant = variant;
        _content = Column(content).Style(MaterialCardStyles.Content);
        AddChild(_content);
        _layerTrack.SnapTo(new System.Numerics.Vector4(0));
        _focusTrack.SnapTo(new System.Numerics.Vector4(0));
    }

    public void EnableFeedback()
    {
        _clickable = true;
        AddInteractionFollower(this);
        InputModifiers.OnPointerPressed(this, TrackPointerPressed);
    }

    protected override void OnMount() => _clock = WindowHost?.Clock;

    protected override void OnUnmount()
    {
        if (_animatorRegistered && _clock is not null)
            _clock.Remove(this);
        _animatorRegistered = false;
        _ripples?.Clear();
        _clock = null;
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = default;
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            if (ReferenceEquals(child.Node, _content))
            {
                size = child.Measure(constraints);
                child.Place(0, 0);
            }
        }

        return size;
    }

    protected override void PaintContent(PaintContext context)
    {
        Size size = Bounds.Size;
        Color surface = context.Theme.Get(ContainerRole(_variant));
        Color fill = surface;
        Color border = _variant == MaterialCardVariant.Outlined
            ? context.Theme.Get(MaterialColors.OutlineVariant)
            : Color.Transparent;
        float borderWidth = _variant == MaterialCardVariant.Outlined ? 1 : 0; // Source: OutlinedCardTokens.OutlineWidth.

        if (_clickable && !IsEffectivelyEnabled)
        {
            if (_variant == MaterialCardVariant.Elevated)
            {
                // Source: ElevatedCardTokens disabledContainerColor = surface at opacity 0.38 over surface: surface.
                Color disabled = context.Theme.Get(MaterialColors.Surface);
                fill = Composite(MaterialStateLayer.Over(disabled, 0.38f), disabled);
            }
            else if (_variant == MaterialCardVariant.Filled)
            {
                // Source: CardDefaults.defaultCardColors composites surfaceVariant at FilledCardTokens.DisabledContainerOpacity over the enabled container.
                fill = Composite(
                    MaterialStateLayer.Over(context.Theme.Get(MaterialColors.SurfaceVariant), 0.38f),
                    surface);
            }
            else
            {
                // Source: CardDefaults.outlinedCardBorder composites DisabledOutlineColor at DisabledOutlineOpacity over ElevatedCardTokens.ContainerColor.
                border = Composite(
                    MaterialStateLayer.Over(context.Theme.Get(MaterialColors.Outline), 0.12f),
                    context.Theme.Get(MaterialColors.SurfaceContainerLow));
            }
        }

        var bounds = new Rect(0, 0, size.Width, size.Height);
        float radius = context.Theme.Get(MaterialShapes.Medium);
        var radii = new CornerRadii(radius);
        context.FillQuad(bounds, fill, border, new Edges(borderWidth), radii);
    }

    protected override void PaintChildren(PaintContext context)
    {
        base.PaintChildren(context);
        if (!_clickable || !IsEffectivelyEnabled)
            return;

        Size size = Bounds.Size;
        if (!(size.Width > 0) || !(size.Height > 0))
            return;

        var bounds = new Rect(0, 0, size.Width, size.Height);
        CornerRadii radii = new(context.Theme.Get(MaterialShapes.Medium));
        if (!context.PushClip(bounds, radii))
            return;

        Color contentColor = context.Theme.Get(MaterialColors.OnSurface);
        for (int i = 0; i < (_ripples?.Count ?? 0); i++)
            PaintRipple(context, bounds, size, contentColor, _ripples![i]);

        float layerAlpha = Math.Clamp(_layerTrack.Value.X, 0, 1);
        if (layerAlpha > 0)
            context.FillRect(bounds, MaterialStateLayer.Over(contentColor, layerAlpha));

        PaintFocusRing(context, bounds, radii, Math.Clamp(_focusTrack.Value.X, 0, 1));
        context.PopClip();
    }

    protected override void OnStateSourceChanged()
    {
        base.OnStateSourceChanged();
        if (!_clickable)
            return;

        bool enabled = IsEffectivelyEnabled;
        NodeInteraction state = GetInteraction();
        bool hoverChanged = state.IsHovered != _hover;
        bool focusChanged = state.IsFocusVisible != _focus;
        bool pressedChanged = state.IsPressed != _pressed;
        _hover = enabled && state.IsHovered;
        _focus = enabled && state.IsFocusVisible;

        if (!enabled)
        {
            _pressed = false;
            _ripples?.Clear();
            SetLayer(LayerState.None);
            SetFocus(false);
            return;
        }

        if (pressedChanged)
        {
            _pressed = state.IsPressed;
            if (_pressed)
            {
                Point origin = state.IsKeyPressed || !_hasPressPoint
                    ? new Point(Bounds.Width / 2, Bounds.Height / 2)
                    : _pressPoint;
                BeginRipple(origin);
            }
            else
            {
                _hasPressPoint = false;
                ReleaseRipple();
            }
        }

        LayerState next = SelectLayer(hoverChanged, focusChanged);
        SetLayer(next);
        SetFocus(_focus);
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        bool running = _layerTrack.Advance(now, reduceMotion);
        running |= _focusTrack.Advance(now, reduceMotion);
        if (_ripples is { } ripples)
        {
            for (int i = ripples.Count - 1; i >= 0; i--)
            {
                Ripple ripple = ripples[i];
                bool radiusRunning = ripple.Radius.Advance(now, reduceMotion);
                bool centerRunning = ripple.Center.Advance(now, reduceMotion);
                bool expired = reduceMotion
                    ? ripple.Released
                    : ripple.Released && FadeFinished(ripple, now);
                if (expired)
                {
                    ripples.RemoveAt(i);
                    continue;
                }

                running |= radiusRunning || centerRunning;
            }
        }

        InvalidatePaint();
        if (!running)
            _animatorRegistered = false;
        return running;
    }

    private void TrackPointerPressed(PointerEventArgs e)
    {
        if (e.Handled || e.Target != this || e.Button != PointerButton.Primary)
            return;
        _pressPoint = e.Position;
        _hasPressPoint = true;
    }

    private void BeginRipple(Point origin)
    {
        if (_clock is null)
            return;
        _ripples ??= new List<Ripple>(2);
        float width = Bounds.Width;
        float height = Bounds.Height;
        if (!(width > 0) || !(height > 0))
            return;

        for (int i = _ripples.Count - 1; i >= 0; i--)
        {
            Ripple old = _ripples[i];
            if (old.Released && FadeFinished(old, _clock.Now))
                _ripples.RemoveAt(i);
        }

        float start = MathF.Max(width, height) * 0.3f; // Source: RippleAnimation.kt, BoundedRippleRadius.
        float end = MathF.Sqrt((width * width) + (height * height)) / 2 + RippleExtraRadius;
        var ripple = new Ripple(origin, _clock.Now, start, end, _clock);
        _ripples.Add(ripple);
        if (_clock.ReducesMotion)
            ripple.SnapToEnd();
        else
            StartAnimator();
    }

    private void ReleaseRipple()
    {
        if (_ripples is not { Count: > 0 } ripples)
            return;
        for (int i = ripples.Count - 1; i >= 0; i--)
        {
            Ripple ripple = ripples[i];
            if (!ripple.Released)
            {
                ripple.Released = true;
                ripple.ReleasedAt = _clock?.Now ?? ripple.StartedAt;
                if (_clock?.ReducesMotion == true)
                    ripples.RemoveAt(i);
                else
                    StartAnimator();
                return;
            }
        }
    }

    private void SetLayer(LayerState next)
    {
        if (next == _layer)
            return;
        _layer = next;
        float target = next switch
        {
            LayerState.Hover => MaterialStateLayer.Hover,
            LayerState.Focus => 0,
            _ => 0,
        };
        Motion motion = next switch
        {
            LayerState.Hover => HoverInMotion,
            LayerState.Focus => FocusInMotion,
            _ => StateOutMotion,
        };
        Animate(ref _layerTrack, target, motion);
    }

    private void SetFocus(bool focus)
    {
        float target = focus ? 1 : 0;
        if (MathF.Abs(_focusTrack.Target.X - target) < 0.0001f)
            return;
        if (_clock?.ReducesMotion == true)
        {
            _focusTrack.SnapTo(new System.Numerics.Vector4(target));
            return;
        }

        _focusTrack.StartSpring(_focusTrack.Value, new System.Numerics.Vector4(target), focus ? MaterialMotion.SpatialFast : MaterialMotion.EffectsFast);
        StartAnimator();
    }

    private void Animate(ref Track track, float target, Motion motion)
    {
        if (_clock?.ReducesMotion == true)
        {
            track.SnapTo(new System.Numerics.Vector4(target));
            return;
        }

        track.StartTween(track.Value, new System.Numerics.Vector4(target), motion);
        StartAnimator();
    }

    private void StartAnimator()
    {
        if (_clock is null || _animatorRegistered)
            return;
        _animatorRegistered = true;
        _clock.Add(this);
    }

    private LayerState SelectLayer(bool hoverChanged, bool focusChanged)
    {
        if (_hover && _focus)
        {
            if (hoverChanged && !focusChanged)
                return LayerState.Hover;
            if (focusChanged && !hoverChanged)
                return LayerState.Focus;
            return _layer is LayerState.Hover or LayerState.Focus ? _layer : LayerState.Focus;
        }

        if (_hover)
            return LayerState.Hover;
        if (_focus)
            return LayerState.Focus;
        return LayerState.None;
    }

    private static void PaintRipple(PaintContext context, Rect bounds, Size size, Color color, Ripple ripple)
    {
        float alpha = RippleAlpha(ripple, ripple.Clock?.Now ?? ripple.StartedAt);
        float radius = MathF.Max(0, ripple.Radius.Value.X);
        if (!(alpha > 0) || !(radius > 0))
            return;
        float t = Math.Clamp(ripple.Center.Value.X, 0, 1);
        var center = new Point(
            ripple.Origin.X + ((size.Width / 2) - ripple.Origin.X) * t,
            ripple.Origin.Y + ((size.Height / 2) - ripple.Origin.Y) * t);
        var circle = new Rect(center.X - radius, center.Y - radius, radius * 2, radius * 2);
        context.FillQuad(circle, MaterialStateLayer.Over(color, MaterialStateLayer.Pressed * alpha), Color.Transparent, default, new CornerRadii(radius));
    }

    private static void PaintFocusRing(PaintContext context, Rect bounds, CornerRadii radii, float progress)
    {
        if (!(progress > 0))
            return;
        Color outer = context.Theme.Get(MaterialColors.Secondary);
        Color inner = context.Theme.Get(MaterialColors.OnSecondary);
        PaintRing(context, bounds, radii, FocusInnerInset * progress, FocusInnerWidth * progress, inner);
        PaintRing(context, bounds, radii, 0, FocusOuterWidth * progress, outer);
    }

    private static void PaintRing(PaintContext context, Rect bounds, CornerRadii radii, float inset, float width, Color color)
    {
        if (!(color.A > 0) || !(width > 0))
            return;
        float w = bounds.Width - inset * 2;
        float h = bounds.Height - inset * 2;
        if (!(w > 0) || !(h > 0))
            return;
        var ring = new Rect(bounds.X + inset, bounds.Y + inset, w, h);
        CornerRadii innerRadii = new(
            MathF.Max(0, radii.TopLeft - inset),
            MathF.Max(0, radii.TopRight - inset),
            MathF.Max(0, radii.BottomRight - inset),
            MathF.Max(0, radii.BottomLeft - inset));
        context.FillQuad(ring, Color.Transparent, color, new Edges(width), innerRadii);
    }

    private static ColorToken ContainerRole(MaterialCardVariant variant) => variant switch
    {
        MaterialCardVariant.Elevated => MaterialColors.SurfaceContainerLow,
        MaterialCardVariant.Filled => MaterialColors.SurfaceContainerHighest,
        _ => MaterialColors.Surface,
    };

    private static Color Composite(Color top, Color bottom)
    {
        float alpha = top.A + bottom.A * (1 - top.A);
        if (!(alpha > 0))
            return Color.Transparent;
        float bottomWeight = bottom.A * (1 - top.A);
        return new Color(
            ((top.R * top.A) + (bottom.R * bottomWeight)) / alpha,
            ((top.G * top.A) + (bottom.G * bottomWeight)) / alpha,
            ((top.B * top.A) + (bottom.B * bottomWeight)) / alpha,
            alpha);
    }

    private static bool FadeFinished(Ripple ripple, TimeSpan now)
    {
        TimeSpan fadeAt = ripple.ReleasedAt - ripple.StartedAt < RippleRadiusMotion.Duration
            ? ripple.StartedAt + RippleRadiusMotion.Duration
            : ripple.ReleasedAt;
        return now - fadeAt >= TimeSpan.FromMilliseconds(150); // Source: RippleAnimation.kt, FadeOutDuration.
    }

    private static float RippleAlpha(Ripple ripple, TimeSpan now)
    {
        if (ripple.Clock.ReducesMotion && !ripple.Released)
            return 1;
        if (!ripple.Released)
            return Math.Clamp((float)((now - ripple.StartedAt).TotalMilliseconds / 75), 0, 1);
        if (ripple.ReleasedAt - ripple.StartedAt < RippleRadiusMotion.Duration)
        {
            TimeSpan fadeAt = ripple.StartedAt + RippleRadiusMotion.Duration;
            return now <= fadeAt ? 1 : Math.Clamp(1 - (float)((now - fadeAt).TotalMilliseconds / 150), 0, 1);
        }

        return Math.Clamp(1 - (float)((now - ripple.ReleasedAt).TotalMilliseconds / 150), 0, 1); // Source: RippleAnimation.kt, FadeOutDuration.
    }

    private enum LayerState : byte
    {
        None,
        Hover,
        Focus,
    }

    private sealed class Ripple
    {
        public Ripple(Point origin, TimeSpan startedAt, float startRadius, float endRadius, AnimationClock clock)
        {
            Origin = origin;
            StartedAt = startedAt;
            Clock = clock;
            Radius.SnapTo(new System.Numerics.Vector4(startRadius));
            Radius.StartTween(new System.Numerics.Vector4(startRadius), new System.Numerics.Vector4(endRadius), RippleRadiusMotion);
            Center.SnapTo(System.Numerics.Vector4.Zero);
            Center.StartTween(System.Numerics.Vector4.Zero, System.Numerics.Vector4.One, RippleCenterMotion);
        }

        public Point Origin;
        public TimeSpan StartedAt;
        public TimeSpan ReleasedAt;
        public bool Released;
        public AnimationClock Clock = null!;
        public Track Radius;
        public Track Center;

        public void SnapToEnd()
        {
            Radius.SnapTo(Radius.Target);
            Center.SnapTo(System.Numerics.Vector4.One);
        }
    }
}

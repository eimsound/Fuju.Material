// The elevation rules transcribed here are from androidx.compose.material3, Copyright (C) 2021 The Android Open Source
// Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using System.Numerics;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// The shadow of a control drawn as a polygon: the outline Surface.kt hands to <c>graphicsLayer(shadowElevation, shape)</c>,
/// which Fuju's style shadow cannot follow because it casts a rounded rectangle. It is painted below the control's fill,
/// and moves between the elevations of the control's states as Compose's FloatingActionButton.kt and Card.kt move theirs.
/// </summary>
/// <remarks>
/// Each shadow is the polygon, 1 px smaller on every side and moved down, blurred with the same Gaussian Fuju's style
/// shadow uses for the same <see cref="Shadow"/>, so a shaped control casts what a rounded one at the same elevation does.
/// Unlike the style shadow it is not cut out under the control: Android's platform shadow, which Compose's is, is not
/// either, and the control's own fill covers it.
/// </remarks>
internal sealed class MaterialShapeShadow
{
    private static readonly Motion IncomingMotion =
        Motion.Milliseconds(120, MaterialMotion.Legacy); // Source: internal/Elevation.kt, DefaultIncomingSpec.
    private static readonly Motion OutgoingMotion =
        Motion.Milliseconds(150, Easing.CubicBezier(0.40f, 0, 0.60f, 1)); // Source: internal/Elevation.kt, DefaultOutgoingSpec.
    private static readonly Motion HoveredOutgoingMotion =
        Motion.Milliseconds(120, Easing.CubicBezier(0.40f, 0, 0.60f, 1)); // Source: internal/Elevation.kt, HoveredOutgoingSpec.

    private readonly Animated<float> _progress = Animated.Create(1f);
    private readonly PathBuilder _path = new();
    private Effect? _repaint;
    private MaterialShapeElevations _elevations;
    private Elevation _from;
    private Elevation _to;
    private Interaction _last;
    private long _hovered;
    private long _focused;
    private long _pressed;
    private long _clock;

    private enum Interaction
    {
        None,
        Hover,
        Focus,
        Press,
    }

    /// <summary>Creates the shadow at the resting elevation of <paramref name="elevations"/>.</summary>
    public MaterialShapeShadow(MaterialShapeElevations elevations)
    {
        _elevations = elevations;
        _from = _to = elevations.Rest;
    }

    /// <summary>Repaints <paramref name="owner"/> on every frame of a change of elevation, from its <c>OnMount</c>.</summary>
    public void Mount(Node owner) =>
        _repaint ??= Effect.Start(() =>
        {
            _ = _progress.Value;
            owner.InvalidatePaint();
        });

    /// <summary>Stops repainting the owner, from its <c>OnUnmount</c>.</summary>
    public void Unmount()
    {
        _repaint?.Dispose();
        _repaint = null;
    }

    /// <summary>The elevation the shadow is drawn at now, part way through a change of state.</summary>
    public Elevation Current => Lerp(_from, _to, _progress.Value);

    /// <summary>Replaces the elevations, moving at once to the one of the current state.</summary>
    public void SetElevations(MaterialShapeElevations elevations, bool enabled)
    {
        _elevations = elevations;
        Elevation target = enabled ? For(_last) : elevations.Disabled;
        _from = _to = target;
        _progress.SnapTo(1);
    }

    /// <summary>
    /// Moves to the elevation of the control's state. The most recent of hover, focus and press decides, as
    /// <c>interactions.lastOrNull()</c> does; a disabled control snaps to its disabled elevation.
    /// </summary>
    public void Update(bool enabled, bool hovered, bool focused, bool pressed)
    {
        Track(ref _hovered, hovered);
        Track(ref _focused, focused);
        Track(ref _pressed, pressed);
        Interaction to = Latest();
        if (!enabled)
        {
            // Card.kt: "No transition when moving to a disabled state."
            _last = to;
            MoveTo(_elevations.Disabled, null);
            return;
        }

        Interaction from = _last;
        _last = to;
        Elevation target = For(to);
        // Elevation.kt's animateElevation: a new state comes in on its incoming spec; going back to rest goes out on
        // the spec of the state it leaves; with neither it snaps.
        Motion? motion = to != Interaction.None
            ? IncomingMotion
            : from == Interaction.Hover
                ? HoveredOutgoingMotion
                : from != Interaction.None ? OutgoingMotion : null;
        MoveTo(target, motion);
    }

    /// <summary>Paints the shadow of <paramref name="polygon"/> fitted to <paramref name="size"/> at the current elevation.</summary>
    public void Paint(PaintContext context, MaterialPolygon polygon, Size size)
    {
        Elevation elevation = Current;
        if (!elevation.IsVisible || !(size.Width > 2) || !(size.Height > 2))
            return;
        PaintOne(context, polygon, size, elevation.Ambient);
        PaintOne(context, polygon, size, elevation.Directional);
    }

    private void PaintOne(PaintContext context, MaterialPolygon polygon, Size size, in Shadow shadow)
    {
        if (!shadow.IsVisible)
            return;
        // Fuju's Shadow.Blur is three standard deviations (StylePainter.PaintShadow hands BoxShadow two of them), and
        // EffectPass.Blur takes one. The layer reaches as far as the Gaussian does past the moved outline.
        float sigma = MathF.Max(0, shadow.Blur / 3);
        float reach = (3 * sigma) + 1;
        float top = MathF.Min(0, shadow.OffsetY) - reach;
        float bottom = size.Height + MathF.Max(0, shadow.OffsetY) + reach;
        context.PushLayer(new Rect(-reach, top, size.Width + (2 * reach), bottom - top), default,
            EffectPass.Blur(sigma, EffectSource.Content));
        _path.Clear();
        polygon.AddTo(_path, new Rect(1, 1 + shadow.OffsetY, size.Width - 2, size.Height - 2));
        context.FillPath(_path, default, 1, shadow.Color);
        context.PopLayer();
    }

    private void MoveTo(Elevation target, Motion? motion)
    {
        if (target == _to)
            return;
        _from = Current;
        _to = target;
        _progress.SnapTo(0);
        if (motion is { } m)
            _ = _progress.AnimateTo(1, m);
        else
            _progress.SnapTo(1);
    }

    private void Track(ref long stamp, bool active)
    {
        if (!active)
            stamp = 0;
        else if (stamp == 0)
            stamp = ++_clock;
    }

    private Interaction Latest()
    {
        Interaction latest = Interaction.None;
        long stamp = 0;
        if (_hovered > stamp) { latest = Interaction.Hover; stamp = _hovered; }
        if (_focused > stamp) { latest = Interaction.Focus; stamp = _focused; }
        if (_pressed > stamp) latest = Interaction.Press;
        return latest;
    }

    private Elevation For(Interaction interaction) => interaction switch
    {
        Interaction.Press => _elevations.Pressed,
        Interaction.Hover => _elevations.Hovered,
        Interaction.Focus => _elevations.Focused,
        _ => _elevations.Rest,
    };

    // As Fuju's Theme.LerpElevation: offset and blur linearly, colour premultiplied, a missing shadow fading in place.
    private static Elevation Lerp(Elevation a, Elevation b, float t) =>
        t >= 1 || a == b ? b : new(Lerp(a.Ambient, b.Ambient, t), Lerp(a.Directional, b.Directional, t));

    private static Shadow Lerp(Shadow a, Shadow b, float t)
    {
        if (t <= 0)
            return a;
        if (t >= 1 || a == b)
            return b;
        if (!a.IsVisible && !b.IsVisible)
            return default;
        if (!a.IsVisible)
            return new Shadow(b.OffsetY, b.Blur, Lerp(default, b.Color, t));
        if (!b.IsVisible)
            return new Shadow(a.OffsetY, a.Blur, Lerp(a.Color, default, t));
        return new Shadow(a.OffsetY + ((b.OffsetY - a.OffsetY) * t), a.Blur + ((b.Blur - a.Blur) * t), Lerp(a.Color, b.Color, t));
    }

    private static Color Lerp(Color a, Color b, float t)
    {
        var pa = new Vector4(a.R * a.A, a.G * a.A, a.B * a.A, a.A);
        var pb = new Vector4(b.R * b.A, b.G * b.A, b.B * b.A, b.A);
        Vector4 p = Vector4.Lerp(pa, pb, t);
        return p.W > 0 ? new Color(p.X / p.W, p.Y / p.W, p.Z / p.W, p.W) : default;
    }
}

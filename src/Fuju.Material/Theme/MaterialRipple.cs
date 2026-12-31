// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// The shared interaction rendering of Material controls: the hover and focus state layers of the content colour, the
/// clipped press ripple that grows from where the pointer went down, and the focus indicator, drawn over the content of
/// the node it wraps.
/// </summary>
/// <remarks>
/// <para>
/// A control builds it around its content and then treats the returned node as its root, so the style and behaviour
/// belong to the wrapped surface:
/// </para>
/// <example>
/// <code>
/// Node button = new MaterialRipple(MaterialColors.OnPrimary)
///     .Wrap(Stack(Text("Save")).Padding(new Insets(24, 10)))
///     .Background(MaterialColors.Primary)
///     .Foreground(MaterialColors.OnPrimary)
///     .CornerRadius(MaterialCorners.Full)
///     .Clickable(save);
/// </code>
/// </example>
/// <para>
/// <b>What it draws.</b> As Compose's <c>RippleNode.draw</c> does, the content first, then the press ripples, then the
/// state layer, then the focus ring. All three indications are drawn over the content, so an opaque label or icon is
/// tinted by a hover, press or focus layer just as it is in Material. The indication itself takes no input, so
/// buttons and other interactive content inside the ripple remain usable.
/// </para>
/// <para>
/// <b>The ripple.</b> A press starts a <c>RippleAnimation</c>: its origin is the press point and moves to the centre
/// while its radius grows from 30 % of the longer side to half the diagonal plus 10 px over 225 ms on Compose's
/// <c>FastOutSlowInEasing</c>; its alpha fades in over 75 ms and out over 150 ms, both linear. A release or cancellation
/// keeps its full alpha until that 225 ms growth finishes, then fades it out over 150 ms; a tap therefore shows its
/// ripple at full strength while it grows. Each press has its own ripple, so a rapid second press does not cancel the
/// first one's exit, and a press that starts while another is still held ends that one. Both are clipped to the live
/// shape: its rounded rectangle, or its polygon (<see cref="Polygon"/>). An unbounded ripple (<see cref="Bounded"/>,
/// <see cref="Radius"/>) starts at the centre instead and is not clipped. The ripple and the state layer take their
/// hue from the content colour and their alpha from the state alone, as Compose's <c>color.copy(alpha = alpha)</c> does.
/// </para>
/// <para>
/// <b>The state layer and focus ring.</b> The state layer is the resolved content role at its animated alpha
/// (<see cref="MaterialStateLayer"/>), composited over the pixels underneath rather than pre-blended. As in Compose, the
/// most recent of hover and focus wins, and one layer shows at a time: hover enters and leaves over 15 ms linear, focus
/// enters over 45 ms and leaves over 15 ms (both linear), all snapping under reduced motion. The focus indicator is
/// <see cref="DefaultFocusIndicator"/>, Compose's 0.10 focus layer unless an application opts into the inset ring. The inset ring grows its width
/// and inset from zero on the standard fast spatial spring and shrinks to zero on the standard fast effects spring. Focus
/// is the source's keyboard focus (<see cref="Node.IsFocusVisible"/>), as Fuju's focus visuals are.
/// </para>
/// <para>
/// <b>Input.</b> In its default form the wrapper is the clickable and focusable root: a primary press anywhere on it
/// starts a ripple and the end of its pressed state ends the ripple, including a release outside the surface, a
/// cancelled press and a focus loss while a key is held. <c>Space</c> and <c>Enter</c> held while it has focus start one
/// from the centre, as the built-in buttons do; set <see cref="KeyboardRipple"/> to <see langword="false"/> for a
/// control those keys do not activate, such as a text field. With <see cref="Wrap(Node, Node)"/> the control's own root
/// is the clickable and focusable node, and the control calls <see cref="Press"/>, <see cref="Release"/> and
/// <see cref="Cancel"/> from its own press handling.
/// </para>
/// <para>
/// <b>Shape.</b> The ripple and state layer are clipped to the corner radii given to the constructor, so a control
/// passes the same radius it gives its style: <see cref="MaterialCorners.Full"/> for a filled button, a
/// <see cref="MaterialCorners"/> size, or <see cref="WithCorners"/> when the shape rounds some corners only. The wrapper
/// takes the content's size; padding belongs on the content, not on the wrapper, so that the ripple covers the whole
/// component. <see cref="Shape"/> makes the clipping follow a shape that moves.
/// </para>
/// </remarks>
public sealed class MaterialRipple
{
    private Func<CornerRadii>? _shape;
    private readonly float? _radius;
    // The ripple material3 1.5.0 draws is the material3-ripple artifact's (androidx.compose.material3.ripple, 1.5.0), not
    // material-ripple's: "material3-ripple" below names its files, and "Ripple.kt" alone is material3's own.
    // Source: material3-ripple, ripple/RippleAnimation.kt: 225 ms for the radius with Compose's FastOutSlowInEasing, 75 ms
    // fade in and 150 ms fade out, both linear, a start radius of 30 % of the longer side, and 10 dp beyond half the
    // diagonal for a bounded ripple.
    // Ours: the animations take Fuju's clock, so they snap where the system asks for reduced motion.
    private static readonly Motion RadiusMotion = Motion.Milliseconds(225, MaterialMotion.Legacy); // Source: material3-ripple, ripple/RippleAnimation.kt, RadiusDuration and FastOutSlowInEasing.
    private static readonly Motion CenterMotion = Motion.Milliseconds(225, Easing.Linear); // Source: material3-ripple, ripple/RippleAnimation.kt, RadiusDuration.
    private static readonly Motion FadeInMotion = Motion.Milliseconds(75, Easing.Linear); // Source: material3-ripple, ripple/RippleAnimation.kt, FadeInDuration.
    private static readonly Motion FadeOutMotion = Motion.Milliseconds(150, Easing.Linear); // Source: material3-ripple, ripple/RippleAnimation.kt, FadeOutDuration.

    // Source: material3-ripple, ripple/Ripple.kt: incomingStateLayerAnimationSpecFor and
    // outgoingStateLayerAnimationSpecFor. A hover enters and leaves over the default 15 ms; a focus enters over 45 ms
    // and leaves over the default 15 ms; both linear.
    private static readonly Motion HoverStateMotion = Motion.Milliseconds(15, Easing.Linear); // Source: material3-ripple, ripple/Ripple.kt, DefaultTweenSpec.
    private static readonly Motion FocusStateInMotion = Motion.Milliseconds(45, Easing.Linear); // Source: material3-ripple, ripple/Ripple.kt, incomingStateLayerAnimationSpecFor(FocusInteraction.Focus).
    private static readonly Motion StateOutMotion = Motion.Milliseconds(15, Easing.Linear); // Source: material3-ripple, ripple/Ripple.kt, DefaultTweenSpec.

    // Source: Ripple.kt, DelegatingThemeAwareRippleNode: the inset ring uses the theme's fast spatial spec to focus
    // and fast effects spec to unfocus.
    private static readonly ThemeToken<Spring> FocusRingIn = MaterialMotionTokens.SpatialFast;
    private static readonly ThemeToken<Spring> FocusRingOut = MaterialMotionTokens.EffectsFast;

    // Source: material3-ripple, ripple/RippleAnimation.kt, BoundedRippleExtraRadius and getRippleStartRadius.
    /// <summary>How much further than half the diagonal a bounded ripple grows, in logical pixels.</summary>
    public const float BoundedExtraRadius = 10;
    /// <summary>The radius a press starts at, as a fraction of the pressed surface's largest dimension.</summary>
    public const float StartRadiusRatio = 0.3f;

    // Source: androidx.compose.material3 1.5.0, material3/src/commonMain/.../Ripple.kt,
    // RippleDefaults.InsetFocusRingThemeConfiguration: outer stroke at 0 dp, 2 dp wide; inner stroke at 1 dp, 3 dp wide;
    // outer colour colorScheme.secondary, inner colour colorScheme.onSecondary (DelegatingThemeAwareRippleNode).
    // material3-ripple's RippleNode.drawStateLayers scales both the inset and the width of each stroke by the focus
    // interpolation.
    private const float FocusOuterInset = 0;
    private const float FocusOuterWidth = 2;
    private const float FocusInnerInset = 1;
    private const float FocusInnerWidth = 3;

    private readonly ColorToken _color;
    private readonly MetricToken _cornerRadius;
    private readonly CornerRadii _fixedCorners;
    private readonly bool _fixedCornerRadii;
    private readonly MaterialRippleOverlay _fill;
    private readonly MaterialRippleOverlay _feedback;
    private readonly CanvasNode _fillCanvas;
    private readonly CanvasNode _feedbackCanvas;
    private readonly Animated<float> _stateAlpha;
    private readonly Animated<float> _focusRing;
    private readonly List<PressState> _ripples = [];

    private Node? _control;
    private Node? _source;
    private bool _managesPress;
    private bool _pressShown;
    private bool _keyboardPress;
    private Point _pointerOrigin;
    private bool _hasPointerOrigin;
    private LayerState _state;
    private bool _hover;
    private bool _focus;
    private bool _focusShown;
    private bool _activeDescendant;
    private bool _open;

    /// <summary>Creates a ripple in the content colour, clipped to the full (pill or circle) shape.</summary>
    /// <param name="color">The component's content colour, such as <see cref="MaterialColors.OnPrimary"/>.</param>
    /// <exception cref="ArgumentException"><paramref name="color"/> is not a defined token.</exception>
    public MaterialRipple(ColorToken color)
        : this(color, MaterialCorners.Full)
    {
    }

    /// <summary>Creates a ripple in the content colour, clipped to a corner radius token.</summary>
    /// <param name="color">The component's content colour, such as <see cref="MaterialColors.OnPrimary"/>.</param>
    /// <param name="cornerRadius">The same corner radius the control's style uses, such as <see cref="MaterialCorners.Small"/>.</param>
    /// <exception cref="ArgumentException"><paramref name="color"/> or <paramref name="cornerRadius"/> is not defined.</exception>
    public MaterialRipple(ColorToken color, MetricToken cornerRadius)
        : this(color, cornerRadius, default, fixedCornerRadii: false)
    {
    }

    private MaterialRipple(ColorToken color, MetricToken cornerRadius, CornerRadii fixedCorners, bool fixedCornerRadii)
    {
        if (!color.IsDefined)
            throw new ArgumentException("The colour must be a defined token.", nameof(color));
        if (!cornerRadius.IsDefined)
            throw new ArgumentException("The corner radius must be a defined token.", nameof(cornerRadius));
        _color = color;
        _cornerRadius = cornerRadius;
        _fixedCorners = fixedCorners;
        _fixedCornerRadii = fixedCornerRadii;
        _fillCanvas = new CanvasNode(PaintFill);
        _feedbackCanvas = new CanvasNode(PaintFeedback);
        _fill = new MaterialRippleOverlay(_fillCanvas);
        _feedback = new MaterialRippleOverlay(_feedbackCanvas);
        _stateAlpha = Animated.Create(0);
        _focusRing = Animated.Create(0);
    }

    /// <summary>Creates a ripple clipped to corners written out as values, such as a pill that settles into a rounded square.</summary>
    /// <param name="color">The component's content colour.</param>
    /// <param name="cornerRadii">The corners the control's style uses.</param>
    /// <exception cref="ArgumentException"><paramref name="color"/> is not a defined token.</exception>
    public MaterialRipple(ColorToken color, CornerRadii cornerRadii)
        : this(color, MaterialCorners.Full, cornerRadii, fixedCornerRadii: true)
    {
        if (!color.IsDefined)
            throw new ArgumentException("The colour must be a defined token.", nameof(color));
    }

    /// <summary>
    /// Creates a ripple clipped to corners written out as values, for a shape that rounds only some corners, such as the
    /// filled text field's rounded top.
    /// </summary>
    /// <param name="color">The component's content colour.</param>
    /// <param name="cornerRadii">The corners the control's style uses.</param>
    /// <exception cref="ArgumentException"><paramref name="color"/> is not a defined token.</exception>
    public static MaterialRipple WithCorners(ColorToken color, CornerRadii cornerRadii)
    {
        if (!color.IsDefined)
            throw new ArgumentException("The colour must be a defined token.", nameof(color));
        return new MaterialRipple(color, MaterialCorners.Full, cornerRadii, fixedCornerRadii: true);
    }

    /// <summary>The fixed content colour the state layer and ripple are drawn in; <see cref="ContentColorSource"/> overrides it.</summary>
    public ColorToken ContentColor => _color;

    /// <summary>
    /// A content colour read when the overlays paint, for a toggle whose content colour changes with its checked
    /// state; <see langword="null"/> keeps <see cref="ContentColor"/>. The overlay tracks what the function reads, so a
    /// control that returns a state-dependent token repaints the indication when that state changes. A function that
    /// returns no token draws the indication in the foreground the surface inherits, as a component whose content colour
    /// is <c>LocalContentColor</c> does.
    /// </summary>
    public Func<ColorToken>? ContentColorSource { get; init; }

    /// <summary>
    /// Whether <c>Space</c> and <c>Enter</c> held on the focused surface start a ripple from its centre in the default
    /// form. The default is <see langword="true"/>; set it to <see langword="false"/> before <see cref="Wrap(Node)"/> for
    /// a control those keys do not activate.
    /// </summary>
    public bool KeyboardRipple { get; init; } = true;

    /// <summary>
    /// How the components built from now on show focus, as LocalRippleThemeConfiguration does for a Compose tree: the
    /// 0.10 focus state layer by default, RippleDefaults.ThemeConfiguration, or the Expressive inset ring, which
    /// RippleDefaults.InsetFocusRingThemeConfiguration opts into. A switch draws its ring around its track and its focus
    /// layer on its thumb, as Switch.kt does.
    /// </summary>
    public static MaterialFocusIndicator DefaultFocusIndicator { get; set; } = MaterialFocusIndicator.Opacity;

    /// <summary>How focus is shown: <see cref="DefaultFocusIndicator"/> when the ripple was made, unless set.</summary>
    public MaterialFocusIndicator FocusIndicator { get; init; } = DefaultFocusIndicator;

    /// <summary>
    /// Whether the indication is kept inside the surface, as <c>ripple(bounded = true)</c> is: the default. An unbounded
    /// one, <c>ripple(bounded = false)</c>, is what a checkbox, a radio button and a switch's thumb use: its press starts
    /// at the surface's centre wherever the pointer went down, it grows to <see cref="Radius"/> (or to half the surface's
    /// diagonal, with no extra), and neither it nor the state layer, a circle of that radius about the centre, is clipped,
    /// so both may be drawn past the surface's bounds.
    /// </summary>
    /// <remarks>
    /// A press still starts at 30 % of the surface's longer side, so the surface the ripple wraps is the node Compose
    /// puts the indication on. The focus ring keeps following the ripple's shape; Compose's default for a ripple with a
    /// radius is a rounded rectangle of that corner radius, which a caller gets by giving that radius as the corners.
    /// Set it before <see cref="Wrap(Node)"/> or <see cref="Wrap(Node, Node)"/>.
    /// </remarks>
    public bool Bounded { get; init; } = true;

    /// <summary>
    /// The radius the press ripple grows to and the state layer's circle has, in logical pixels, as the <c>radius</c> of
    /// <c>ripple()</c> is; <see langword="null"/>, the default, is half the surface's diagonal, plus
    /// <see cref="BoundedExtraRadius"/> when <see cref="Bounded"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative or not a number.</exception>
    public float? Radius
    {
        get => _radius;
        init
        {
            if (value is { } radius && !(radius >= 0))
                throw new ArgumentOutOfRangeException(nameof(value), "The radius must not be negative.");
            _radius = value;
        }
    }

    /// <summary>
    /// Whether the state layer shows the source's hover. A ripple given only a focusable's interactions, as ScrollField's
    /// <c>indication(interactionSource, ripple(focusRingShape))</c> is, sees no hover.
    /// </summary>
    internal bool FollowsHover { get; init; } = true;

    /// <summary>Whether the state layer and the focus ring show the source's focus.</summary>
    internal bool FollowsFocus { get; init; } = true;

    /// <summary>
    /// The largest side of the node the reference attaches an unbounded ripple to, which the press's first radius is
    /// taken from; zero takes the drawn surface's.
    /// </summary>
    // Source: material3-ripple, ripple/RippleAnimation.kt, getRippleStartRadius.
    internal float UnboundedExtent { get; init; }

    /// <summary>The focus ring's shape where it differs from the state layer's, as <c>ripple(focusRingShape)</c> gives it.</summary>
    internal Func<CornerRadii>? FocusRingShape { get; init; }

    /// <summary>
    /// A shape read when the overlays paint, for a component whose corners move: the ripple, state layer, disabled fill
    /// and focus ring are clipped to the current corners rather than to one fixed shape. The values are physical, as a
    /// <see cref="Node.CornerRadii"/> is. <see langword="null"/> keeps the shape given to the constructor.
    /// </summary>
    /// <remarks>
    /// The overlays track what the function reads while they paint, so a control that returns an animated value
    /// repaints its indication as the animation runs. Set it before <see cref="Wrap(Node)"/> or
    /// <see cref="Wrap(Node, Node)"/>.
    /// </remarks>
    public Func<CornerRadii>? Shape { get => _shape; init => _shape = value; }

    /// <summary>
    /// A polygon read when the overlays paint, for a component drawn as one of the Material shapes: the state layer fills the
    /// shape exactly and the focus ring follows its outline.
    /// </summary>
    /// <remarks>
    /// The press ripple and the focus ring are clipped to the polygon, and the disabled fill is drawn as it, so nothing of the
    /// indication shows in the corners of the box the shape does not cover.
    /// </remarks>
    public Func<MaterialPolygon?>? Polygon { get; init; }

    /// <summary>
    /// The role a disabled contained component's fill is drawn in, such as <see cref="MaterialColors.OnSurface"/>, or no
    /// token for a component with no disabled fill (an outlined or text button). The fill is drawn under the content by
    /// its own overlay in the theme in effect at the node, so a theme change or a theme's override of the role carries
    /// through.
    /// </summary>
    public ColorToken DisabledFill { get; init; }

    /// <summary>
    /// The opacity of <see cref="DisabledFill"/>: 0.10 for a filled or elevated button and 0.12 for a filled tonal one,
    /// the contained components' disabled container opacities. Read only when <see cref="DisabledFill"/> is defined.
    /// </summary>
    public float DisabledFillOpacity { get; init; }

    /// <summary>
    /// Whether the disabled fill is drawn now, for a component whose disabled container depends on a state that can
    /// change after it is built, such as a chip's selection; <see langword="null"/> always draws it.
    /// </summary>
    internal Func<bool>? DisabledFillShown { get; init; }

    /// <summary>
    /// Wraps a control's content in the interaction surface and returns that surface: apply the control's style,
    /// behaviour, accessibility and modifiers to the returned node. The result takes the content's size; put the
    /// control's padding on the content.
    /// </summary>
    /// <param name="content">The control's content, such as a row of a label and an icon. It becomes the surface's only content child.</param>
    /// <exception cref="ArgumentNullException"><paramref name="content"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">This ripple already wraps another control.</exception>
    public Node Wrap(Node content) => WrapCore(content, null);

    /// <summary>
    /// Wraps a control's content and shows the interaction state of a node outside it: the control's root, which is
    /// clickable and focusable and may be larger than the drawn surface (a Material button's 48-pixel target around its
    /// 40-pixel visual). No pointer or key handlers are attached; the caller drives the ripple with <see cref="Press"/>
    /// and <see cref="Release"/> or <see cref="Cancel"/> from its own press handling, so a release outside the surface
    /// and a cancelled press end it too. The state layer and focus ring still follow the source.
    /// </summary>
    /// <param name="content">The control's content. It becomes the surface's only content child.</param>
    /// <param name="interactionSource">The node whose hover, press and focus the indication follows.</param>
    /// <returns>The drawn surface, which takes the content's size; add it to the control's root.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="content"/> or <paramref name="interactionSource"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">This ripple already wraps another control.</exception>
    public Node Wrap(Node content, Node interactionSource)
    {
        ArgumentNullException.ThrowIfNull(interactionSource);
        return WrapCore(content, interactionSource);
    }

    /// <summary>
    /// Wraps a row's content and shows every state of the node that takes the row's clicks, its presses included: a row of
    /// the core's lists, whose presses are the core's own.
    /// </summary>
    internal Node WrapRow(Node content, Node row) => WrapCore(content, row, followsPress: true);

    private Node WrapCore(Node content, Node? interactionSource, bool followsPress = false)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (_control is not null)
            throw new InvalidOperationException("A MaterialRipple wraps one control; create another for a second one.");
        var surface = new MaterialRippleSurface(content, _fill, _feedback, OnSourceInteractionChanged)
        {
            HitPolygon = Polygon,
        };
        _control = surface;
        _source = interactionSource ?? surface;
        _managesPress = interactionSource is null || followsPress;
        _feedbackCanvas.InteractionStateFrom(_source);
        _source.AddInteractionFollower(surface);
        if (_managesPress)
        {
            _source.OnPointerPressed(OnPointerPressed);
            surface.OnKeyDown(OnKeyDown);
            surface.OnKeyUp(OnKeyUp);
        }

        _hover = FollowsHover && _source.IsHovered;
        _focus = FollowsFocus && _source.IsFocusVisible;
        _state = SelectState(_hover, _focus);
        _stateAlpha.SnapTo(StateTarget(_state));
        _focusShown = _focus && FocusIndicator == MaterialFocusIndicator.InsetRing;
        _focusRing.SnapTo(_focusShown ? 1 : 0);
        return surface;
    }

    /// <summary>
    /// Starts a press ripple at a point in the surface's coordinates, for a control that drives this ripple itself (see
    /// <see cref="Wrap(Node, Node)"/>). Ignored before the surface is wrapped.
    /// </summary>
    /// <param name="position">
    /// The press point, relative to the drawn surface; it is kept inside the surface's bounds. An unbounded ripple
    /// (<see cref="Bounded"/>) starts at the centre whatever the point.
    /// </param>
    /// <remarks>A press that is still held when another starts is ended first, as a release ends it.</remarks>
    public void Press(Point position)
    {
        if (_control is not null)
            Begin(position);
    }

    /// <summary>Ends a press started with <see cref="Press"/>, fading the ripple out as a release does.</summary>
    public void Release() => EndLast();

    /// <summary>Ends a press started with <see cref="Press"/> because it was cancelled, fading the ripple out.</summary>
    public void Cancel() => EndLast();

    private void OnPointerPressed(PointerEventArgs e)
    {
        if (e.Handled || e.Button != PointerButton.Primary)
            return;
        _pointerOrigin = e.Position;
        _hasPointerOrigin = true;
    }

    // Source: Clickable.kt, AbstractClickableNode.onKeyEvent: a key press is a PressInteraction.Press at the node's
    // centre, and a repeat starts none.
    // Ours: which keys press is Fuju's clickable behaviour (Space, and Enter, without Control, Alt or Meta), since the
    // ripple shows the pressed state that behaviour sets; Compose's isEnter also takes NumPadEnter and DirectionCenter
    // and reads no modifier.
    private void OnKeyDown(KeyEventArgs e)
    {
        if (e.Handled || e.IsRepeat || e.Target != _control)
            return;
        if ((e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0)
            return;
        if (e.Key == Key.Space || e.Key == Key.Enter)
            _keyboardPress = true;
    }

    private void OnKeyUp(KeyEventArgs e)
    {
        if (e.Target == _control && (e.Key == Key.Space || e.Key == Key.Enter))
            _keyboardPress = false;
    }

    /// <summary>
    /// Repaints the state layer, the ripple and the disabled fill: for a control whose shape moves without a tracked
    /// read, so that <see cref="Shape"/> is applied again on the shape's next frame.
    /// </summary>
    public void InvalidateOverlays()
    {
        // The canvases are what paint: invalidating the layouts around them repaints nothing of theirs.
        _fillCanvas.InvalidatePaint();
        _feedbackCanvas.InvalidatePaint();
    }

    /// <summary>
    /// Runs whenever the interaction state of what this ripple follows changes, after the ripple has taken the change
    /// itself: for a control whose own shapes answer the state, such as a pill that squares its corners while pressed.
    /// </summary>
    public Action? InteractionChanged { get; set; }

    // Ours: an editable combo box keeps the editor focused while the user navigates its list.
    // Its active descendant takes the same indication as an item that owns keyboard focus.
    internal void FollowActiveDescendant(Func<bool> active) =>
        Binding<bool>.Start(this, active, static (target, value) =>
        {
            var ripple = (MaterialRipple)target;
            if (ripple._activeDescendant == value)
                return;
            ripple._activeDescendant = value;
            ripple.OnSourceInteractionChanged();
        });

    // Ours: MenuWithCascadingMenusSample leaves the item of an open submenu unmarked once the pointer is in the submenu,
    // and no token names that state. The item keeps its hover state layer, as the core's menus keep an item's hover look.
    internal void FollowOpen(Func<bool> open) =>
        Binding<bool>.Start(this, open, static (target, value) =>
        {
            var ripple = (MaterialRipple)target;
            if (ripple._open == value)
                return;
            ripple._open = value;
            ripple.OnSourceInteractionChanged();
        });

    private void OnSourceInteractionChanged()
    {
        if (_source is not { } source)
            return;
        bool enabled = IsEffectivelyEnabled(source);
        if (_managesPress)
            UpdatePress(enabled && source.IsPressed);
        InteractionChanged?.Invoke();
        bool focus = enabled && FollowsFocus && (source.IsFocusVisible || _activeDescendant);
        UpdateLayers(enabled && ((FollowsHover && source.IsHovered) || _open), focus);
        UpdateFocusRing(focus);
    }

    /// <summary>Starts the press ripple when the control is pressed and fades the last one out when it is released.</summary>
    private void UpdatePress(bool pressed)
    {
        if (pressed == _pressShown)
            return;
        _pressShown = pressed;
        if (!pressed)
        {
            _keyboardPress = false;
            _hasPointerOrigin = false;
            EndLast();
            return;
        }

        bool keyboard = _keyboardPress;
        _keyboardPress = false;
        if (keyboard)
            _hasPointerOrigin = false;
        if (!keyboard || KeyboardRipple)
            Begin(!keyboard && _hasPointerOrigin ? _pointerOrigin : Center());
        _hasPointerOrigin = false;
    }

    /// <summary>Moves the hover and focus state layer to the state the control is in.</summary>
    private void UpdateLayers(bool hover, bool focus)
    {
        LayerState next = SelectState(hover, focus);
        if (next == _state)
            return;
        _state = next;
        Motion motion = next == LayerState.None
            ? StateOutMotion
            : next == LayerState.Focus
                ? FocusStateInMotion
                : HoverStateMotion;
        _stateAlpha.AnimateTo(StateTarget(next), motion);
    }

    /// <summary>Shows the inset focus ring while the control has focus, or hides it when the ring is not in use.</summary>
    // Source: material3-ripple, ripple/Ripple.kt, RippleNode.onAttach: the ring's interpolation goes to 1 on the focusing
    // spec when focus arrives and to 0 on the unfocusing spec when it leaves, and snaps to 0 under the opacity form.
    // Ours: the ring follows focus whatever the state layer shows. RippleNode starts the ring's animation only inside
    // "currentInteraction != newInteraction", so a focus that leaves while a later hover is still the shown interaction
    // leaves the ring drawn on a component that has no focus; that is not reproduced.
    private void UpdateFocusRing(bool focus)
    {
        if (FocusIndicator == MaterialFocusIndicator.InsetRing)
        {
            if (focus == _focusShown)
                return;
            _focusShown = focus;
            _focusRing.AnimateTo(focus ? 1 : 0, (focus ? FocusRingIn : FocusRingOut).At(_control ?? _fillCanvas));
            return;
        }

        if (_focusRing.Value != 0)
            _focusRing.SnapTo(0);
    }

    private Point Center() => _control is { } control
        ? new Point(control.Bounds.Width / 2, control.Bounds.Height / 2)
        : default;

    private LayerState SelectState(bool hover, bool focus)
    {
        bool hoverChanged = hover != _hover;
        bool focusChanged = focus != _focus;
        _hover = hover;
        _focus = focus;
        if (hover && focus)
        {
            if (hoverChanged && !focusChanged)
                return LayerState.Hover;
            if (focusChanged && !hoverChanged)
                return LayerState.Focus;
            return _state is LayerState.Hover or LayerState.Focus ? _state : LayerState.Focus;
        }

        if (hover)
            return LayerState.Hover;
        if (focus)
            return LayerState.Focus;
        return LayerState.None;
    }

    private float StateTarget(LayerState state) => state switch
    {
        LayerState.Hover => MaterialStateLayer.Hover,
        LayerState.Focus => FocusIndicator == MaterialFocusIndicator.Opacity ? MaterialStateLayer.Focus : 0,
        _ => 0,
    };

    private void Begin(Point origin)
    {
        if (_control is not { } control)
            return;
        float width = control.Bounds.Width;
        float height = control.Bounds.Height;
        if (!(width > 0) || !(height > 0))
            return;

        for (int i = _ripples.Count - 1; i >= 0; i--)
        {
            PressState old = _ripples[i];
            if (!old.Alpha.IsRunning && old.Alpha.Value <= 0 && !old.RadiusPercent.IsRunning)
                _ripples.RemoveAt(i);
        }

        // Source: material3-ripple, ripple/CommonRipple.kt, CommonRippleNode.addRipple: "Finish existing ripples", so a
        // press that starts while another is held leaves one ripple at full strength, not two.
        for (int i = 0; i < _ripples.Count; i++)
        {
            if (!_ripples[i].Released)
                End(_ripples[i]);
        }

        // Source: material3-ripple, ripple/CommonRipple.kt, addRipple: the origin is the press position for a bounded
        // ripple and null, which RippleAnimation.draw reads as the centre, for an unbounded one.
        // Ours: a bounded origin is kept inside the surface, where Compose takes a press in a touch target's margin as
        // it is; the ripple is clipped to the surface either way.
        var press = new PressState(
            Bounded
                ? new Point(Math.Clamp(origin.X, 0, width), Math.Clamp(origin.Y, 0, height))
                : new Point(width / 2, height / 2),
            control.WindowHost?.Clock);
        press.RadiusPercent.AnimateTo(1, RadiusMotion);
        press.Center.AnimateTo(1, CenterMotion);
        press.Alpha.AnimateTo(1, FadeInMotion);
        // Ours: start on the same frame as the radius, including after a long idle spell.
        press.RadiusPercent.Clock?.Add(press);
        _ripples.Add(press);
        // Source: material3-ripple, ripple/CommonRipple.kt, addRipple ends with invalidateDraw(): the new ripple is drawn
        // whether or not the source's state changed with the press, as it does not when a control calls Press alone.
        _feedbackCanvas.InvalidatePaint();
    }

    private void EndLast()
    {
        for (int i = _ripples.Count - 1; i >= 0; i--)
        {
            PressState press = _ripples[i];
            if (press.Released)
                continue;
            End(press);
            return;
        }
    }

    private static void End(PressState press)
    {
        press.Released = true;
        TimeSpan elapsed = press.RadiusPercent.Clock is { } clock
            ? clock.Now - (press.StartedAt ?? clock.Now) : RadiusMotion.Duration;

        // RippleAnimation.finish() lets fadeIn() (alpha, radius and centre) run to its end before fadeOut(): a tap keeps
        // its full alpha while the radius finishes growing, then fades over FadeOutDuration. If the press ended before
        // the fade-in had finished, its draw path shows alpha 1 immediately.
        TimeSpan remaining = RadiusMotion.Duration - elapsed;
        if (remaining > TimeSpan.Zero)
        {
            press.Alpha.SnapTo(1);
            TimeSpan total = remaining + FadeOutMotion.Duration;
            var frames = new Keyframes<float>(total);
            frames.At((float)(remaining.TotalMilliseconds / total.TotalMilliseconds), 1f, Easing.Linear);
            frames.At(1f, 0f, Easing.Linear);
            press.Alpha.Play(frames);
        }
        else
        {
            press.Alpha.AnimateTo(0, FadeOutMotion);
        }
    }

    private void PaintFill(CanvasContext canvas)
    {
        if (_control is not { } || !canvas.IsDisabled)
            return;
        Size size = canvas.Size;
        if (!(size.Width > 0) || !(size.Height > 0))
            return;
        if (!DisabledFill.IsDefined || !(DisabledFillOpacity > 0) || DisabledFillShown?.Invoke() == false)
            return;
        var bounds = new Rect(0, 0, size.Width, size.Height);
        Color fill = MaterialStateLayer.Over(canvas.Resolve(DisabledFill), DisabledFillOpacity);
        if (Polygon?.Invoke() is { } polygon)
        {
            PathBuilder path = canvas.NewPath();
            polygon.AddTo(path, bounds);
            canvas.FillPath(path, fill);
            return;
        }

        canvas.FillRoundedRect(bounds, ResolveRadii(canvas, size), fill);
    }

    private void PaintFeedback(CanvasContext canvas)
    {
        if (_control is not { } || canvas.IsDisabled)
            return;
        Size size = canvas.Size;
        if (!(size.Width > 0) || !(size.Height > 0))
            return;

        var bounds = new Rect(0, 0, size.Width, size.Height);
        CornerRadii radii = ResolveRadii(canvas, size);
        MaterialPolygon? polygon = Polygon?.Invoke();
        ColorToken role = ContentColorSource is { } source ? source() : _color;
        Color color = role.IsDefined ? canvas.Resolve(role) : canvas.Foreground;
        float target = TargetRadius(size);
        if (_ripples.Count > 0)
        {
            // Source: material3-ripple, ripple/RippleAnimation.kt, draw: a bounded ripple is clipped, an unbounded one is
            // not. A path clip is a layer of its own, so a shaped surface opens one only while it has ripples to clip.
            if (Bounded)
                PushShapeClip(canvas, bounds, radii, polygon);
            for (int i = 0; i < _ripples.Count; i++)
                DrawRipple(canvas, color, size, target, _ripples[i]);
            if (Bounded)
                canvas.PopClip();
        }

        DrawStateLayer(canvas, bounds, radii, color, size, target, polygon);
        float focus = _focusRing.Value;
        if (focus > 0)
        {
            CornerRadii ring = FocusRingShape is { } ringShape ? Clamp(ringShape(), size) : radii;
            PushShapeClip(canvas, bounds, ring, polygon);
            DrawFocusRing(canvas, bounds, ring, focus, polygon);
            canvas.PopClip();
        }
    }

    private static void PushShapeClip(CanvasContext canvas, Rect bounds, CornerRadii radii, MaterialPolygon? polygon)
    {
        if (polygon is null)
        {
            canvas.PushClip(bounds, radii);
            return;
        }

        PathBuilder path = canvas.NewPath();
        polygon.AddTo(path, bounds);
        canvas.PushClip(path);
    }

    private void DrawRipple(CanvasContext canvas, Color color, Size size, float target, PressState press)
    {
        float alpha = press.Alpha.Value;
        // Source: material3-ripple, ripple/RippleAnimation.kt, draw and getRippleStartRadius: the radius grows from 30 %
        // of the largest dimension of the node the indication is on to the target radius on the animated percentage, so
        // a press starts at a visible size rather than at a point.
        float extent = !Bounded && UnboundedExtent > 0 ? UnboundedExtent : MathF.Max(size.Width, size.Height);
        float start = extent * StartRadiusRatio;
        float radius = start + ((target - start) * Math.Clamp(press.RadiusPercent.Value, 0, 1));
        if (!(alpha > 0) || !(radius > 0))
            return;
        float t = Math.Clamp(press.Center.Value, 0, 1);
        var center = new Point(
            press.Origin.X + ((size.Width / 2) - press.Origin.X) * t,
            press.Origin.Y + ((size.Height / 2) - press.Origin.Y) * t);
        canvas.FillCircle(center, radius, Layer(color, MaterialStateLayer.Pressed * alpha));
    }

    // Source: material3-ripple, ripple/CommonRipple.kt, drawRipples, and ripple/Ripple.kt, RippleNode.drawStateLayers:
    // "config.color().copy(alpha = alpha)". The layer's alpha replaces the content colour's own, so a translucent content
    // colour gives the same layer an opaque one of that hue does.
    private static Color Layer(Color color, float alpha) => color.WithAlpha(Math.Clamp(alpha, 0, 1));

    // Source: material3-ripple, ripple/Ripple.kt, RippleNode.drawStateLayers: a circle of the target radius about the
    // centre, clipped when the ripple is bounded and not otherwise.
    private void DrawStateLayer(CanvasContext canvas, Rect bounds, CornerRadii radii, Color color, Size size, float target,
        MaterialPolygon? polygon)
    {
        float alpha = _stateAlpha.Value;
        if (!(alpha > 0))
            return;
        var center = new Point(size.Width / 2, size.Height / 2);
        if (!Bounded)
        {
            canvas.FillCircle(center, target, Layer(color, alpha));
            return;
        }

        if (polygon is not null && _radius is null)
        {
            // The default radius covers the whole surface, so the clipped circle is the shape itself.
            PathBuilder path = canvas.NewPath();
            polygon.AddTo(path, bounds);
            canvas.FillPath(path, Layer(color, alpha));
            return;
        }

        PushShapeClip(canvas, bounds, radii, polygon);
        canvas.FillCircle(center, target, Layer(color, alpha));
        canvas.PopClip();
    }

    /// <summary>Draws the focus ring inside the clip <see cref="PushShapeClip"/> opened for the same shape.</summary>
    private static void DrawFocusRing(CanvasContext canvas, Rect bounds, CornerRadii radii, float progress,
        MaterialPolygon? polygon)
    {
        Color outer = canvas.Resolve(MaterialColors.Secondary);
        Color inner = canvas.Resolve(MaterialColors.OnSecondary);
        float scale = canvas.Scale > 0 ? canvas.Scale : 1;
        float minDimension = MathF.Min(bounds.Width, bounds.Height);
        float innerInset = RingInset(FocusInnerInset * progress, scale);
        float innerWidth = RingWidth(FocusInnerWidth * progress, innerInset, minDimension, scale);
        float outerInset = RingInset(FocusOuterInset * progress, scale);
        float outerWidth = RingWidth(FocusOuterWidth * progress, outerInset, minDimension, scale);
        if (polygon is not null)
        {
            // A stroke is centred on the outline and the clip keeps its inner half, so each stroke is twice as wide as the
            // band it leaves. Ripple.kt's drawInsetBorder draws the inner band from its inset to its far edge and then the
            // outer band over it; here the inner band also covers its inset, which the outer band (inset 0, wider than
            // the inner inset) paints over, so the two agree wherever the outer colour is opaque, as Secondary is.
            PathBuilder path = canvas.NewPath();
            polygon.AddTo(path, bounds);
            if (inner.A > 0 && innerInset + innerWidth > 0)
                canvas.StrokePath(path, inner, (innerInset + innerWidth) * 2);
            if (outer.A > 0 && outerInset + outerWidth > 0)
                canvas.StrokePath(path, outer, (outerInset + outerWidth) * 2);
            return;
        }

        DrawRing(canvas, bounds, radii, innerInset, innerWidth, inner);
        DrawRing(canvas, bounds, radii, outerInset, outerWidth, outer);
    }

    // Source: material3-ripple, ripple/Border.kt, BorderLogic.strokeInsetPx and strokeWidthPx: the inset and the width are
    // each rounded up to whole device pixels, and the width is no more than half of what the inset leaves, rounded up. The
    // ring therefore moves in whole pixels while its spring runs, and is a pixel wide from its first frame.
    private static float RingInset(float inset, float scale) => MathF.Ceiling(inset * scale) / scale;

    private static float RingWidth(float width, float inset, float minDimension, float scale) =>
        MathF.Max(0, MathF.Min(
            MathF.Ceiling(width * scale),
            MathF.Ceiling(((minDimension - (inset * 2)) * scale) / 2))) / scale;

    private static void DrawRing(CanvasContext canvas, Rect bounds, CornerRadii radii, float inset, float width, Color color)
    {
        if (!(color.A > 0) || !(width > 0))
            return;
        float w = bounds.Width - (inset * 2);
        float h = bounds.Height - (inset * 2);
        if (!(w > 0) || !(h > 0))
            return;
        var ringBounds = new Rect(bounds.X + inset, bounds.Y + inset, w, h);
        canvas.DrawRect(ringBounds, Color.Transparent, color, width, Deflate(radii, inset, new Size(w, h)));
    }

    private CornerRadii ResolveRadii(CanvasContext canvas, Size size)
    {
        CornerRadii radii = Shape is { } shape
            ? shape()
            : _fixedCornerRadii ? _fixedCorners : new CornerRadii(canvas.Resolve(_cornerRadius));
        return Clamp(radii, size);
    }

    private static bool IsEffectivelyEnabled(Node node)
    {
        for (Node? n = node; n is not null; n = n.Parent)
        {
            if (!n.IsEnabled)
                return false;
        }

        return true;
    }

    // Source: material3-ripple, ripple/Ripple.kt, RippleNode.updateTargetRadius, and ripple/RippleAnimation.kt,
    // getRippleEndRadius: the given radius, or half the diagonal, with the extra 10 dp only when bounded.
    private float TargetRadius(Size size) =>
        _radius ?? ((MathF.Sqrt((size.Width * size.Width) + (size.Height * size.Height)) / 2) + (Bounded ? BoundedExtraRadius : 0));

    private static CornerRadii Deflate(CornerRadii radii, float amount, Size size) =>
        Clamp(
            new CornerRadii(
                MathF.Max(0, radii.TopLeft - amount),
                MathF.Max(0, radii.TopRight - amount),
                MathF.Max(0, radii.BottomRight - amount),
                MathF.Max(0, radii.BottomLeft - amount)),
            size);

    private static CornerRadii Clamp(CornerRadii radii, Size size)
    {
        float limit = MathF.Min(size.Width, size.Height) / 2;
        return new CornerRadii(
            Math.Clamp(radii.TopLeft, 0, limit),
            Math.Clamp(radii.TopRight, 0, limit),
            Math.Clamp(radii.BottomRight, 0, limit),
            Math.Clamp(radii.BottomLeft, 0, limit));
    }

    private enum LayerState : byte
    {
        None,
        Hover,
        Focus,
    }

    private sealed class PressState(Point origin, AnimationClock? clock) : IAnimator
    {
        public readonly Animated<float> Alpha = Animated.Create(0, clock);
        public readonly Animated<float> RadiusPercent = Animated.Create(0, clock);
        public readonly Animated<float> Center = Animated.Create(0, clock);
        public Point Origin = origin;
        public TimeSpan? StartedAt;
        public bool Released;

        bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
        {
            StartedAt = now;
            return false;
        }
    }

    /// <summary>
    /// Lays the content out at its own size, the disabled fill under it and the interaction feedback over it, both
    /// exactly the content's size and transparent to the pointer.
    /// </summary>
    /// <summary>
    /// One of a ripple's drawing layers: it paints its canvas over the content and never takes pointer or key input, so a
    /// control whose content has its own interactive children keeps them reachable — Compose's indication is a drawing
    /// modifier for the same reason. Fuju tests children before a node's own area, so both the children and the area are
    /// excluded here.
    /// </summary>
    private sealed class MaterialRippleOverlay : Layout
    {
        private readonly Node _layer;

        public MaterialRippleOverlay(Node layer)
        {
            _layer = layer;
            AddChild(layer);
        }

        protected override Node? HitTestChildren(float x, float y) => null;

        protected override bool HitsContent(float x, float y) => false;

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size size = constraints.Constrain(constraints.Min);
            for (int i = 0; i < children.Count; i++)
            {
                children[i].Measure(new Constraints(size.Width, size.Width, size.Height, size.Height));
                children[i].Place(0, 0);
            }

            return size;
        }
    }

    private sealed class MaterialRippleSurface : Layout
    {
        private readonly Node _content;
        private readonly Node _fill;
        private readonly Node _feedback;
        private readonly Action _stateChanged;

        public MaterialRippleSurface(Node content, Node fill, Node feedback, Action stateChanged)
        {
            _content = content;
            _fill = fill;
            _feedback = feedback;
            _stateChanged = stateChanged;
            AddChild(fill);
            AddChild(content);
            AddChild(feedback);
        }

        /// <summary>The polygon the wrapped surface is drawn as: a point past it in the box's corners does not hit it.</summary>
        internal Func<MaterialPolygon?>? HitPolygon { get; init; }

        // Source: Surface clips to its shape before it is made clickable, and a clipped layer takes a pointer only inside its
        // outline (OwnedLayer.isInLayer).
        private bool InPolygon(float x, float y) =>
            HitPolygon?.Invoke() is not { } polygon || polygon.Contains(new Point(x, y), Bounds.Size);

        protected override Node? HitTestChildren(float x, float y) => InPolygon(x, y) ? base.HitTestChildren(x, y) : null;

        protected override bool HitsContent(float x, float y) => InPolygon(x, y);

        protected override void OnStateSourceChanged() => _stateChanged();

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size size = default;
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                if (ReferenceEquals(child.Node, _content))
                    size = child.Measure(constraints);
            }

            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                if (ReferenceEquals(child.Node, _content))
                {
                    child.Place(0, 0);
                }
                else if (ReferenceEquals(child.Node, _fill) || ReferenceEquals(child.Node, _feedback))
                {
                    child.Measure(new Constraints(size.Width, size.Width, size.Height, size.Height));
                    child.Place(0, 0);
                }
            }

            return size;
        }
    }
}

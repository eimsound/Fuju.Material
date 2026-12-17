using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// Creates an anchored, interactive Material rich tooltip. It opens when the pointer rests on its anchor, when the
/// anchor takes the keyboard focus, on a long press by a finger or pen, and when the caller opens it.
/// </summary>
public static class MaterialRichTooltip
{
    // Source: Tooltip.kt, TooltipDefaults.richTooltipMaxWidth (320.dp), TooltipMinWidth (40.dp), TooltipMinHeight (24.dp).
    private const float MaxWidth = 320;
    private const float MinWidth = 40;
    private const float MinHeight = 24;

    /// <summary>Attaches an anchored, nonmodal rich tooltip controlled by <paramref name="state"/>.</summary>
    internal static PopupNode Create(Node anchor, MaterialRichTooltipState state, Func<Node> contentFactory,
        MaterialTooltipAnchorPosition position = MaterialTooltipAnchorPosition.Above,
        float spacing = MaterialLabel.Gap, bool enableUserInput = true)
    {
        ArgumentNullException.ThrowIfNull(anchor); ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(contentFactory);
        if ((uint)position > (uint)MaterialTooltipAnchorPosition.End)
            throw new ArgumentOutOfRangeException(nameof(position));
        if (spacing < 0 || !float.IsFinite(spacing))
            throw new ArgumentOutOfRangeException(nameof(spacing));
        state.Anchor = anchor;
        var placement = new MaterialTooltipPlacement(anchor, position, spacing);
        // Source: Tooltip.kt, TooltipBox.enableUserInput controls holds, hover and keyboard focus.
        RichTooltipHover? hover = enableUserInput ? new RichTooltipHover(anchor, state) : null;
        if (hover is not null)
        {
            anchor.AddInteractionFollower(hover.OwnerObserver);
            // Source: internal/BasicTooltip.kt, handleGestures opens on touch or stylus hold and
            // consumes the release. Ours: Fuju recognises the system hold delay, cancels movement
            // and suppresses the click. Keep this interactive tooltip open without taking focus.
            anchor.OnContextRequested(request =>
            {
                if (request.Handled || request.Source != ContextRequestSource.Hold)
                    return;
                request.Handled = true;
                state.OpenHold();
            });
        }
        Node? surface = null;
        PopupNode popup = null!;
        popup = ShowPopup(() => state.Mounted.Value, () =>
        {
            Node content = contentFactory();
            if (content is RichTooltipLayout { ShowCaret: true } tip)
                tip.Follow(popup, placement);
            surface = new MaterialRichTooltipMotionHost(content, state, placement);
            surface.OnControlKeyDown(e =>
            {
                // Source: BasicTooltip.kt, keyboardBehavior: Escape dismisses a tooltip that is showing.
                if (e.Kind != KeyEventKind.Down || e.Key.Named != NamedKey.Escape)
                {
                    return;
                }
                state.Close();
                e.Handled = true;
            }, first: true);
            // Ours: the popup takes the window's keys while it is open, so that Tab reaches its action as in
            // keyboardBehavior. Until the focus has moved into it the anchor is still the focused control, as in the
            // reference, so the keys that press a control press the anchor.
            Node host = surface;
            void PressAnchor()
            {
                if (host.WindowHost?.FocusedNode is null && anchor.IsFocused)
                {
                    anchor.InvokeClick();
                }
            }
            surface.Shortcut(new KeyChord(Key.Enter, KeyModifiers.None), PressAnchor);
            surface.Shortcut(new KeyChord(Key.Space, KeyModifiers.None), PressAnchor);
            // Source: BasicTooltip.kt, keyboardBehavior: Tab moves from the anchor into a tooltip that has an action.
            // Ours: the reference's tooltip is one more stop in the window's focus order, so Tab leaves it for the
            // control after the anchor; here the popup has the keys, so a Tab past its last control (or a Shift+Tab
            // before its first, or either where it has none) is passed to the window, and dismisses the tooltip.
            void Tab(bool forward)
            {
                WindowHost? popupHost = host.WindowHost;
                if (popupHost is null)
                {
                    return;
                }
                Node? focused = popupHost.FocusedNode;
                Node? edge = EdgeFocusable(host, last: forward);
                bool leaves = edge is null || (forward ? ReferenceEquals(focused, edge) : focused is null || ReferenceEquals(focused, edge));
                if (!leaves)
                {
                    popupHost.MoveFocus(forward);
                    return;
                }
                state.Close();
                if (anchor.IsFocused)
                {
                    anchor.WindowHost?.MoveFocus(forward);
                }
            }
            surface.Shortcut(new KeyChord(Key.Tab, KeyModifiers.None), () => Tab(forward: true));
            surface.Shortcut(new KeyChord(Key.Tab, KeyModifiers.Shift), () => Tab(forward: false));
            return surface;
        }, new PopupOptions
        {
            Anchor = anchor, Direction = placement.First, AlternateDirection = placement.Second,
            Align = PopupAlign.Center, AlternateAlign = PopupAlign.Center, Gap = spacing,
            UseAlternatePlacement = placement.Alternate, Offset = placement.Offset,
            // Ours: the native popup needs space outside the content for its elevation and optional caret.
            Margin = 12, LightDismiss = true, TakesKeyboard = true,
            Opened = host =>
            {
                Node root = host.Root ?? surface!;
                hover?.AttachPopup(root);
                if (state.ExplicitFocusRequested)
                {
                    FocusFirstFocusable(root);
                    state.PopupHadFocus = host.FocusedNode is not null;
                }
            },
            // Native outside dismissal remains immediate and does not restore focus over the outside target.
            Dismissed = () => { hover?.PopupClosed(); state.NativeDismiss(); }
        });
        anchor.AttachFragment(popup);
        return popup;
    }

    /// <summary>Builds one rich tooltip surface. Call from <see cref="Create"/>'s content factory so every opening
    /// gets fresh nodes.</summary>
    internal static Node Surface(Node text, Node? title, Node? action, bool showCaret = false,
        MaterialRichTooltipColors? colors = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        MaterialRichTooltipColors roles = colors ?? MaterialRichTooltipColors.Default;
        // Source: Tooltip.kt, RichTooltip, and RichTooltipTokens: the title in SubheadFont (TitleSmall) and SubheadColor
        // (OnSurfaceVariant), the text in SupportingTextFont (BodyMedium) and SupportingTextColor (OnSurfaceVariant),
        // the action in ActionLabelTextFont (LabelLarge) and ActionLabelTextColor (Primary); the container in
        // ContainerColor (SurfaceContainer), ContainerShape (CornerMedium) and ContainerElevation (Level2) as its shadow.
        // Ours: the reference has no close control, and neither has this: Escape, a press outside and the pointer
        // leaving dismiss it.
        Node? heading = title is null ? null
            : Stack(title).TextStyle(MaterialTypography.TitleSmall).Foreground(roles.Title);
        Node body = Stack(text).TextStyle(MaterialTypography.BodyMedium).Foreground(roles.Content);
        Node? button = action is null ? null
            : Stack(action).TextStyle(MaterialTypography.LabelLarge).Foreground(roles.Action);
        return new RichTooltipLayout(heading, body, button, showCaret, roles.Container)
            .Background(roles.Container).CornerRadius(MaterialCorners.Medium)
            .Elevation(ContainerElevation).Role(SemanticRole.Tooltip).TestId("material-rich-tooltip");
    }

    // Source: Tooltip.kt, RichTooltip: a Surface sized in (TooltipMinWidth, maxWidth, TooltipMinHeight) around a Column
    // padded RichTooltipHorizontalPadding at each side.
    private sealed class RichTooltipLayout : Layout
    {
        private const float HorizontalPadding = 16; // Source: Tooltip.kt, RichTooltipHorizontalPadding.
        private const float HeightToSubheadFirstLine = 28; // Source: Tooltip.kt, HeightToSubheadFirstLine.
        private const float HeightFromSubheadToTextFirstLine = 24; // Source: Tooltip.kt, HeightFromSubheadToTextFirstLine.
        private const float TextBottomPadding = 16; // Source: Tooltip.kt, TextBottomPadding.
        private const float PlainTooltipVerticalPadding = 4; // Source: Tooltip.kt, PlainTooltipVerticalPadding.
        private const float ActionLabelMinHeight = 36; // Source: Tooltip.kt, ActionLabelMinHeight.
        private const float ActionLabelBottomPadding = 8; // Source: Tooltip.kt, ActionLabelBottomPadding.

        private readonly bool _hasTitle, _hasAction;

        private readonly ColorToken _container;
        private Effect? _watch;
        private PathBuilder? _path;
        private PopupSide _side;
        private float _centre;
        internal bool ShowCaret { get; }

        public RichTooltipLayout(Node? title, Node text, Node? action, bool showCaret, ColorToken container)
        {
            ShowCaret = showCaret;
            _container = container;
            _hasTitle = title is not null;
            _hasAction = action is not null;
            if (title is not null)
                AddChild(title);
            AddChild(text);
            if (action is not null)
                AddChild(action);
        }

        // Source: Tooltip.kt, layoutCaret. Use the final physical side and content bounds
        // after both the window and the platform have had a chance to adjust the popup.
        internal void Follow(PopupNode popup, MaterialTooltipPlacement placement)
        {
            _watch = Effect.Start(() =>
            {
                _side = popup.Side;
                Rect bounds = popup.Placement;
                _centre = placement.Centre - (_side is PopupSide.Above or PopupSide.Below ? bounds.X : bounds.Y);
                InvalidatePaint();
            });
        }

        protected override void OnUnmount()
        {
            _watch?.Dispose();
            _watch = null;
        }

        protected override void PaintContent(PaintContext context)
        {
            if (_watch is null)
                return;
            // Source: Tooltip.kt, TooltipDefaults.caretSize and DefaultTooltipCaretShape.
            const float half = 8, length = 8;
            bool vertical = _side is PopupSide.Above or PopupSide.Below;
            bool after = _side is PopupSide.Above or PopupSide.Left;
            Size size = Bounds.Size;
            float edge = vertical ? size.Width : size.Height;
            // Ours: on a shortened edge, keep the base inside the rounded container.
            float inset = Math.Min(edge / 2, context.Theme.Get(MaterialCorners.Medium) + half);
            float centre = Math.Clamp(_centre, inset, edge - inset);
            float at = after ? (vertical ? size.Height : size.Width) : 0;
            float end = at + (after ? length : -length);
            PathBuilder path = _path ??= new PathBuilder();
            path.Clear();
            if (vertical)
                path.MoveTo(centre - half, at).LineTo(centre, end).LineTo(centre + half, at).Close();
            else
                path.MoveTo(at, centre - half).LineTo(end, centre).LineTo(at, centre + half).Close();
            context.FillPath(path, default, 1, context.Theme.Get(_container));
        }

        /// <inheritdoc/>
        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            // Each child is measured once.
            float maxWidth = MathF.Min(MaxWidth, constraints.MaxWidth);
            var inner = new Constraints(0, MathF.Max(0, maxWidth - (2 * HorizontalPadding)), 0, float.PositiveInfinity);
            int index = 0;
            float y = 0, width = 0;
            if (_hasTitle)
            {
                // Modifier.paddingFromBaseline(top = HeightToSubheadFirstLine).
                LayoutChild title = children[index++];
                Size size = title.Measure(inner);
                TextLine line = title.FirstLine;
                float top = line.IsNone ? 0 : MathF.Max(0, HeightToSubheadFirstLine - line.Baseline);
                title.Place(HorizontalPadding, top);
                y = top + size.Height;
                width = size.Width;
            }

            LayoutChild text = children[index++];
            Size textSize = text.Measure(inner);
            width = MathF.Max(width, textSize.Width);
            if (!_hasTitle && !_hasAction)
            {
                // Modifier.textVerticalPadding: PlainTooltipVerticalPadding above and below a text on its own.
                text.Place(HorizontalPadding, PlainTooltipVerticalPadding);
                y = textSize.Height + (2 * PlainTooltipVerticalPadding);
            }
            else
            {
                // Modifier.textVerticalPadding: paddingFromBaseline(top = HeightFromSubheadToTextFirstLine), then
                // TextBottomPadding under it.
                TextLine line = text.FirstLine;
                float top = y + (line.IsNone ? 0 : MathF.Max(0, HeightFromSubheadToTextFirstLine - line.Baseline));
                text.Place(HorizontalPadding, top);
                y = top + textSize.Height + TextBottomPadding;
            }

            if (_hasAction)
            {
                // Modifier.requiredHeightIn(min = ActionLabelMinHeight).padding(bottom = ActionLabelBottomPadding).
                LayoutChild action = children[index];
                Size size = action.Measure(inner);
                action.Place(HorizontalPadding, y);
                y += MathF.Max(ActionLabelMinHeight, size.Height + ActionLabelBottomPadding);
                width = MathF.Max(width, size.Width);
            }

            return constraints.Constrain(new Size(
                Math.Clamp(width + (2 * HorizontalPadding), MathF.Min(MinWidth, maxWidth), maxWidth), MathF.Max(MinHeight, y)));
        }
    }

    /// <summary>The first or the last focusable node of a subtree, in tree order.</summary>
    private static Node? EdgeFocusable(Node node, bool last)
    {
        if (!last && node.IsFocusable)
        {
            return node;
        }
        int count = node.Children.Length;
        for (int i = 0; i < count; i++)
        {
            if (EdgeFocusable(node.Children[last ? count - 1 - i : i], last) is { } found)
            {
                return found;
            }
        }
        return last && node.IsFocusable ? node : null;
    }

    private static bool FocusFirstFocusable(Node node)
    {
        if (node.IsFocusable && node.Focus())
        {
            return true;
        }
        foreach (Node child in node.Children)
        {
            if (FocusFirstFocusable(child))
            {
                return true;
            }
        }
        return false;
    }

    private sealed class RichTooltipHover : IAnimator
    {
        private readonly Node anchor;
        private readonly MaterialRichTooltipState state;
        // Ours: use the same half-second rest as a desktop plain tooltip for both opening and crossing to the popup.
        private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(500);
        private WindowHost? _window;
        private Node? _popup;
        private bool _startOnFrame;
        private bool _wasFocusVisible;
        private bool _openedByFocus;
        public Node OwnerObserver { get; }

        public RichTooltipHover(Node anchor, MaterialRichTooltipState state)
        {
            this.anchor = anchor;
            this.state = state;
            OwnerObserver = new HoverObserver(Update, Dispose);
        }
        public void AttachPopup(Node popup)
        {
            _popup = popup;
            popup.AddInteractionFollower(new HoverObserver(Update, PopupClosed));
            Update();
        }
        public void PopupClosed()
        {
            _popup = null;
            _openedByFocus = false;
            CancelWait();
        }
        private void CancelWait()
        {
            _window?.CancelWake(this);
            _window?.Clock.Remove(this);
            _startOnFrame = false;
        }
        private bool IsOver => anchor.IsHovered || _popup is { IsHovered: true };
        private bool PopupHasFocus => _popup?.WindowHost?.FocusedNode is not null;
        private void Update()
        {
            CancelWait();
            _window = anchor.WindowHost;
            // Source: BasicTooltip.kt, keyboardBehavior: the tooltip shows when its anchor takes the keyboard focus, and
            // is dismissed when the anchor loses it. Ours: Fuju tells a focus the keyboard moved from one a press gave,
            // and only the first opens the tooltip; and a tooltip shown this way stays until the focus leaves, where a
            // reference tooltip that is not persistent leaves after BasicTooltipDefaults.TooltipDuration, since a rich
            // tooltip here is meant to hold an action, for which the reference asks for a persistent state.
            bool focusVisible = anchor.IsFocusVisible;
            if (!state.Requested.Value)
            {
                _openedByFocus = false;
            }
            if (focusVisible && !_wasFocusVisible && !state.Requested.Value)
            {
                _openedByFocus = true;
                state.OpenHover();
            }
            else if (_openedByFocus && !anchor.IsFocused && !PopupHasFocus && state.Requested.Value && !state.ExplicitOpen)
            {
                _openedByFocus = false;
                state.CloseHover();
            }
            _wasFocusVisible = focusVisible;
            if (_window is null || _openedByFocus || state.ExplicitOpen && state.Mounted.Value ||
                IsOver == state.Requested.Value)
                return;

            // Ours: a desktop hover waits for the pointer to rest, and the pointer needs time
            // to cross the gap to an action. Sleep between changes. After an idle spell the
            // last frame may be old. Use the platform's current time or start on a fresh frame.
            if (IsOver && state.Mounted.Value)
                state.OpenHover();
            else if (_window.Window.FrameClockNow is { } now)
                _window.WakeAt(this, now + Delay);
            else
            {
                _startOnFrame = true;
                _window.Clock.Add(this);
            }
        }
        bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
        {
            if (_window is null || _openedByFocus || state.ExplicitOpen && state.Mounted.Value)
                return false;
            if (_startOnFrame)
            {
                _startOnFrame = false;
                _window.WakeAt(this, now + Delay);
            }
            else if (IsOver && !state.Requested.Value)
                state.OpenHover();
            else if (!IsOver && state.Requested.Value)
                state.CloseHover();
            return false;
        }
        private void Dispose()
        {
            PopupClosed();
            _window = null;
            _wasFocusVisible = false;
        }
        private sealed class HoverObserver(Action changed, Action? unmounted = null) : Node
        {
            protected override void OnStateSourceChanged() => changed();
            protected override void OnUnmount() => unmounted?.Invoke();
        }
    }

    private sealed class MaterialRichTooltipMotionHost : Layout
    {
        private readonly Signal<float> _opacitySignal = new(0);
        private Animated<float>? _opacity;
        private Animated<float>? _scale;
        private Effect? _effect;
        private Effect? _paintEffect;
        private readonly MaterialRichTooltipState _state;
        private readonly MaterialTooltipPlacement _placement;
        private int _generation;

        public MaterialRichTooltipMotionHost(Node content, MaterialRichTooltipState state, MaterialTooltipPlacement placement)
        {
            _state = state;
            _placement = placement;
            AddChild(content);
            this.Opacity(_opacitySignal);
            this.Scale(_state.Scale);
        }

        protected override void OnMount()
        {
            _placement.Attach(InvalidateLayout);
            AnimationClock? clock = WindowHost?.Clock;
            if (clock is null) { _opacitySignal.Value = 1; _state.Scale.Value = 1; return; }
            _opacity = Animated.Create(0, clock);
            _scale = Animated.Create(InitialScale, clock);
            if (clock.ReducesMotion)
            {
                _opacity.SnapTo(1); _scale.SnapTo(1);
                _opacitySignal.Value = 1; _state.Scale.Value = 1;
            }
            _paintEffect = Effect.Start(() =>
            {
                _opacitySignal.Value = _opacity.Value;
                _state.Scale.Value = _scale.Value;
            });
            _effect = Effect.Start(() =>
            {
                bool requested = _state.Requested.Value;
                int generation = ++_generation;
                _ = Retarget(requested, generation, clock.ReducesMotion);
            });
        }

        private async Task Retarget(bool requested, int generation, bool reduced)
        {
            if (_opacity is null || _scale is null)
            {
                return;
            }
            if (reduced) { _opacity.SnapTo(requested ? 1 : 0); _scale.SnapTo(requested ? 1 : InitialScale); }
            else
            {
                // Source: Tooltip.kt, Modifier.animateTooltip: the scale runs between 0.8 and 1 on
                // MotionSchemeKeyTokens.FastSpatial, the alpha between 0 and 1 on FastEffects.
                await Task.WhenAll(_opacity.AnimateTo(requested ? 1 : 0, MaterialMotion.EffectsFast),
                    _scale.AnimateTo(requested ? 1 : InitialScale, MaterialMotion.SpatialFast));
            }
            if (generation != _generation || _state.Requested.Value)
            {
                return;
            }
            _state.Mounted.Value = false;
            if (_state.ExplicitFocusRequested && _state.PopupHadFocus && _state.Anchor.IsMounted && _state.Anchor.IsFocusable)
                _state.Anchor.Focus();
        }

        protected override void OnUnmount()
        {
            _placement.Detach();
            _opacity?.Stop(); _scale?.Stop();
            _effect?.Dispose(); _effect = null;
            _paintEffect?.Dispose(); _paintEffect = null;
            _generation++;
            _opacity = null; _scale = null;
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            // Ours: leave the child loose even on the native window's final, fixed-size
            // pass. A longer translation must be able to resize the same open popup.
            Size area = _placement.Area;
            // Ours: keep eight pixels at each edge in a small window.
            float width = Math.Min(MaxWidth, Math.Max(0, area.Width - 16));
            float height = Math.Max(0, area.Height - 16);
            Size size = children[0].Measure(new Constraints(0, Math.Min(width, constraints.MaxWidth),
                0, Math.Min(height, constraints.MaxHeight)));
            size = constraints.Constrain(size);
            _placement.Measured(size);
            children[0].Place(0, 0);
            return size;
        }
    }

    // Source: Tooltip.kt, Modifier.animateTooltip: the scale a tooltip enters from and leaves to.
    internal const float InitialScale = 0.8f;

    // Source: Tooltip.kt, RichTooltip: shadowElevation = RichTooltipTokens.ContainerElevation, ElevationTokens.Level2
    // (3 dp), in MaterialElevation's shadow for the level, and none in a high-contrast theme.
    private static readonly ElevationToken ContainerElevation = MaterialElevation.Level2Popup;
}

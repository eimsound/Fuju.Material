using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The popup, keyboard, gestures and transitions shared by plain and rich tooltips.</summary>
internal static class MaterialTooltipBox
{
    /// <summary>Attaches an anchored, nonmodal tooltip controlled by <paramref name="state"/>.</summary>
    internal static PopupNode Create(Node anchor, MaterialTooltipState state, Func<Node> contentFactory,
        MaterialTooltipAnchorPosition position = MaterialTooltipAnchorPosition.Above,
        float spacing = MaterialLabel.Gap, bool enableUserInput = true, bool hasAction = false,
        bool richShortcut = false)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(contentFactory);
        if ((uint)position > (uint)MaterialTooltipAnchorPosition.End)
            throw new ArgumentOutOfRangeException(nameof(position));
        if (spacing < 0 || !float.IsFinite(spacing))
            throw new ArgumentOutOfRangeException(nameof(spacing));
        state.Anchor = anchor;
        var placement = new MaterialTooltipPlacement(anchor, position, spacing, state);
        // Source: Tooltip.kt, TooltipBox.enableUserInput controls holds, hover and keyboard focus.
        TooltipInput? input = enableUserInput ? new TooltipInput(anchor, state, richShortcut) : null;
        if (input is not null)
        {
            anchor.AddSemanticBehaviour(input);
            anchor.AddInteractionFollower(input.OwnerObserver);
            anchor.OnFocusChanged(input.OnFocusChanged);
            // Source: internal/BasicTooltip.kt, handleGestures opens on touch or stylus hold and
            // consumes the release. Ours: Fuju recognises the system hold delay, cancels movement
            // and suppresses the click. A hold leaves focus with the anchor.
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
            if (content is MaterialTooltipSurface { ShowCaret: true } tip)
                tip.Follow(popup, placement);
            surface = new TooltipMotionHost(content, state, placement,
                richShortcut ? MaterialRichTooltip.MaxWidth : float.PositiveInfinity);
            // Source: Tooltip.kt, TooltipBox.focusable and hasAction. An informational popup
            // must leave all typing, composition and Tab handling with its owner.
            if (!hasAction)
                return surface;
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
                Node? edge = EdgeTabStop(host, last: forward);
                bool leaves = edge is null || (forward ? ReferenceEquals(focused, edge) : focused is null || ReferenceEquals(focused, edge));
                if (!leaves)
                {
                    popupHost.MoveFocus(backward: !forward);
                    return;
                }
                state.Close();
                if (anchor.IsFocused)
                {
                    anchor.WindowHost?.MoveFocus(backward: !forward);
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
            Margin = 12, LightDismiss = true, TakesKeyboard = hasAction,
            Opened = host =>
            {
                Node root = host.Root ?? surface!;
                input?.AttachPopup(root);
                if (hasAction && state.ExplicitFocusRequested)
                {
                    FocusFirstFocusable(root);
                    state.PopupHadFocus = host.FocusedNode is not null;
                }
            },
            // Native outside dismissal remains immediate and does not restore focus over the outside target.
            Dismissed = () => { input?.PopupClosed(); state.NativeDismiss(); }
        });
        anchor.AttachFragment(popup);
        if (input is not null)
            anchor.AttachFragment(input.OwnerObserver);
        return popup;
    }

    private static Node? EdgeTabStop(Node node, bool last)
    {
        if (!last && node.IsTabStop)
        {
            return node;
        }
        int count = node.Children.Length;
        for (int i = 0; i < count; i++)
        {
            if (EdgeTabStop(node.Children[last ? count - 1 - i : i], last) is { } found)
            {
                return found;
            }
        }
        return last && node.IsTabStop ? node : null;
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

    private sealed class TooltipInput : MaterialDelay, ISemanticBehaviour
    {
        private readonly Node anchor;
        private readonly MaterialTooltipState state;
        private readonly bool _delayedHover;
        private bool _wasOver;
        // Ours: the RichTooltip convenience API keeps a half-second delay for reaching a popup action.
        private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(500);
        private Node? _popup;
        private bool _wasFocusVisible;
        private bool _openedByFocus;
        public Node OwnerObserver { get; }

        public TooltipInput(Node anchor, MaterialTooltipState state, bool delayedHover)
        {
            _delayedHover = delayedHover;
            this.anchor = anchor;
            this.state = state;
            OwnerObserver = new HoverObserver(Update, Dispose);
        }

        // Source: internal/BasicTooltip.kt, anchorSemantics.onLongClick.
        // Ours: Fuju names tooltip actions explicitly so the control keeps its usual activation.
        public void Describe(SemanticsBuilder semantics) =>
            semantics.Actions(state.IsOpen ? SemanticActions.HideTooltip : SemanticActions.ShowTooltip);

        public bool Perform(Node node, in SemanticActionRequest request)
        {
            if (request.Action == SemanticAction.ShowTooltip && node.IsEffectivelyEnabled)
                state.OpenHold();
            else if (request.Action == SemanticAction.HideTooltip && state.IsOpen)
                state.Close();
            else
                return false;
            return true;
        }

        public void AttachPopup(Node popup)
        {
            _popup = popup;
            var observer = new HoverObserver(Update, PopupClosed);
            popup.AddInteractionFollower(observer);
            popup.AttachFragment(observer);
            Update();
        }

        public void PopupClosed()
        {
            _popup = null;
            _openedByFocus = false;
            Cancel();
        }

        private bool IsOver => anchor.IsHovered || _popup is { IsHovered: true };
        public void OnFocusChanged(bool focused)
        {
            // Ours: interaction followers run before the window changes its focused node.
            // The focus event runs afterwards and also covers an editor tabbing out of a hint.
            if (!focused && _openedByFocus && !state.ExplicitOpen && _popup?.WindowHost?.FocusedNode is null)
            {
                _openedByFocus = false;
                state.CloseWithoutRestoringFocus();
            }
        }

        private void Update()
        {
            Cancel();
            // Source: internal/BasicTooltip.kt, keyboardBehavior. Only keyboard focus opens
            // a hint. A mouse press can also focus a desktop control.
            bool focusVisible = anchor.IsFocusVisible;
            if (!state.Requested.Value)
            {
                _openedByFocus = false;
            }
            if (focusVisible && !_wasFocusVisible && !state.Requested.Value)
            {
                _openedByFocus = true;
                state.OpenFocus();
            }
            _wasFocusVisible = focusVisible;
            bool over = IsOver;
            bool crossed = over != _wasOver;
            _wasOver = over;
            if (anchor.WindowHost is not { } window || _openedByFocus || state.ExplicitOpen && state.Mounted.Value ||
                over == state.Requested.Value)
                return;

            // Source: internal/BasicTooltip.kt, handleGestures. Enter shows a tooltip immediately.
            // A persistent tooltip can stay open while the mouse leaves the anchor for an action.
            if (!_delayedHover)
            {
                if (crossed && over)
                    state.OpenHover();
                else if (crossed && !state.IsPersistent)
                    state.CloseWithoutRestoringFocus();
                return;
            }
            if (over && state.Mounted.Value)
                state.OpenHover();
            else
                Start(window, Delay);
        }

        protected override void Elapsed()
        {
            if (_openedByFocus || state.ExplicitOpen && state.Mounted.Value)
                return;
            if (IsOver && !state.Requested.Value)
                state.OpenHover();
            else if (!IsOver && state.Requested.Value)
                state.CloseWithoutRestoringFocus();
        }

        private void Dispose()
        {
            PopupClosed();
            _wasFocusVisible = false;
            _wasOver = false;
            if (!state.ExplicitFocusRequested)
                state.NativeDismiss();
        }

        private sealed class HoverObserver : Node
        {
            private readonly Action _changed;
            private readonly Action _unmounted;

            internal HoverObserver(Action changed, Action unmounted)
            {
                _changed = changed;
                _unmounted = unmounted;
                // Ours: a follower receives input changes. Attaching it as a fragment also
                // ends the hover delay when the anchor or popup leaves the tree.
                MarkAsFragment();
            }

            protected override void OnStateSourceChanged() => _changed();
            protected override void OnUnmount() => _unmounted();
        }
    }

    private sealed class TooltipMotionHost : Layout
    {
        private readonly Signal<float> _opacitySignal = new(0);
        private Animated<float>? _opacity;
        private Animated<float>? _scale;
        private Effect? _effect;
        private Effect? _paintEffect;
        private readonly MaterialTooltipState _state;
        private readonly MaterialTooltipPlacement _placement;
        private readonly float _maxWidth;
        private int _generation;

        public TooltipMotionHost(Node content, MaterialTooltipState state, MaterialTooltipPlacement placement,
            float maxWidth)
        {
            _maxWidth = maxWidth;
            _state = state;
            _placement = placement;
            AddChild(content);
            this.Opacity(_opacitySignal);
            this.Scale(_state.Scale);
        }

        protected override void OnMount()
        {
            _placement.Attach(InvalidateLayout);
            _state.Attach();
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
                if (requested)
                    _placement.Claim();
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
            _state.Detach();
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
            float width = Math.Min(_maxWidth, Math.Max(0, area.Width - 16));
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
}

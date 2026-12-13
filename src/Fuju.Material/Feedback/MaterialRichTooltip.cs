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
/// anchor takes the keyboard focus, and when the caller opens it.
/// </summary>
public static class MaterialRichTooltip
{
    // Source: Tooltip.kt, TooltipDefaults.richTooltipMaxWidth (320.dp), TooltipMinWidth (40.dp), TooltipMinHeight (24.dp).
    private const float MaxWidth = 320;
    private const float MinWidth = 40;
    private const float MinHeight = 24;

    /// <summary>Attaches an anchored, nonmodal rich tooltip controlled by <paramref name="state"/>.</summary>
    internal static PopupNode Create(Node anchor, MaterialRichTooltipState state, Func<Node> contentFactory)
    {
        ArgumentNullException.ThrowIfNull(anchor); ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(contentFactory);
        state.Anchor = anchor;
        var hover = new RichTooltipHover(anchor, state);
        anchor.AddInteractionFollower(hover.OwnerObserver);
        Node? surface = null;
        PopupNode popup = ShowPopup(() => state.Mounted.Value, () =>
        {
            Node content = contentFactory();
            Size work = anchor.WindowHost!.Size;
            content.MaxWidth(Math.Min(MaxWidth, Math.Max(0, work.Width - 16)))
                .MaxHeight(Math.Max(0, work.Height - 16));
            surface = new MaterialRichTooltipMotionHost(content, state);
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
            Anchor = anchor, Direction = PopupDirection.Below, Align = PopupAlign.Start,
            LightDismiss = true, TakesKeyboard = true,
            Opened = host =>
            {
                Node root = host.Root ?? surface!;
                hover.AttachPopup(root);
                if (state.ExplicitFocusRequested)
                {
                    FocusFirstFocusable(root);
                    state.PopupHadFocus = host.FocusedNode is not null;
                }
            },
            // Native outside dismissal remains immediate and does not restore focus over the outside target.
            Dismissed = () => { hover.PopupClosed(); state.NativeDismiss(); }
        });
        anchor.AttachFragment(popup);
        return popup;
    }

    /// <summary>Builds one rich tooltip surface. Call from <see cref="Create"/>'s content factory so every opening
    /// gets fresh nodes.</summary>
    internal static Node Surface(Node text, Node? title, Node? action)
    {
        ArgumentNullException.ThrowIfNull(text);
        // Source: Tooltip.kt, RichTooltip, and RichTooltipTokens: the title in SubheadFont (TitleSmall) and SubheadColor
        // (OnSurfaceVariant), the text in SupportingTextFont (BodyMedium) and SupportingTextColor (OnSurfaceVariant),
        // the action in ActionLabelTextFont (LabelLarge) and ActionLabelTextColor (Primary); the container in
        // ContainerColor (SurfaceContainer), ContainerShape (CornerMedium) and ContainerElevation (Level2) as its shadow.
        // Ours: the reference has no close control, and neither has this: Escape, a press outside and the pointer
        // leaving dismiss it.
        Node? heading = title is null ? null
            : Stack(title).TextStyle(MaterialTypography.TitleSmall).Foreground(MaterialColors.OnSurfaceVariant);
        Node body = Stack(text).TextStyle(MaterialTypography.BodyMedium).Foreground(MaterialColors.OnSurfaceVariant);
        Node? button = action is null ? null
            : Stack(action).TextStyle(MaterialTypography.LabelLarge).Foreground(MaterialColors.Primary);
        return new RichTooltipLayout(heading, body, button)
            .Background(MaterialColors.SurfaceContainer).CornerRadius(MaterialCorners.Medium)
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

        public RichTooltipLayout(Node? title, Node text, Node? action)
        {
            _hasTitle = title is not null;
            _hasAction = action is not null;
            if (title is not null)
                AddChild(title);
            AddChild(text);
            if (action is not null)
                AddChild(action);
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
        private AnimationClock? _clock;
        private Node? _popup;
        private TimeSpan _deadline;
        private bool _opening;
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
            popup.AddInteractionFollower(new HoverObserver(Update));
            Update();
        }
        public void PopupClosed()
        {
            _popup = null;
            _openedByFocus = false;
            _clock?.Remove(this);
        }
        private bool PopupHasFocus => _popup?.WindowHost?.FocusedNode is not null;
        private void Update()
        {
            _clock ??= anchor.WindowHost?.Clock;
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
            if (_openedByFocus)
            {
                return;
            }
            bool over = anchor.IsHovered || (_popup?.IsHovered ?? false);
            if (_clock is null)
            {
                return;
            }
            _opening = !state.Mounted.Value;
            // Ours: the reference shows the tooltip as the pointer enters and dismisses it as the pointer leaves
            // (BasicTooltip.kt, handleGestures). A desktop tooltip waits for the pointer to rest, as Fuju's plain
            // tooltip does, and one that holds an action must outlast the pointer's way from the anchor to it.
            _deadline = _clock.Now + TimeSpan.FromMilliseconds(over ? (_opening ? 500 : 0) : 500);
            _clock.Add(this);
        }
        bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
        {
            if (_openedByFocus)
            {
                return false;
            }
            bool over = anchor.IsHovered || (_popup?.IsHovered ?? false);
            if (over)
            {
                if (!state.Mounted.Value && now < _deadline)
                {
                    return true;
                }
                if (!state.Requested.Value)
                {
                    state.OpenHover();
                }
                return false;
            }
            if (state.ExplicitOpen || now < _deadline)
            {
                return !state.ExplicitOpen;
            }
            if (state.Requested.Value)
            {
                state.CloseHover();
            }
            return false;
        }
        private void Dispose() { _clock?.Remove(this); PopupClosed(); }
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
        private readonly Node _content;
        private int _generation;

        public MaterialRichTooltipMotionHost(Node content, MaterialRichTooltipState state)
        {
            _content = content; _state = state;
            AddChild(content);
            this.Opacity(_opacitySignal);
            this.Scale(_state.Scale);
        }

        protected override void OnMount()
        {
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
            _opacity?.Stop(); _scale?.Stop();
            _effect?.Dispose(); _effect = null;
            _paintEffect?.Dispose(); _paintEffect = null;
            _generation++;
            _opacity = null; _scale = null;
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size size = children[0].Measure(constraints);
            children[0].Place(0, 0);
            return size;
        }
    }

    // Source: Tooltip.kt, Modifier.animateTooltip: the scale a tooltip enters from and leaves to.
    internal const float InitialScale = 0.8f;

    // Source: Tooltip.kt, RichTooltip: shadowElevation = RichTooltipTokens.ContainerElevation, ElevationTokens.Level2
    // (3 dp). Ours: the shadow that stands for 3 dp is the package's, the one an elevated card casts at the same level.
    private static readonly Elevation Level2 = new(
        new Shadow(0, 2, new Color(0, 0, 0, 0.30f)),
        new Shadow(2, 6, new Color(0, 0, 0, 0.15f)));
    private static readonly ElevationToken ContainerElevation = ElevationToken.Define(Level2, Level2, default);
}

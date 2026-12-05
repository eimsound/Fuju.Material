using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Creates an anchored, interactive Material rich tooltip. The caller controls its visibility.</summary>
public static class MaterialRichTooltip
{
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
            content.MaxWidth(Math.Min(360, Math.Max(0, work.Width - 16)))
                .MaxHeight(Math.Max(0, work.Height - 16));
            surface = new MaterialRichTooltipMotionHost(content, state);
            surface.OnControlKeyDown(e =>
            {
                if (e.Kind != KeyEventKind.Down || e.Key.Named != NamedKey.Escape) return;
                state.Close();
                e.Handled = true;
            }, first: true);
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
    internal static Node Surface(Node title, Node content, Node action, Action close)
    {
        ArgumentNullException.ThrowIfNull(title); ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(action); ArgumentNullException.ThrowIfNull(close);
        Node dismiss = Stack(Text("Close").TextStyle(MaterialTypography.LabelLarge)).MinHeight(40).Padding(8)
            .Clickable(close).ClicksOnEnter().Focusable().TabStop(true).Role(SemanticRole.Button).AccessibleName("Close tooltip");
        return Column(title, content, Row(Spacer(), action, dismiss).Gap(8)).Gap(8).Padding(16)
            .MinWidth(0).MaxWidth(360).Background(MaterialColors.SurfaceContainer).CornerRadius(16)
            .Elevation(ContainerElevation).Role(SemanticRole.Tooltip).TestId("material-rich-tooltip");
    }

    private static bool FocusFirstFocusable(Node node)
    {
        if (node.IsFocusable && node.Focus()) return true;
        foreach (Node child in node.Children) if (FocusFirstFocusable(child)) return true;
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
        public Node OwnerObserver { get; }
        public RichTooltipHover(Node anchor, MaterialRichTooltipState state)
        {
            this.anchor = anchor; this.state = state;
            OwnerObserver = new HoverObserver(Update, Dispose);
        }
        public void AttachPopup(Node popup)
        {
            _popup = popup;
            popup.AddInteractionFollower(new HoverObserver(Update));
            Update();
        }
        public void PopupClosed() { _popup = null; _clock?.Remove(this); }
        private void Update()
        {
            _clock ??= anchor.WindowHost?.Clock;
            bool over = anchor.IsHovered || (_popup?.IsHovered ?? false);
            if (_clock is null) return;
            _opening = !state.Mounted.Value;
            // Ours: desktop hover wait and cross-surface grace period.
            _deadline = _clock.Now + TimeSpan.FromMilliseconds(over ? (_opening ? 500 : 0) : 500);
            _clock.Add(this);
        }
        bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
        {
            bool over = anchor.IsHovered || (_popup?.IsHovered ?? false);
            if (over)
            {
                if (!state.Mounted.Value && now < _deadline) return true;
                if (!state.Requested.Value) state.OpenHover();
                return false;
            }
            if (state.ExplicitOpen || now < _deadline) return !state.ExplicitOpen;
            if (state.Requested.Value) state.CloseHover();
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
            _scale = Animated.Create(.96f, clock);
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
            if (_opacity is null || _scale is null) return;
            if (reduced) { _opacity.SnapTo(requested ? 1 : 0); _scale.SnapTo(requested ? 1 : .96f); }
            else
            {
                // Source: Tooltip.kt FastEffects/FastSpatial transition tokens; 167 ms is our desktop approximation.
                await Task.WhenAll(_opacity.AnimateTo(requested ? 1 : 0, Motion.Milliseconds(167)),
                    _scale.AnimateTo(requested ? 1 : .96f, Motion.Milliseconds(167)));
            }
            if (generation != _generation || _state.Requested.Value) return;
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

    /// <summary>Material rich tooltip container elevation.</summary>
    // Source: RichTooltipTokens.ContainerElevation is ElevationTokens.Level3 (6 dp).
    private static readonly ElevationToken ContainerElevation = ElevationToken.Define(
        Elevation.ForDepth(6, dark: false), Elevation.ForDepth(6, dark: true), default);
}

/// <summary>Caller-controlled requested visibility and popup mounted lifetime for one rich tooltip anchor.</summary>
public sealed class MaterialRichTooltipState
{
    internal readonly Signal<bool> Requested;
    internal readonly Signal<bool> Mounted;
    internal readonly Signal<float> Scale = new(.96f);
    internal Node Anchor { get; set; } = null!;
    /// <summary>Whether the caller currently requests the tooltip to be open.</summary>
    public bool IsOpen => Requested.Value;
    /// <summary>The popup's current visual scale during entry or exit.</summary>
    public float VisualScale => Scale.Value;
    internal bool ExplicitOpen { get; private set; }
    internal bool ExplicitFocusRequested { get; private set; }
    internal bool PopupHadFocus { get; set; }
    /// <summary>Requests opening; a mounted exit reverses from its current visual progress.</summary>
    public void Open() { ExplicitOpen = true; ExplicitFocusRequested = true; Requested.Value = true; Mounted.Value = true; }
    internal void OpenHover() { ExplicitOpen = false; ExplicitFocusRequested = false; Requested.Value = true; Mounted.Value = true; }
    /// <summary>Requests closing; the mounted surface fades and scales out before it is removed.</summary>
    public void Close() => Requested.Value = false;
    internal void CloseHover() { ExplicitFocusRequested = false; Requested.Value = false; }
    /// <summary>Creates a state, optionally initially open.</summary>
    public MaterialRichTooltipState(bool initiallyOpen = false)
    { Requested = new Signal<bool>(initiallyOpen); Mounted = new Signal<bool>(initiallyOpen); ExplicitOpen = initiallyOpen; ExplicitFocusRequested = initiallyOpen; }
    internal void NativeDismiss() { ExplicitFocusRequested = false; Requested.Value = false; Mounted.Value = false; }
}

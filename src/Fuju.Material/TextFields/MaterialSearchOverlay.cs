using Fuju.Graphics;
using Fuju.Theming;
using static Fuju.Material.MaterialMath;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The four expanded surfaces a search bar has in SearchBar.kt.</summary>
internal enum MaterialSearchForm
{
    /// <summary><c>ExpandedFullScreenSearchBar</c>: the bar's surface grows until it covers the window.</summary>
    FullScreen,

    /// <summary>
    /// <c>ExpandedFullScreenContainedSearchBar</c>: a lower surface fades in over the window while the field keeps its own
    /// container and moves to the top.
    /// </summary>
    Contained,

    /// <summary><c>ExpandedDockedSearchBar</c>: the bar's surface grows downward where it stands.</summary>
    Docked,

    /// <summary><c>ExpandedDockedSearchBarWithGap</c>: a dropdown opens under the bar, over a scrim.</summary>
    DockedWithGap,
}

/// <summary>
/// The window-wide layer an expanded search is shown in: a backdrop, the surface, the content and the field row, placed
/// from the collapsed bar's bounds and the expansion's progress as SearchBar.kt's <c>FullScreenSearchBarLayout</c> and
/// <c>DockedSearchBarLayoutImpl</c> place them.
/// </summary>
/// <remarks>
/// Every child is measured once a pass: the content first, because a docked surface is as tall as its field and content
/// together, and then the surface, which only paints, at the size that gives.
/// </remarks>
internal sealed class MaterialSearchOverlay : Layout
{
    private const int BackdropIndex = 0, PaneIndex = 1, ContentIndex = 2, HeaderIndex = 3;

    private readonly MaterialSearchForm _form;
    private readonly Func<Rect?> _anchor;
    private readonly Backdrop _backdrop;
    private readonly Pane _pane;
    private readonly MaterialSearchContent _content;
    private readonly Signal<float> _contentAlpha = new(0);
    private readonly Signal<float> _corner = new(0);
    private Effect? _insets;
    private Edges _safe;
    private Edges _windowButtons;
    private float _raw;
    private bool _contentShown = true;

    /// <summary>Creates the layer.</summary>
    /// <param name="form">Which expanded surface it lays out.</param>
    /// <param name="anchor">The collapsed bar's bounds in the window, or <see langword="null"/> without a bar.</param>
    /// <param name="header">The field row.</param>
    /// <param name="content">What the surface shows under the field row.</param>
    /// <param name="onDismiss">Collapses the search.</param>
    internal MaterialSearchOverlay(MaterialSearchForm form, Func<Rect?> anchor, MaterialSearchHeader header,
        MaterialSearchContent content, Action onDismiss)
    {
        _form = form;
        _anchor = anchor;
        _content = content;
        _backdrop = new Backdrop(form == MaterialSearchForm.DockedWithGap, onDismiss);
        _pane = new Pane(form == MaterialSearchForm.Contained
            ? MaterialSearchBarDefaults.FullScreenContainedColor
            : MaterialSearchBarDefaults.ContainerColor,
            paints: form != MaterialSearchForm.DockedWithGap);
        AddChild(_backdrop);
        AddChild(_pane);
        AddChild(content);
        AddChild(header);

        content.Foreground(MaterialSearchBarDefaults.InputTextColor).Clip();
        switch (form)
        {
            case MaterialSearchForm.FullScreen:
                // The content follows the surface's bottom corners while they are still round.
                content.CornerRadius(() => new CornerRadii(0, 0, _corner.Value, _corner.Value))
                    .Opacity(() => _contentAlpha.Value);
                break;
            case MaterialSearchForm.Contained:
                content.Opacity(() => _contentAlpha.Value);
                break;
            case MaterialSearchForm.Docked:
                // Source: SearchBar.kt, DockedSearchBarLayoutImpl: the Surface's shape (SearchBarDefaults.dockedShape)
                // clips what is in it; the content is the lower part of that surface.
                content.CornerRadius(new CornerRadii(0, 0, MaterialSearchBarDefaults.DockedCorner,
                    MaterialSearchBarDefaults.DockedCorner));
                break;
            case MaterialSearchForm.DockedWithGap:
                // Source: SearchBar.kt, DockedSearchBarLayout: background(containerColor, dropdownShape),
                // clip(dropdownShape) and alpha(state.contentProgress) on the dropdown.
                content.Background(MaterialSearchBarDefaults.ContainerColor)
                    .CornerRadius(MaterialSearchBarDefaults.DropdownCorner)
                    .Opacity(() => _contentAlpha.Value);
                break;
        }
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        if (WindowHost?.AppWindow is { } window)
            _insets = Effect.Start(() => UpdateInsets(window));
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _insets?.Dispose();
        _insets = null;
    }

    // Source: SearchBar.kt, fullScreenWindowInsets (safeDrawing) and DockedSearchBarLayoutImpl
    // (imePadding). Ours: overlays fill the Fuju window even when the page has already shrunk.
    // Keep physical edges because the search can run in a different direction from the window.
    private void UpdateInsets(AppWindow window)
    {
        Edges safe = window.SafeAreaInsets.Resolve(window.Direction);
        Edges keyboard = window.KeyboardInsets.Resolve(window.Direction);
        var edges = new Edges(Math.Max(safe.Left, keyboard.Left), Math.Max(safe.Top, keyboard.Top),
            Math.Max(safe.Right, keyboard.Right), Math.Max(safe.Bottom, keyboard.Bottom));
        // Ours: a custom desktop title bar can still have system buttons. Only the expanded header
        // occupies that strip. Keep the extra width beyond the safe area, on its physical side.
        Edges controls = _form is MaterialSearchForm.FullScreen or MaterialSearchForm.Contained
            ? window.TitleBarInsets.Resolve(window.Direction)
            : default;
        var extra = new Edges(Math.Max(0, controls.Left - edges.Left), 0, Math.Max(0, controls.Right - edges.Right), 0);
        if (_safe == edges && _windowButtons == extra)
            return;
        _safe = edges;
        _windowButtons = extra;
        InvalidateLayout();
    }

    /// <summary>Runs once, on the first layout after it is set, when the field has bounds to be focused with.</summary>
    internal Action? FirstLayout { get; set; }

    /// <summary>The collapsed bounds the last layout placed everything from, in window coordinates.</summary>
    internal Rect LastAnchor { get; private set; }

    /// <summary>Lays out again, because the collapsed bar has moved.</summary>
    internal void Relayout() => InvalidateLayout();

    /// <summary>Takes the expansion's values and lays out again.</summary>
    /// <param name="raw">The progress as the spring has it, which may pass 0 and 1.</param>
    /// <param name="content">The content's fade, for the forms whose content fades on its own tween.</param>
    /// <param name="slide">How far the dropdown's content has slid in, from 0 to 1.</param>
    /// <param name="contentShown">Whether the dropdown is present at all.</param>
    internal void Update(float raw, float content, float slide, bool contentShown)
    {
        _raw = raw;
        float progress = Math.Clamp(raw, 0, 1);
        _contentShown = contentShown;
        _content.Slide = slide;
        _contentAlpha.Value = _form switch
        {
            // Source: SearchBar.kt, FullScreenSearchBarLayout: alpha = state.progress, or state.contentProgress when
            // contained; ExpandedDockedSearchBar's content has no alpha of its own.
            MaterialSearchForm.FullScreen => progress,
            MaterialSearchForm.Docked => 1,
            _ => Math.Clamp(content, 0, 1),
        };
        // Source: SearchBar.kt, FullScreenSearchBarLayout, animatedShape: SearchBarCornerRadius * (1 - progress).
        _corner.Value = MaterialSearchBarDefaults.DockedCorner * (1 - progress);
        _pane.Set(_form == MaterialSearchForm.FullScreen ? _corner.Peek()
            : _form == MaterialSearchForm.Docked ? MaterialSearchBarDefaults.DockedCorner : 0,
            _form == MaterialSearchForm.Contained ? progress : 1);
        _backdrop.Set(progress);
        InvalidateLayout();
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size window = constraints.Constrain(new Size(
            constraints.HasBoundedWidth ? constraints.MaxWidth : 0, constraints.HasBoundedHeight ? constraints.MaxHeight : 0));
        children[BackdropIndex].Measure(Constraints.Tight(window));
        children[BackdropIndex].Place(0, 0);

        // Ours: without a collapsed bar (a search shown on its own) it grows from where a bar at the top of the window
        // would stand, full width.
        Rect physical = _anchor() ?? new Rect(0, 0, window.Width, MaterialSearchBarDefaults.InputFieldHeight);
        LastAnchor = physical;
        // Placements are flow-relative, so the bar's window position is turned around under right-to-left.
        var bar = new Rect(IsRightToLeft ? window.Width - physical.Right : physical.X, physical.Y, physical.Width,
            physical.Height > 0 ? physical.Height : MaterialSearchBarDefaults.InputFieldHeight);
        float progress = Math.Clamp(_raw, 0, 1);

        if (_form is MaterialSearchForm.FullScreen or MaterialSearchForm.Contained)
            ArrangeFullScreen(children, window, bar, progress);
        else
            ArrangeDocked(children, window, bar);

        if (window.Width > 0 && window.Height > 0 && FirstLayout is { } first)
        {
            FirstLayout = null;
            first();
        }

        return window;
    }

    // Source: SearchBar.kt, FullScreenSearchBarLayout, without its predictive-back terms.
    private void ArrangeFullScreen(LayoutChildren children, Size window, Rect bar, float progress)
    {
        bool contained = _form == MaterialSearchForm.Contained;
        float width = contained ? window.Width : Lerp(bar.Width, window.Width, progress);
        float height = contained ? window.Height : Lerp(bar.Height, window.Height, progress);
        float x = contained ? 0 : Lerp(bar.X, 0, progress);
        float animatedY = Lerp(bar.Y, 0, progress);
        children[PaneIndex].Measure(Constraints.Tight(new Size(width, height)));
        children[PaneIndex].Place(x, contained ? 0 : animatedY);

        // The field's width and centre follow the spring itself (state.animatable.value), overshoot included; the rest
        // follows the progress held between 0 and 1.
        float inset = contained ? MaterialSearchBarDefaults.FullScreenContainedHorizontalPadding : 0;
        float fieldWidth = Math.Max(0, Lerp(bar.Width, width - (2 * inset), _raw));
        float centre = Lerp(bar.X + (bar.Width / 2), x + (width / 2), _raw);
        float start = IsRightToLeft ? _safe.Right : _safe.Left;
        float top = Lerp(0, _safe.Top + (contained
            ? MaterialSearchBarDefaults.ContainedVerticalPadding
            : MaterialSearchBarDefaults.VerticalPadding), progress);
        float bottom = contained
            ? MaterialSearchBarDefaults.VerticalPadding
            : Lerp(0, MaterialSearchBarDefaults.VerticalPadding, progress);
        float buttons = (IsRightToLeft ? _windowButtons.Right : _windowButtons.Left) * progress;
        float innerWidth = Math.Max(0, fieldWidth - _safe.Horizontal - _windowButtons.Horizontal * progress);
        children[HeaderIndex].Measure(Constraints.Tight(new Size(innerWidth, bar.Height)));
        children[HeaderIndex].Place(centre - (fieldWidth / 2) + start + buttons, animatedY + top);

        // Ours: the content is given the height that is left rather than up to it, so the results' own scrolling viewport
        // fills the surface the way a caller's fillMaxSize content does in the reference.
        float header = bar.Height + top + bottom;
        children[ContentIndex].Measure(Constraints.Tight(new Size(Math.Max(0, width - _safe.Horizontal),
            Math.Max(0, height - header - _safe.Bottom))));
        children[ContentIndex].Place(x + start, animatedY + header);
    }

    // Source: SearchBar.kt, DockedSearchBarLayoutImpl, and ExpandedDockedSearchBarImpl for where the popup stands.
    private void ArrangeDocked(LayoutChildren children, Size window, Rect bar)
    {
        bool gap = _form == MaterialSearchForm.DockedWithGap;
        float maxHeight = window.Height * (gap
            ? MaterialSearchBarDefaults.DropdownResultsMaxRatio
            : MaterialSearchBarDefaults.DockedResultsMaxRatio);
        float available = Math.Max(0, window.Height - _safe.Vertical);
        float width = Math.Min(bar.Width, Math.Max(0, window.Width - _safe.Horizontal));
        float limit = Math.Min(available, Lerp(bar.Height, maxHeight, Math.Max(0, _raw)));
        float minHeight = Math.Min(Math.Min(MaterialSearchBarDefaults.ResultsMinHeight, maxHeight), limit);
        children[HeaderIndex].Measure(Constraints.Tight(new Size(width, bar.Height)));

        // The dropdown hangs dockedDropdownGapSize under the field, inside the same height limit.
        float offset = gap ? MaterialSearchBarDefaults.DropdownGap : 0;
        float room = _contentShown ? Math.Max(0, limit - bar.Height - offset) : 0;
        Size content = children[ContentIndex].Measure(new Constraints(width, width, 0, room));
        float occupied = bar.Height + offset + content.Height;
        float height = Math.Clamp(occupied, minHeight, limit);
        children[PaneIndex].Measure(Constraints.Tight(new Size(width, height)));

        // Ours: a Fuju overlay has no popup window to keep it on screen. Move only as far as
        // needed for the visible surface to fit, ignoring a dropdown's transparent minimum height.
        float start = IsRightToLeft ? _safe.Right : _safe.Left;
        float x = Math.Clamp(bar.X, start, start + Math.Max(0, window.Width - _safe.Horizontal - width));
        float y = Math.Clamp(bar.Y, _safe.Top, _safe.Top + Math.Max(0, available - (gap ? occupied : height)));
        children[HeaderIndex].Place(x, y);
        children[ContentIndex].Place(x, y + bar.Height + offset);
        children[PaneIndex].Place(x, y);
    }

    /// <summary>The expanded surface itself: a fill in the container's colour and shape, and nothing else.</summary>
    private sealed class Pane(ColorToken color, bool paints) : Layout
    {
        private float _corner;
        private float _alpha = 1;

        internal void Set(float corner, float alpha)
        {
            if (_corner == corner && _alpha == alpha)
                return;
            _corner = corner;
            _alpha = alpha;
            InvalidatePaint();
        }

        // A press on the surface is the surface's, not the backdrop's behind it. A dropdown's transparent surface takes
        // none, so a press beside the dropdown reaches the scrim. Source: SearchBar.kt, ExpandedDockedSearchBarImpl: the
        // content is inside the scrim's clickable Box, and Surface.kt's Surface consumes no pointer input.
        protected override bool HitsContent(float x, float y) => paints;

        protected override void PaintContent(PaintContext context)
        {
            if (!paints || Bounds.Width <= 0 || Bounds.Height <= 0 || _alpha <= 0)
                return;
            Color fill = context.Theme.Get(color);
            context.FillQuad(new Rect(0, 0, Bounds.Width, Bounds.Height), fill.WithAlpha(fill.A * _alpha), default,
                default, new CornerRadii(_corner));
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints) =>
            constraints.Constrain(new Size(constraints.MaxWidth, constraints.MaxHeight));
    }

    /// <summary>What is behind the surface: it keeps the page from being pressed, and a press on it collapses the search.</summary>
    private sealed class Backdrop : Layout
    {
        private readonly bool _scrim;
        private float _progress;
        private bool _pressed;

        internal Backdrop(bool scrim, Action onDismiss)
        {
            _scrim = scrim;
            this.OnPointerPressed(e =>
            {
                _pressed = true;
                e.Handled = true;
                // Source: SearchBar.kt, ExpandedDockedSearchBarImpl: without a scrim the Popup dismisses on a press
                // outside it; the scrim is clickable, which is a press and its release.
                if (!_scrim)
                    onDismiss();
            });
            this.OnPointerReleased(e =>
            {
                bool clicked = _pressed && _scrim;
                _pressed = false;
                e.Handled = true;
                if (clicked)
                    onDismiss();
            });
            this.AccessibilityHidden();
        }

        internal void Set(float progress)
        {
            if (_progress == progress)
                return;
            _progress = progress;
            if (_scrim)
                InvalidatePaint();
        }

        protected override bool HitsContent(float x, float y) => true;

        protected override void PaintContent(PaintContext context)
        {
            if (!_scrim || _progress <= 0 || Bounds.Width <= 0 || Bounds.Height <= 0)
                return;
            // Source: SearchBar.kt, SearchBarDefaults.dockedDropdownScrimColor (ScrimTokens.ContainerColor at
            // ContainerOpacity) drawn with alpha = state.progress.
            Color scrim = context.Theme.Get(MaterialColors.Scrim);
            context.FillRect(new Rect(0, 0, Bounds.Width, Bounds.Height),
                scrim.WithAlpha(MaterialColors.ScrimOpacity * _progress));
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints) =>
            constraints.Constrain(new Size(constraints.MaxWidth, constraints.MaxHeight));
    }
}

/// <summary>
/// What an expanded search shows under its field: an optional divider and the results, which a dropdown slides in from
/// half their height above.
/// </summary>
internal sealed class MaterialSearchContent : Layout
{
    private readonly Node? _divider;
    private float _slide = 1;

    internal MaterialSearchContent(Node? divider, Node results)
    {
        _divider = divider;
        if (divider is not null)
            AddChild(divider);
        AddChild(results);
    }

    /// <summary>How far the results have slid in: 0 half their height up, 1 in place.</summary>
    internal float Slide
    {
        get => _slide;
        set
        {
            if (_slide == value)
                return;
            _slide = value;
            InvalidateLayout();
        }
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.MaxWidth;
        float used = 0;
        int results = 0;
        if (_divider is not null)
        {
            // Source: Divider.kt, HorizontalDivider: DividerDefaults.Thickness, 1 dp.
            used = Math.Min(1, constraints.MaxHeight);
            children[0].Measure(Constraints.Tight(new Size(width, used)));
            children[0].Place(0, 0);
            results = 1;
        }

        Size size = children[results].Measure(new Constraints(width, width,
            Math.Max(0, constraints.MinHeight - used), Math.Max(0, constraints.MaxHeight - used)));
        // Source: SearchBar.kt, DockedSearchBarLayout: slideIn and slideOut from and to (0, -height / 2).
        children[results].Place(0, used - ((1 - Math.Clamp(_slide, 0, 1)) * size.Height / 2));
        return constraints.Constrain(new Size(width, used + size.Height));
    }
}

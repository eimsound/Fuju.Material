using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;

namespace Fuju.Material;

/// <summary>Material 3 standard, small, large, and extended floating action buttons.</summary>
/// <remarks>Sizes, shapes, roles and elevation follow AndroidX Compose Material 3 1.5.0 FloatingActionButton.kt and FabBaselineTokens, FabSmallTokens, FabLargeTokens, and ExtendedFabPrimaryTokens at revision 919e948eaa351c590e7e6fc89d4014fad7a6e78c. Where FloatingActionButton.kt reads a value of its own instead of a token (the medium corner, the large icon size, the medium and large extended icon gaps), its value is used.</remarks>
public static class MaterialFab
{
    /// <summary>Container/content color roles for an icon FAB.</summary>
    public enum ColorPreset
    {
        /// <summary>Primary container and on-primary-container content.</summary>
        Primary,
        /// <summary>Secondary container and on-secondary-container content.</summary>
        Secondary,
        /// <summary>Tertiary container and on-tertiary-container content.</summary>
        Tertiary,
    }
    /// <summary>A standard 56 px icon FAB.</summary>
    internal static Node Standard(string name, VectorPath icon, Action onClick) => Icon(name, icon, onClick, 56, 24);
    /// <summary>An 80 px medium icon FAB with a 28 px icon.</summary>
    internal static Node Medium(string name, VectorPath icon, Action onClick) => Icon(name, icon, onClick, 80, 28);
    /// <summary>A standard icon FAB using the selected color preset.</summary>
    internal static Node Standard(string name, VectorPath icon, Action onClick, ColorPreset preset) => Icon(name, icon, onClick, 56, 24, preset);
    /// <summary>A small icon FAB using the selected color preset.</summary>
    internal static Node Small(string name, VectorPath icon, Action onClick, ColorPreset preset) => Icon(name, icon, onClick, 40, 24, preset);
    /// <summary>A medium icon FAB using the selected color preset.</summary>
    internal static Node Medium(string name, VectorPath icon, Action onClick, ColorPreset preset) => Icon(name, icon, onClick, 80, 28, preset);
    /// <summary>A large icon FAB using the selected color preset.</summary>
    // Source: FloatingActionButton.kt, FloatingActionButtonDefaults.LargeIconSize = 36.dp ("FabLargeTokens.IconSize is incorrect").
    internal static Node Large(string name, VectorPath icon, Action onClick, ColorPreset preset) => Icon(name, icon, onClick, 96, LargeIconSize, preset);
    /// <summary>A small 40 px icon FAB.</summary>
    internal static Node Small(string name, VectorPath icon, Action onClick) => Icon(name, icon, onClick, 40, 24);
    /// <summary>A large 96 px icon FAB.</summary>
    internal static Node Large(string name, VectorPath icon, Action onClick) => Icon(name, icon, onClick, 96, LargeIconSize);

    /// <summary>The icon side of a large FAB, in logical pixels: 36.</summary>
    /// <remarks>Source: FloatingActionButton.kt, FloatingActionButtonDefaults.LargeIconSize, which the component's code gives instead of FabLargeTokens.IconSize (32).</remarks>
    public const float LargeIconSize = 36;

    /// <summary>An extended FAB with a leading icon and visible label.</summary>
    internal static Node Extended(string label, VectorPath icon, Action onClick)
    {
        Validate(label, icon, onClick);
        Node content = new ExtendedContent(UI.Icon(icon).Width(24).Height(24), UI.Text(label).TextStyle(MaterialTypography.LabelLarge), 16, 12, 56, 20, minWidth: 80);
        return Build(label, content, onClick, 80, 56, 3);
    }

    /// <summary>An expressive Extended FAB with a leading icon and visible label.</summary>
    internal static Node Extended(string label, VectorPath icon, Action onClick, ExtendedFabSize size)
        => Extended(label, icon, onClick, size, static () => true);

    /// <summary>An observable expansion state suitable for controlling an Extended FAB.</summary>
    public sealed class ExtendedFabExpansion : Observable
    {
        private bool _expanded = true;
        /// <summary>Whether the label is expanded.</summary>
        public bool Expanded { get => Get(ref _expanded); set => Set(ref _expanded, value); }
    }

    /// <summary>An expressive Extended FAB controlled by observable expansion state.</summary>
    internal static Node Extended(string label, VectorPath icon, Action onClick, ExtendedFabSize size, ExtendedFabExpansion expansion)
    {
        ArgumentNullException.ThrowIfNull(expansion);
        return Extended(label, icon, onClick, size, () => expansion.Expanded);
    }

    /// <summary>An expressive Extended FAB whose label expands and collapses with the supplied state.</summary>
    /// <remarks><paramref name="expanded"/> must read observable state so changes can be tracked while mounted.</remarks>
    internal static Node Extended(string label, VectorPath icon, Action onClick, ExtendedFabSize size, Func<bool> expanded)
    {
        Validate(label, icon, onClick);
        ArgumentNullException.ThrowIfNull(expanded);
        (float height, float iconSize, float inset, float gap, float endInset, int styleIndex) = size switch
        {
            ExtendedFabSize.Small => (56, 24, 16, 8, 16, 3),
            // Source: FloatingActionButton.kt, MediumExtendedFabIconPadding = 12.dp and LargeExtendedFabIconPadding =
            // 16.dp ("ExtendedFab*Tokens.IconLabelSpace is incorrect"): the code's gaps, not the token files' 16 and 20.
            ExtendedFabSize.Medium => (80, 28, 26, 12, 26, 4),
            ExtendedFabSize.Large => (96, 32, 28, 16, 28, 5),
            _ => throw new ArgumentOutOfRangeException(nameof(size)),
        };
        var typography = size switch
        {
            ExtendedFabSize.Small => MaterialTypography.TitleMedium,
            ExtendedFabSize.Medium => MaterialTypography.TitleLarge,
            _ => MaterialTypography.HeadlineSmall,
        };
        Node content = new ExtendedContent(
            UI.Icon(icon).Width(iconSize).Height(iconSize),
            UI.Text(label).TextStyle(typography), inset, gap, height, endInset, expanded);
        return Build(label, content, onClick, height, height, styleIndex);
    }

    /// <summary>
    /// An icon FAB drawn as a polygon from <see cref="MaterialShapes"/> — or one of the caller's own — instead of a rounded
    /// square.
    /// </summary>
    /// <param name="name">The FAB's accessible name.</param>
    /// <param name="icon">The icon.</param>
    /// <param name="onClick">What activating it does.</param>
    /// <param name="shape">The polygon the FAB is drawn as; it is fitted to the FAB's square.</param>
    /// <param name="side">The FAB's side: 40 small, 56 standard, 80 medium, 96 large.</param>
    /// <param name="iconSide">The icon's side, which follows the FAB's size: 24, 28 medium, 36 large.</param>
    /// <param name="preset">The container and content roles.</param>
    /// <remarks>
    /// Ours: FloatingActionButton.kt shapes a FAB with a corner radius, so a FAB takes a polygon here only through this
    /// factory. Its ripple, state layer and focus ring are drawn inside the polygon, and its shadow is cast by it.
    /// </remarks>
    internal static Node Shaped(string name, VectorPath icon, Action onClick, MaterialPolygon shape, float side = 56,
        float iconSide = 24, ColorPreset preset = ColorPreset.Primary)
    {
        Validate(name, icon, onClick);
        ArgumentNullException.ThrowIfNull(shape);
        Node content = UI.Stack(UI.Icon(icon).Width(iconSide).Height(iconSide)).AlignItems(Align.Center);
        var surface = new FabShape(content, side, shape, preset);
        var ripple = new MaterialRipple(MaterialFabStyles.ContentFor(preset), MaterialCorners.Full)
        {
            DisabledFill = MaterialColors.OnSurface,
            DisabledFillOpacity = 0.10f,
            Polygon = () => shape,
        };
        var target = new FabTarget { HitPolygon = shape };
        Node visual = ripple.Wrap(surface, target);
        target.SetVisual(visual);
        surface.FollowState(target);
        target.AccessibleName(name).Clickable(onClick);
        target.Semantics(s => s.Role(SemanticRole.Button).Actions(SemanticActions.Click));
        new FabBehavior(target, visual, ripple).Attach();
        return target;
    }

    /// <summary>The container of a shaped FAB: its polygon, its elevation, and its content centred in the square.</summary>
    private sealed class FabShape : Layout
    {
        private readonly float _side;
        private readonly MaterialPolygon _shape;
        private readonly ColorPreset _preset;
        private readonly PathBuilder _path = new();
        private readonly MaterialShapeShadow _shadow = new(MaterialFabStyles.ShapedElevations);
        private Node? _source;

        internal FabShape(Node content, float side, MaterialPolygon shape, ColorPreset preset)
        {
            _side = side;
            _shape = shape;
            _preset = preset;
            AddChild(content);
            this.Style(MaterialFabStyles.Shaped(shape)).Foreground(MaterialFabStyles.ContentFor(preset));
        }

        /// <summary>Follows the FAB's interaction state: its style's disabled look, and its shadow's elevation.</summary>
        internal void FollowState(Node source)
        {
            _source = source;
            this.InteractionStateFrom(source);
        }

        protected override void OnStateSourceChanged()
        {
            base.OnStateSourceChanged();
            if (_source is { } source)
                _shadow.Update(IsEffectivelyEnabled, source.IsHovered, source.IsFocusVisible, source.IsPressed);
        }

        protected override void OnMount() => _shadow.Mount(this);

        protected override void OnUnmount() => _shadow.Unmount();

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size size = constraints.Constrain(new Size(_side, _side));
            for (int i = 0; i < children.Count; i++)
            {
                Size content = children[i].Measure(Constraints.Loose(size));
                children[i].Place((size.Width - content.Width) / 2, (size.Height - content.Height) / 2);
            }

            return size;
        }

        protected override void PaintContent(PaintContext context)
        {
            Size size = Bounds.Size;
            if (!(size.Width > 0) || !(size.Height > 0))
                return;
            _path.Clear();
            _shadow.Paint(context, _shape, size);
            _shape.AddTo(_path, new Rect(0, 0, size.Width, size.Height));
            context.FillPath(_path, default, 1, context.Theme.Get(MaterialFabStyles.ContainerFor(_preset)));
        }
    }

    private static Node Icon(string name, VectorPath icon, Action onClick, float side, float iconSide)
        => Icon(name, icon, onClick, side, iconSide, ColorPreset.Primary);

    private static Node Icon(string name, VectorPath icon, Action onClick, float side, float iconSide, ColorPreset preset)
    {
        Validate(name, icon, onClick);
        Node content = UI.Stack(UI.Icon(icon).Width(iconSide).Height(iconSide)).AlignItems(Align.Center);
        int styleIndex = side switch { 40 => 1, 56 => 0, 80 => 6, _ => 2 };
        return Build(name, content, onClick, side, side, styleIndex, preset);
    }

    private static void Validate(string name, VectorPath icon, Action onClick)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("An accessible name is required for a FAB.", nameof(name));
        }
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(onClick);
    }

    private static Node Build(string name, Node content, Action onClick, float width, float height, int styleIndex, ColorPreset preset = ColorPreset.Primary)
    {
        Node body = UI.Stack(content).MinWidth(width).MinHeight(height).AlignItems(Align.Center)
            .Style(MaterialFabStyles.For(styleIndex, preset));
        body.ClipsContent = true;
        var ripple = new MaterialRipple(MaterialFabStyles.ContentFor(preset), MaterialFabStyles.ShapeFor(styleIndex))
        {
            DisabledFill = MaterialColors.OnSurface,
            DisabledFillOpacity = 0.10f,
        };
        var target = new FabTarget();
        Node visual = ripple.Wrap(body, target);
        target.SetVisual(visual);
        body.InteractionStateFrom(target);
        target.AccessibleName(name).Clickable(onClick);
        target.Semantics(s => s.Role(SemanticRole.Button).Actions(SemanticActions.Click));
        var behavior = new FabBehavior(target, visual, ripple);
        behavior.Attach();
        return target;
    }

    private sealed class FabTarget : Layout
    {
        private Node? _visual;
        public Point PressOrigin { get; set; }
        public bool HasPressOrigin { get; set; }
        public void SetVisual(Node visual) { _visual = visual; AddChild(visual); }

        /// <summary>
        /// A shaped FAB's polygon: a point inside the drawn FAB's box but past the polygon is not the FAB's, as a clipped
        /// Surface's is not. A target larger than the FAB keeps the rest of its area, as minimumInteractiveComponentSize does.
        /// </summary>
        internal MaterialPolygon? HitPolygon { get; init; }

        protected override bool HitsContent(float x, float y)
        {
            if (HitPolygon is not { } polygon || _visual is null)
                return true;
            Rect visual = _visual.Bounds;
            if (!visual.Contains(new Point(x, y)))
                return true;
            return polygon.Contains(new Point(x - visual.X, y - visual.Y), visual.Size);
        }
        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size drawn = default;
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                if (ReferenceEquals(child.Node, _visual))
                {
                    drawn = child.Measure(constraints);
                }
            }
            float targetWidth = MathF.Max(MaterialButton.TouchTargetSize, drawn.Width);
            float targetHeight = MathF.Max(MaterialButton.TouchTargetSize, drawn.Height);
            Size target = constraints.Constrain(new Size(targetWidth, targetHeight));
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                if (ReferenceEquals(child.Node, _visual))
                {
                    child.Place((target.Width - drawn.Width) / 2, (target.Height - drawn.Height) / 2);
                }
            }
            return target;
        }
    }

    /// <summary>Expressive Extended FAB dimensions.</summary>
    public enum ExtendedFabSize
    {
        /// <summary>56 px high, with a 24 px icon.</summary>
        Small,
        /// <summary>80 px high, with a 28 px icon.</summary>
        Medium,
        /// <summary>96 px high, with a 32 px icon.</summary>
        Large,
    }

    private sealed class ExtendedContent : Layout
    {
        private readonly Node _icon;
        private readonly Node _text;
        private readonly float _inset, _gap, _height, _endInset;
        private Animated<float>? _widthProgress;
        private Animated<float>? _labelAlpha;
        private float _widthValue = 1, _alphaValue = 1;
        private bool _expanded;
        private readonly Func<bool>? _expandedSource;
        private Effect? _expandedEffect, _widthEffect, _alphaEffect;

        public ExtendedContent(Node icon, Node text, float inset, float gap, float height, float endInset, Func<bool>? expanded = null, float minWidth = 0)
        {
            _icon = icon;
            _text = text;
            _inset = inset; _gap = gap; _height = height; _endInset = endInset; _minWidth = minWidth;
            AddChild(icon);
            AddChild(text);
            _expandedSource = expanded;
        }

        private readonly float _minWidth;

        protected override void OnMount()
        {
            if (_expandedSource is null || _widthProgress is not null)
            {
                return;
            }
            _expanded = _expandedSource();
            _widthValue = _alphaValue = _expanded ? 1 : 0;
            _text.Opacity(_alphaValue);
            _widthProgress = Animated.Create(_widthValue, WindowHost?.Clock);
            _labelAlpha = Animated.Create(_alphaValue, WindowHost?.Clock);
            _expandedEffect = Effect.Start(() => SetExpanded(_expandedSource()));
            _widthEffect = Effect.Start(() => { _widthValue = _widthProgress.Value; InvalidateLayout(); });
            _alphaEffect = Effect.Start(() => { _alphaValue = _labelAlpha.Value; _text.Opacity(_alphaValue); });
        }

        protected override void OnUnmount()
        {
            _expandedEffect?.Dispose(); _expandedEffect = null;
            _widthEffect?.Dispose(); _widthEffect = null;
            _alphaEffect?.Dispose(); _alphaEffect = null;
            _widthProgress?.Stop(); _widthProgress = null;
            _labelAlpha?.Stop(); _labelAlpha = null;
        }

        private void SetExpanded(bool expanded)
        {
            if (_expanded == expanded)
            {
                return;
            }
            _expanded = expanded;
            float target = expanded ? 1 : 0;
            if (_widthProgress is null || _labelAlpha is null)
            {
                _widthValue = _alphaValue = target;
                InvalidateLayout(); InvalidatePaint();
                return;
            }
            if (WindowHost?.Clock.ReducesMotion == true)
            {
                _widthProgress!.SnapTo(target);
                _labelAlpha!.SnapTo(target);
            }
            else
            {
                _ = _widthProgress!.AnimateTo(target, MaterialMotionTokens.SpatialFast.At(this));
                _ = _labelAlpha!.AnimateTo(target, MaterialMotionTokens.EffectsFast.At(this));
            }
            InvalidateLayout();
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size iconSize = default;
            Size textSize = default;
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                if (ReferenceEquals(child.Node, _icon))
                {
                    iconSize = child.Measure(constraints);
                }
            }
            float availableLabelWidth = float.IsPositiveInfinity(constraints.MaxWidth)
                ? float.PositiveInfinity
                : MathF.Max(0, constraints.MaxWidth - _inset - iconSize.Width - _gap - _endInset);
            Constraints textConstraints = new(0, availableLabelWidth, 0, constraints.MaxHeight);
            for (int i = 0; i < children.Count; i++)
                if (ReferenceEquals(children[i].Node, _text))
                {
                    textSize = children[i].Measure(textConstraints);
                }
            float progress = _widthProgress?.Value ?? _widthValue;
            float expandedWidth = MathF.Max(MathF.Max(_height, _minWidth), _inset + iconSize.Width + _gap + textSize.Width + _endInset);
            Size size = constraints.Constrain(new Size(
                MathF.Max(MathF.Max(_height, _minWidth), MathF.Max(_height, _minWidth) + (expandedWidth - MathF.Max(_height, _minWidth)) * progress),
                MathF.Max(_height, MathF.Max(iconSize.Height, textSize.Height))));
            // LayoutChild.Place uses logical start coordinates and mirrors them for RTL.
            float iconX = _inset + ((_height - iconSize.Width) / 2 - _inset) * (1 - progress);
            float textX = _inset + iconSize.Width + _gap;
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                if (ReferenceEquals(child.Node, _icon))
                {
                    child.Place(iconX, (size.Height - iconSize.Height) / 2);
                }
                else if (ReferenceEquals(child.Node, _text))
                {
                    child.Place(textX, (size.Height - textSize.Height) / 2);
                }
            }
            return size;
        }

    }

    private sealed class FabBehavior(FabTarget root, Node visual, MaterialRipple ripple)
    {
        private bool _pressed;
        private bool _keyboardPress;

        public void Attach()
        {
            root.OnPointerPressed(OnPointerPressed);
            root.OnKeyDown(OnKeyDown);
            root.OnKeyUp(OnKeyUp);
            root.AddInteractionFollower(new StateObserver(this));
        }

        private void OnPointerPressed(PointerEventArgs e)
        {
            if (e.Handled || e.Button != PointerButton.Primary)
            {
                return;
            }
            root.PressOrigin = new Point(e.Position.X - visual.Bounds.X, e.Position.Y - visual.Bounds.Y);
            root.HasPressOrigin = true;
        }

        private void OnKeyDown(KeyEventArgs e)
        {
            if (e.Handled || e.IsRepeat || e.Target != root ||
                (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0) return;
            if (e.Key == Fuju.Key.Space || e.Key == Fuju.Key.Enter)
            {
                _keyboardPress = true;
            }
        }

        private void OnKeyUp(KeyEventArgs e)
        {
            if (e.Target == root && (e.Key == Fuju.Key.Space || e.Key == Fuju.Key.Enter))
            {
                _keyboardPress = false;
            }
        }

        private void OnInteractionChanged()
        {
            bool pressed = root.IsEffectivelyEnabled && root.IsPressed;
            if (pressed == _pressed)
            {
                return;
            }
            if (pressed)
            {
                _pressed = true;
                Point origin = _keyboardPress || !root.HasPressOrigin
                    ? new Point(visual.Bounds.Width / 2, visual.Bounds.Height / 2)
                    : root.PressOrigin;
                root.HasPressOrigin = false;
                _keyboardPress = false;
                ripple.Press(origin);
            }
            else
            {
                _pressed = false;
                root.HasPressOrigin = false;
                _keyboardPress = false;
                if (root.IsEffectivelyEnabled)
                {
                    ripple.Release();
                }
                else ripple.Cancel();
            }
        }

        private sealed class StateObserver(FabBehavior owner) : Node
        {
            protected override void OnStateSourceChanged() => owner.OnInteractionChanged();
        }
    }
}

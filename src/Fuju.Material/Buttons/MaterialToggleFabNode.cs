using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A floating toggle with a fixed outer slot and a button that changes shape, size, icon and colour.</summary>
/// <remarks>Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButton and ToggleFloatingActionButtonDefaults.</remarks>
public sealed class MaterialToggleFabNode : Layout
{
    private readonly FabToggle _toggle;
    private readonly Align _horizontal, _vertical;
    private Effect? _follow;

    internal MaterialToggleFabNode(Func<bool> isChecked, Action<bool> onCheckedChange, string name,
        VectorPath icon, VectorPath checkedIcon, MaterialFabMenuSize size, ColorToken? containerColor,
        ColorToken? checkedContainerColor, Align horizontalAlignment, Align verticalAlignment)
    {
        if (horizontalAlignment is not (Align.Start or Align.Center or Align.End))
            throw new ArgumentOutOfRangeException(nameof(horizontalAlignment));
        if (verticalAlignment is not (Align.Start or Align.Center or Align.End))
            throw new ArgumentOutOfRangeException(nameof(verticalAlignment));
        _horizontal = horizontalAlignment;
        _vertical = verticalAlignment;
        _toggle = new FabToggle(isChecked, onCheckedChange, name, icon, checkedIcon, size, false,
            containerColor, checkedContainerColor);
        AddChild(Button);
    }

    /// <summary>The focusable button, smaller than the slot when a medium or large toggle is checked.</summary>
    public Node Button => _toggle.Button;

    /// <summary>The spring's progress from unchecked (0) to checked (1). It may overshoot.</summary>
    public float CheckedProgress => _toggle.CheckedProgress;

    /// <inheritdoc/>
    protected override void OnMount()
    {
        _toggle.Mount(WindowHost?.Clock);
        _follow = Effect.Start(_toggle.Update);
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _follow?.Dispose();
        _follow = null;
        _toggle.Unmount();
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButton. The outer Box keeps initialSize
        // while the inner container changes size. Fuju mirrors placement in a right-to-left layout.
        Size slot = constraints.Constrain(new Size(_toggle.InitialSize, _toggle.InitialSize));
        if (children.Count != 0)
        {
            Size button = children[0].Measure(new Constraints(0, slot.Width, 0, slot.Height));
            children[0].Place(Offset(_horizontal, slot.Width - button.Width), Offset(_vertical, slot.Height - button.Height));
        }
        return slot;

        static float Offset(Align alignment, float room) => alignment switch
        {
            Align.Center => room / 2,
            Align.End => room,
            _ => 0,
        };
    }
}

// Ours: the standalone host and the menu each reserve the original slot. The focusable button stays
// a direct child of its host, including when it changes size or the menu replaces the action list.
internal sealed class FabToggle
{
    private readonly Func<bool> _isChecked;
    private readonly Action<bool> _changed;
    private readonly VectorPath _openIcon, _closeIcon;
    private readonly float _initialCorner, _initialIcon;
    private readonly ColorToken _fill, _checkedFill, _ink, _checkedInk;
    private readonly Signal<float> _checked;
    private Animated<float>? _spring;
    private Effect? _motion;

    internal FabToggle(Func<bool> isChecked, Action<bool> onCheckedChange, string name,
        VectorPath icon, VectorPath checkedIcon, MaterialFabMenuSize size, bool menu,
        ColorToken? containerColor = null, ColorToken? checkedContainerColor = null)
    {
        ArgumentNullException.ThrowIfNull(isChecked);
        ArgumentNullException.ThrowIfNull(onCheckedChange);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(checkedIcon);
        if (!Enum.IsDefined(size))
            throw new ArgumentOutOfRangeException(nameof(size));
        // Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButtonDefaults.containerSize, containerSizeMedium and
        // containerSizeLarge (FabInitialSize, FabMediumInitialSize and FabLargeInitialSize: FabBaselineTokens,
        // FabMediumTokens and FabLargeTokens.ContainerHeight), containerCornerRadius and its Medium and Large forms
        // (FabInitialCornerRadius 16, FabMediumInitialCornerRadius 20, FabLargeInitialCornerRadius 28), and iconSize and
        // its forms (FabBaselineTokens.IconSize 24, FabMediumTokens.IconSize 28, FabLargeInitialIconSize 36).
        (InitialSize, _initialCorner, _initialIcon) = size switch
        {
            MaterialFabMenuSize.Medium => (80f, 20f, 28f),
            MaterialFabMenuSize.Large => (96f, 28f, 36f),
            _ => (56f, 16f, 24f),
        };
        _isChecked = isChecked;
        _changed = onCheckedChange;
        _openIcon = icon;
        _closeIcon = checkedIcon;
        _fill = containerColor ?? MaterialColors.PrimaryContainer;
        _checkedFill = checkedContainerColor ?? MaterialColors.Primary;
        _ink = Ink(_fill, MaterialColors.OnPrimaryContainer);
        _checkedInk = Ink(_checkedFill, MaterialColors.OnPrimary);
        _checked = new Signal<float>(isChecked() ? 1 : 0);
        Button = CreateToggle(name, menu);

        // Ours: pair custom container roles with their content roles. An unpaired role keeps the default tint.
        static ColorToken Ink(ColorToken fill, ColorToken fallback)
        {
            ColorToken content = MaterialSurface.ContentColorFor(fill);
            return content.IsDefined ? content : fallback;
        }
    }

    internal Node Button { get; }

    internal float CheckedProgress => _checked.Value;

    internal float InitialSize { get; }

    private void ToggleState()
    {
        _changed(!_isChecked());
        Button.Focus();
    }

    internal void Mount(AnimationClock? clock)
    {
        var spring = Animated.Create(_isChecked() ? 1f : 0f, clock);
        _spring = spring;
        _motion = Effect.Start(() => _checked.Value = spring.Value);
    }

    internal void Update()
    {
        // Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButton uses FastSpatial for checkedProgress.
        float target = _isChecked() ? 1 : 0;
        Button.InvalidateSemantics();
        if (_spring is { } spring && Button.WindowHost is { IsShowing: true } host && !host.Clock.ReducesMotion)
            _ = spring.AnimateTo(target, MaterialMotionTokens.SpatialFast.At(Button));
        else
        {
            _spring?.SnapTo(target);
            _checked.Value = target;
        }
    }

    internal void Unmount()
    {
        _motion?.Dispose();
        _motion = null;
        _spring?.Stop();
        _spring = null;
        _checked.Value = _isChecked() ? 1 : 0;
    }

    /// <summary>The size of the open toggle, whatever size it has closed.</summary>
    // Source: FloatingActionButtonMenu.kt, FabFinalSize (FabMenuBaselineTokens.CloseButtonContainerHeight).
    private const float FinalToggleSize = 56;

    // Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButtonDefaults.containerSize: lerp(initialSize, FabFinalSize).
    private float ToggleSide(float progress) => MathF.Max(0, MaterialMath.Lerp(InitialSize, FinalToggleSize, progress));

    // Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButtonDefaults.containerCornerRadius: lerp(the initial
    // radius, FabFinalCornerRadius), which is FabFinalSize / 2.
    private float ToggleCorner(float progress) => MaterialMath.Lerp(_initialCorner, FinalToggleSize / 2, progress);

    // Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButtonDefaults.iconSize: lerp(the initial icon size,
    // FabFinalIconSize), which is FabMenuBaselineTokens.CloseButtonIconSize, 20.
    private float ToggleIconSize(float progress) => MaterialMath.Lerp(_initialIcon, 20, progress);

    private Node CreateToggle(string name, bool menu)
    {
        // Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButton: the container is laid out at
        // containerSize(checkedProgress) on both axes.
        Node content = Canvas(PaintToggle).Width(() => ToggleSide(_checked.Value)).Height(() => ToggleSide(_checked.Value));
        // Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButton: the indication is ripple(radius, focusRingShape)
        // with no colour, which is the content colour around the button and not the icon's animated tint; its
        // container clips it to the animated shape. The radius is fabRippleRadius, half the diagonal of the closed size.
        var ripple = new MaterialRipple(MaterialColors.OnSurface)
        {
            Shape = () => new CornerRadii(ToggleCorner(_checked.Value)),
            ContentColorSource = static () => default,
            Radius = MathF.Sqrt(2) * InitialSize / 2,
        };
        Node toggle = ripple.Wrap(content)
            .Style(MaterialFabMenuStyles.Toggle)
            .CornerRadius(() => new CornerRadii(ToggleCorner(_checked.Value)))
            .AccessibleName(name).Clickable(ToggleState);
        toggle.ClipsContent = true;
        // Ours: Compose's toggleable gives the button a checked state; a button that opens a menu is described here
        // as one, with its expanded state.
        if (menu)
            toggle.Semantics(s => s.Role(SemanticRole.Button).Actions(SemanticActions.Click)
                .Expanded(_isChecked()).HasPopup(PopupKind.Menu));
        else
            toggle.Semantics(s => s.Role(SemanticRole.Button).Actions(SemanticActions.Click).Toggled(_isChecked()));
        return toggle;
    }

    private void PaintToggle(CanvasContext canvas)
    {
        float progress = _checked.Value;
        // Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButtonDefaults.containerColor (primaryContainer to
        // primary), containerCornerRadius and iconColor (onPrimaryContainer to onPrimary), each lerp(Color, Color,
        // progress): ui-graphics' Color.kt mixes in Oklab and holds the fraction between 0 and 1, so the colours stay at
        // their ends while the spring is past them.
        Color container = MaterialOklab.Lerp(canvas.Resolve(_fill), canvas.Resolve(_checkedFill), progress);
        Color tint = MaterialOklab.Lerp(canvas.Resolve(_ink), canvas.Resolve(_checkedInk), progress);
        Size size = canvas.Size;
        canvas.FillRoundedRect(new Rect(0, 0, size.Width, size.Height), new CornerRadii(ToggleCorner(progress)), container);

        // Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButton's content: "typically an Icon that switches
        // from an Add to a Close sign at 50% checked progress". The button itself takes any content.
        VectorPath icon = progress > 0.5f ? _closeIcon : _openIcon;
        Rect box = icon.ViewBox;
        if (box.Width <= 0 || box.Height <= 0)
            return;
        // Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButtonDefaults.animateIcon: the icon is measured
        // at the animated size, and the button centres it.
        float side = MathF.Max(0, ToggleIconSize(progress));
        float scale = side / MathF.Max(box.Width, box.Height);
        var origin = new Point((size.Width - box.Width * scale) / 2 - box.X * scale,
            (size.Height - box.Height * scale) / 2 - box.Y * scale);
        canvas.FillPath(icon, tint, origin, scale);
    }
}

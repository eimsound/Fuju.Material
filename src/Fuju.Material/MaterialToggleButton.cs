using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>
/// A Material 3 Expressive toggle button: presses like a button, keeps a checked state, and morphs its container between
/// the unselected circle and the checked square corner.
/// </summary>
/// <remarks>
/// Built on the same foundation as every other Material control — the shared <see cref="MaterialButtonMetrics"/> sizes,
/// the shared <see cref="MaterialRipple"/> press indication and focus ring, the state-layer opacities and the motion
/// tokens — so a toggle anywhere in the package behaves and reads like the rest.
/// Source: androidx.compose.material3 1.5.0 ToggleButton.kt and ToggleButtonDefaults; its unselected container is
/// <c>FilledButtonTokens.UnselectedContainerColor</c> (surface container) and its checked container and labels are the
/// primary pair; its shapes are <c>ContainerShapeRound</c> (full), <c>PressedContainerShape</c> (corner small) and
/// <c>SelectedContainerShapeSquare</c> (corner medium), which are the button sizes' own corner values.
/// </remarks>
public static class MaterialToggleButton
{
    /// <summary>Creates a toggle button with a label and an optional leading icon.</summary>
    /// <param name="isChecked">Reads the checked state; tracked.</param>
    /// <param name="onCheckedChange">Called with the new state when the button is activated.</param>
    /// <param name="label">The label.</param>
    /// <param name="size">The button size, from the shared button sizes.</param>
    /// <param name="icon">An optional leading icon.</param>
    /// <param name="name">The accessible name; defaults to <paramref name="label"/>.</param>
    /// <param name="height">A height other than the size's own, for a control that gives its toggles a bespoke height.</param>
    /// <param name="labelStyle">A label style other than the size's own; tracked when it reads state.</param>
    public static Node Create(Func<bool> isChecked, Action<bool> onCheckedChange, string label,
        MaterialButtonSize size = MaterialButtonSize.Small, VectorPath? icon = null, string? name = null,
        float? height = null, Func<TextStyleToken>? labelStyle = null)
    {
        ArgumentNullException.ThrowIfNull(isChecked);
        ArgumentNullException.ThrowIfNull(onCheckedChange);
        ArgumentNullException.ThrowIfNull(label);
        MaterialButtonMetrics metrics = MaterialButtonMetrics.For(size);
        TextNode text = UI.Text(label).TextStyle(labelStyle ?? (() => metrics.TextStyle)).MaxLines(1);
        RowLayout content = icon is null
            ? UI.Row(text)
            : UI.Row(UI.Icon(icon).Width(metrics.IconSize).Height(metrics.IconSize), text).Gap(metrics.IconGap);
        content.AlignItems(Align.Center).Justify(Justify.Center)
            .Padding(new Insets(metrics.HorizontalInset, metrics.VerticalInset))
            .MinHeight(height ?? metrics.Height);
        return Build(content, isChecked, onCheckedChange, size, name ?? label, height ?? metrics.Height);
    }

    /// <summary>Creates a toggle button around content of the caller's own, such as a clock's hour and minute readout.</summary>
    /// <param name="content">The content, laid out inside the container.</param>
    /// <param name="isChecked">Reads the checked state; tracked.</param>
    /// <param name="onCheckedChange">Called with the new state when the button is activated.</param>
    /// <param name="size">The button size, from the shared button sizes.</param>
    /// <param name="name">The accessible name.</param>
    /// <param name="height">The container height; the size's own when omitted.</param>
    public static Node Create(Node content, Func<bool> isChecked, Action<bool> onCheckedChange,
        MaterialButtonSize size = MaterialButtonSize.Small, string? name = null, float? height = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(isChecked);
        ArgumentNullException.ThrowIfNull(onCheckedChange);
        MaterialButtonMetrics metrics = MaterialButtonMetrics.For(size);
        return Build(content, isChecked, onCheckedChange, size, name, height ?? metrics.Height);
    }

    private static Node Build(Node content, Func<bool> isChecked, Action<bool> onCheckedChange,
        MaterialButtonSize size, string? name, float height)
    {
        MaterialButtonMetrics metrics = MaterialButtonMetrics.For(size);
        var ripple = new MaterialRipple(MaterialToggleButtonStyles.Content(isChecked()))
        {
            ContentColorSource = () => MaterialToggleButtonStyles.Content(isChecked()),
            DisabledFill = MaterialColors.OnSurface,
            DisabledFillOpacity = MaterialStateLayer.DisabledContainer,
        };

        var target = new Target();
        Node visual = ripple.Wrap(content, target)
            .Style(() => MaterialToggleButtonStyles.For(size, height, isChecked()));
        target.SetVisual(visual);
        target.Checkable(isChecked, onCheckedChange).Role(SemanticRole.Button);
        if (name is not null)
            target.AccessibleName(name);
        return target;
    }

    /// <summary>The clickable, focusable target: the container centred in a square at least 48 pixels on each side.</summary>
    private sealed class Target : Layout
    {
        private Node? _visual;

        internal void SetVisual(Node visual)
        {
            _visual = visual;
            AddChild(visual);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size visual = default;
            for (int i = 0; i < children.Count; i++)
            {
                if (!ReferenceEquals(children[i].Node, _visual))
                    continue;
                visual = children[i].Measure(constraints);
                children[i].Place(0, 0);
            }

            Size own = constraints.Constrain(new Size(
                MathF.Max(visual.Width, MaterialButton.TouchTargetSize),
                MathF.Max(visual.Height, MaterialButton.TouchTargetSize)));
            if (_visual is { } node && children.Count > 0)
            {
                for (int i = 0; i < children.Count; i++)
                    if (ReferenceEquals(children[i].Node, node))
                        children[i].Place((own.Width - visual.Width) / 2, (own.Height - visual.Height) / 2);
            }

            return own;
        }
    }
}

/// <summary>The toggle button's container and content in each state, from ToggleButtonDefaults.</summary>
public static class MaterialToggleButtonStyles
{
    // Source: ToggleButtonDefaults.colors, FilledButtonTokens.UnselectedContainerColor and SelectedContainerColor, with
    // the shared disabled container and label opacities; the shapes come from the button size's own corner values.
    private static readonly Dictionary<(bool Checked, int Height, int State), Style> s_byShape = [];

    /// <summary>
    /// The container style of a state: the surface container role with on-surface content unchecked, the primary pair
    /// checked, the size's own square corner when checked and half the height when not, and the pressed corner while
    /// pressed. The corner radii morph on <see cref="MaterialMotion.SpatialFast"/>, as ToggleButton's animated shape does;
    /// the colours swap at once, as the reference's do.
    /// </summary>
    public static Style For(MaterialButtonSize size, float height, bool isChecked)
    {
        MaterialButtonMetrics metrics = MaterialButtonMetrics.For(size);
        return StyleFor(isChecked, metrics, height);
    }

    private static Style StyleFor(bool isChecked, MaterialButtonMetrics metrics, float height)
    {
        int h = (int)MathF.Round(height);
        if (s_byShape.TryGetValue((isChecked, h, 0), out Style? rest))
            return rest;
        float unselected = MathF.Min(height, height) / 2;
        Style built = new Style()
            .Background(isChecked ? MaterialColors.Primary : MaterialColors.SurfaceContainer)
            .Foreground(isChecked ? MaterialColors.OnPrimary : MaterialColors.OnSurface)
            .CornerRadius(isChecked ? metrics.SquareCorner : unselected)
            .Transition(StyleProperties.CornerRadii, MaterialMotion.SpatialFast)
            .Pressed(s => s.CornerRadius(metrics.PressedCorner).Transition(StyleProperties.CornerRadii, MaterialMotion.SpatialFast))
            .Disabled(static s => s.Opacity(MaterialStateLayer.Disabled))
            .FocusVisible(static s => s.FocusVisual());
        s_byShape[(isChecked, h, 0)] = Freeze(built);
        return built;
    }

    /// <summary>The content colour of a state, which the shared ripple draws its state layer and ripple in.</summary>
    public static ColorToken Content(bool isChecked) => isChecked ? MaterialColors.OnPrimary : MaterialColors.OnSurface;

    private static Style Freeze(Style style)
    {
        style.Freeze();
        return style;
    }
}

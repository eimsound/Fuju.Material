using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <remarks>
/// The shape springs between the corners the look names on <see cref="MaterialMotionTokens.SpatialFast"/>, as
/// <c>ToggleButton.kt</c>'s <c>rememberAnimatedShape</c> does. The container colour crosses over on
/// <see cref="MaterialMotionTokens.EffectsDefault"/> instead of swapping: the reference hands the colour straight to its
/// Surface, which reads as a flash, and a deliberate deviation smooths it into a change of state.
/// </remarks>
/// <summary>
/// A Material 3 Expressive toggle button: presses like a button, keeps a checked state, and morphs its container between
/// the unselected circle and the checked square corner. The reference's base for the toggle-shaped parts of its own
/// complex controls, and this package's.
/// </summary>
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
    /// <param name="look">The container roles and corners, when they are not <see cref="MaterialToggleButtonStyles.Look"/>'s.</param>
    /// <param name="role">The accessibility role, a check box as ToggleButton.kt sets.</param>
    /// <param name="visualAlignment">Where the container sits in its at-least-48-pixel target.</param>
    internal static Node Create(Func<bool> isChecked, Action<bool> onCheckedChange, string label,
        MaterialButtonSize size = MaterialButtonSize.Small, VectorPath? icon = null, string? name = null,
        float? height = null, Func<TextStyleToken>? labelStyle = null, MaterialToggleButtonLook? look = null,
        SemanticRole role = SemanticRole.CheckBox, Align visualAlignment = Align.Center)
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
        return Build(content, isChecked, onCheckedChange, size, name ?? label, height ?? metrics.Height, look, role, visualAlignment);
    }

    /// <summary>Creates a toggle button around content of the caller's own, such as a clock's hour and minute readout.</summary>
    /// <param name="content">The content, laid out inside the container.</param>
    /// <param name="isChecked">Reads the checked state; tracked.</param>
    /// <param name="onCheckedChange">Called with the new state when the button is activated.</param>
    /// <param name="size">The button size, from the shared button sizes.</param>
    /// <param name="name">The accessible name.</param>
    /// <param name="height">The container height; the size's own when omitted.</param>
    /// <param name="look">The container roles and corners, when they are not <see cref="MaterialToggleButtonStyles.Look"/>'s.</param>
    /// <param name="role">The accessibility role, a check box as ToggleButton.kt sets.</param>
    /// <param name="visualAlignment">Where the container sits in its at-least-48-pixel target.</param>
    internal static Node Create(Node content, Func<bool> isChecked, Action<bool> onCheckedChange,
        MaterialButtonSize size = MaterialButtonSize.Small, string? name = null, float? height = null,
        MaterialToggleButtonLook? look = null, SemanticRole role = SemanticRole.CheckBox, Align visualAlignment = Align.Center)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(isChecked);
        ArgumentNullException.ThrowIfNull(onCheckedChange);
        MaterialButtonMetrics metrics = MaterialButtonMetrics.For(size);
        return Build(content, isChecked, onCheckedChange, size, name, height ?? metrics.Height, look, role, visualAlignment);
    }

    private static Node Build(Node content, Func<bool> isChecked, Action<bool> onCheckedChange,
        MaterialButtonSize size, string? name, float height, MaterialToggleButtonLook? lookOverride, SemanticRole role,
        Align visualAlignment)
    {
        MaterialToggleButtonLook look = lookOverride ?? MaterialToggleButtonStyles.Look(size, height);
        var target = new Target(visualAlignment);
        var pill = new MaterialTogglePill(content, isChecked, look, target);
        // The indication is clipped to the checked shape the pill settles into: a bare Full clip would round the state
        // layer into a stadium and hide the shape morph underneath it.
        var ripple = new MaterialRipple(look.UncheckedContent, new CornerRadii(look.CheckedCorner))
        {
            ContentColorSource = () => isChecked() ? look.CheckedContent : look.UncheckedContent,
            Polygon = look.Shape is null ? null : () => look.Shape,
            DisabledFill = MaterialColors.OnSurface,
            DisabledFillOpacity = MaterialStateLayer.DisabledContainer,
            // ToggleButton.kt hands its Surface the animated shape, so the press indication morphs with the container
            // instead of keeping a corner the pill has already left behind.
            Shape = () => new CornerRadii(pill.CurrentCorner),
        };
        // Source: ToggleButton.kt: `elevation = ToggleButtonDefaults.elevation()` is the default look's. A look of the
        // caller's own, which stands for another component's toggle-shaped part, casts none, and a polygon has no
        // corner radius for a style's shadow to follow.
        bool elevated = lookOverride is null && look.Shape is null;
        Node visual = ripple.Wrap(pill, target)
            .Style(elevated ? MaterialToggleButtonStyles.ElevatedFrame : MaterialToggleButtonStyles.Frame);
        target.SetVisual(visual);
        target.Checkable(isChecked, onCheckedChange).Role(role);
        ripple.InteractionChanged = pill.RetargetFromInteraction;
        if (elevated)
        {
            // The shadow is cast by the surface's corner radius, which follows the pill's as it springs.
            var corner = new Signal<float>(pill.CurrentCorner);
            visual.InteractionStateFrom(target);
            visual.CornerRadius(() => new CornerRadii(corner.Value));
            pill.ShapeChanged = () =>
            {
                corner.Value = pill.CurrentCorner;
                ripple.InvalidateOverlays();
            };
        }
        else
        {
            pill.ShapeChanged = ripple.InvalidateOverlays;
        }
        pill.Bind(isChecked);
        if (name is not null)
            target.AccessibleName(name);
        return target;
    }

    /// <summary>The clickable, focusable target: the container centred in a square at least 48 pixels on each side.</summary>
    private sealed class Target(Align alignment) : Layout, IMaterialMinimumInteractiveTarget
    {
        private Node? _visual;
        Node? IMaterialMinimumInteractiveTarget.MinimumInteractiveVisual => _visual;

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
                float y = alignment switch
                {
                    Align.Start => 0,
                    Align.End => own.Height - visual.Height,
                    _ => (own.Height - visual.Height) / 2,
                };
                for (int i = 0; i < children.Count; i++)
                    if (ReferenceEquals(children[i].Node, node))
                        children[i].Place((own.Width - visual.Width) / 2, y);
            }

            return own;
        }
    }
}


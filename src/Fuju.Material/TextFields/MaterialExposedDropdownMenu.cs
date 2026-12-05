using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A Material 3 exposed dropdown: a read-only text field that shows the selected option and opens a menu of the others
/// below it.
/// </summary>
/// <remarks>
/// The field is the anchor, so the menu keeps the field's focus, arrow-key movement, type-ahead, Escape and outside
/// dismissal — all of it the core flyout's. The options are radio rows, which is what the reference's menu shows for a
/// single-choice list. The trailing chevron turns over while the menu is open, on the spatial motion the reference uses
/// for it.
/// </remarks>
/// <example>
/// <code>
/// MaterialExposedDropdownMenu.Outlined(() =&gt; Index, i =&gt; Index = i, ["Daily", "Weekly", "Monthly"])
///     .Label("Repeat");
/// </code>
/// </example>
public static class MaterialExposedDropdownMenu
{
    /// <summary>Creates a filled exposed dropdown.</summary>
    /// <param name="selectedIndex">Reads the selected option's index; tracked.</param>
    /// <param name="onSelected">Called with the chosen index when an option is activated.</param>
    /// <param name="options">The option labels, in display order.</param>
    /// <param name="label">The field's label, shown in the floating position like any text field's.</param>
    /// <param name="name">The accessible name; the label when omitted.</param>
    /// <param name="testId">A test identifier for the field; the chevron takes it with a <c>-chevron</c> suffix.</param>
    public static Node Filled(Func<int> selectedIndex, Action<int> onSelected, IReadOnlyList<string> options,
        string? label = null, string? name = null, string? testId = null) =>
        Create(MaterialTextFieldVariant.Filled, selectedIndex, onSelected, options, label, name, testId);

    /// <summary>Creates an outlined exposed dropdown, the default treatment.</summary>
    /// <param name="selectedIndex">Reads the selected option's index; tracked.</param>
    /// <param name="onSelected">Called with the chosen index when an option is activated.</param>
    /// <param name="options">The option labels, in display order.</param>
    /// <param name="label">The field's label, shown in the floating position like any text field's.</param>
    /// <param name="name">The accessible name; the label when omitted.</param>
    /// <param name="testId">A test identifier for the field; the chevron takes it with a <c>-chevron</c> suffix.</param>
    public static Node Outlined(Func<int> selectedIndex, Action<int> onSelected, IReadOnlyList<string> options,
        string? label = null, string? name = null, string? testId = null) =>
        Create(MaterialTextFieldVariant.Outlined, selectedIndex, onSelected, options, label, name, testId);

    /// <summary>Creates an exposed dropdown in the treatment named.</summary>
    /// <param name="variant">The text-field treatment.</param>
    /// <param name="selectedIndex">Reads the selected option's index; tracked.</param>
    /// <param name="onSelected">Called with the chosen index when an option is activated.</param>
    /// <param name="options">The option labels, in display order.</param>
    /// <param name="label">The field's label, shown in the floating position like any text field's.</param>
    /// <param name="name">The accessible name; the label when omitted.</param>
    /// <param name="testId">A test identifier for the field; the chevron takes it with a <c>-chevron</c> suffix.</param>
    public static Node Create(MaterialTextFieldVariant variant, Func<int> selectedIndex, Action<int> onSelected,
        IReadOnlyList<string> options, string? label = null, string? name = null, string? testId = null)
    {
        ArgumentNullException.ThrowIfNull(selectedIndex);
        ArgumentNullException.ThrowIfNull(onSelected);
        ArgumentNullException.ThrowIfNull(options);
        if (options.Count == 0)
            throw new ArgumentException("An exposed dropdown needs at least one option.", nameof(options));
        if ((uint)variant > (uint)MaterialTextFieldVariant.Outlined)
            throw new ArgumentOutOfRangeException(nameof(variant));

        MaterialTextFieldNode field = variant == MaterialTextFieldVariant.Filled
            ? MaterialTextField.Filled(() => Label(selectedIndex, options), static _ => { })
            : MaterialTextField.Outlined(() => Label(selectedIndex, options), static _ => { });
        field.ReadOnly(true);
        if (!string.IsNullOrWhiteSpace(label))
            field.Label(label);

        var chevron = new MaterialChevron();
        if (!string.IsNullOrEmpty(testId))
        {
            field.TestId(testId);
            chevron.TestId(testId + "-chevron");
        }

        field.SetSlot(leading: false, chevron, accessibleName: null, onClick: null);

        Node? anchor = null;
        anchor = field.MenuFlyout(() => Entries(selectedIndex, onSelected, options, anchor!));
        // The read-only editor inside the field is the control assistive technology uses: it already carries the selected
        // option as its value, so the combo-box role and the name go there and the field stays its shell.
        // One control to assistive technology: the field is the combo box, and its value is the selected option. A
        // describe action is not tracked, so the value comes from a behaviour, whose Describe is read again when the
        // state it read changes — which is what keeps the value fresh after a selection.
        field.Role(SemanticRole.ComboBox)
            .AccessibleName(name ?? label ?? "Option")
            .Semantics(new SelectedOptionSemantics(() => Label(selectedIndex, options)));
        chevron.Bind(() => MenuBehaviour.Of(anchor)?.IsOpen == true);
        return anchor;
    }

    /// <summary>
    /// The option shown in the field. An index outside the list — a caller's state before it loads, or after the list
    /// shrinks — shows nothing rather than throwing inside a tracked read.
    /// </summary>
    private static string Label(Func<int> selectedIndex, IReadOnlyList<string> options)
    {
        int index = selectedIndex();
        return index >= 0 && index < options.Count ? options[index] : string.Empty;
    }

    private static MenuEntry[] Entries(Func<int> selectedIndex, Action<int> onSelected, IReadOnlyList<string> options,
        Node anchor)
    {
        var entries = new MenuEntry[options.Count];
        for (int i = 0; i < options.Count; i++)
        {
            int index = i;
            entries[i] = MaterialMenus.Radio(options[index], () => selectedIndex() == index, () =>
            {
                onSelected(index);
                // A pointer selection would otherwise leave focus nowhere; the reference keeps the field focused.
                anchor.Focus();
            });
        }

        return entries;
    }
}

/// <summary>The selected option as the combo box's value, read again whenever the selection changes.</summary>
internal sealed class SelectedOptionSemantics(Func<string> value) : ISemanticBehaviour
{
    void ISemanticBehaviour.Describe(SemanticsBuilder semantics) => semantics.Value(value());

    bool ISemanticBehaviour.Perform(Node node, in SemanticActionRequest request) => false;
}

/// <summary>
/// The exposed dropdown's trailing chevron: the filled triangle the reference draws, turned over while its menu is open
/// (ExposedDropdownMenuDefaults rotates its trailing icon by 180 degrees).
/// </summary>
internal sealed class MaterialChevron : Layout, IAnimator
{
    /// <summary>The angle in degrees between the closed and open arrow.</summary>
    internal const float OpenAngle = 180;

    private readonly CanvasNode _canvas;
    private Track _angle;
    private float _target;
    private AnimationClock? _clock;

    internal MaterialChevron()
    {
        _canvas = Canvas(Paint);
        AddChild(_canvas);
    }

    /// <summary>The angle the chevron is drawn at, for tests and diagnostics.</summary>
    internal float Angle => _angle.Value.X;

    internal void Bind(Func<bool> isOpen)
    {
        Retarget(isOpen());
        Binding<bool>.Start(this, isOpen, static (node, open) => ((MaterialChevron)node).Retarget(open));
    }

    private void Retarget(bool open)
    {
        float target = open ? OpenAngle : 0;
        if (target == _target)
            return;
        _target = target;
        AnimationClock? clock = WindowHost is { IsShowing: true } host ? host.Clock : null;
        if (clock is null || clock.ReducesMotion)
        {
            _clock?.Remove(this);
            _clock = null;
            _angle.SnapTo(new Vector4(target, 0, 0, 0));
        }
        else
        {
            _angle.StartSpring(_angle.Value, new Vector4(target, 0, 0, 0), MaterialMotion.SpatialFast);
            _clock = clock;
            if (!clock.IsAnimating(this))
                clock.Add(this);
        }

        _canvas.InvalidatePaint();
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        bool running = _angle.Advance(now, reduceMotion);
        _canvas.InvalidatePaint();
        if (!running)
            _clock = null;
        return running;
    }

    protected override void OnUnmount()
    {
        _clock?.Remove(this);
        _clock = null;
        base.OnUnmount();
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(MaterialTextFieldTokens.IconSlot, MaterialTextFieldTokens.IconSlot));
        children[0].Measure(Constraints.Tight(size));
        children[0].Place(0, 0);
        return size;
    }

    private void Paint(CanvasContext context)
    {
        Size size = context.Size;
        if (!(size.Width > 0) || !(size.Height > 0))
            return;
        float centerX = size.Width / 2, centerY = size.Height / 2;
        float half = MaterialTextFieldTokens.IconSize / 2;
        float radians = _angle.Value.X * MathF.PI / 180;
        float cos = MathF.Cos(radians), sin = MathF.Sin(radians);

        // A downward triangle of the reference's proportions, rotated about the icon's centre.
        Span<Point> corners =
        [
            Rotate(-half * 0.5f, -half * 0.375f),
            Rotate(half * 0.5f, -half * 0.375f),
            Rotate(0, half * 0.4375f),
        ];
        PathBuilder path = context.NewPath();
        path.MoveTo(corners[0].X, corners[0].Y)
            .LineTo(corners[1].X, corners[1].Y)
            .LineTo(corners[2].X, corners[2].Y)
            .Close();
        context.FillPath(path, context.Resolve(MaterialColors.OnSurfaceVariant));

        Point Rotate(float x, float y) => new(
            centerX + (x * cos) - (y * sin),
            centerY + (x * sin) + (y * cos));
    }
}

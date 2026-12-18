using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A number of the clock face, reached from the selector and then by the arrow keys.</summary>
internal sealed class MaterialTimePickerDialNumber : Layout, ISemanticBehaviour
{
    // Source: TimePicker.kt, ClockText, MinimumInteractiveSize.
    public const float TargetSize = 48;

    private readonly Func<bool> _active;
    private readonly Func<bool> _selected;
    private readonly Func<string> _description;
    private readonly Action<bool> _move;
    private readonly Func<bool, bool> _leave;
    private readonly Action<bool> _choose;
    private Key? _pressed;

    public MaterialTimePickerDialNumber(TextNode text, Func<bool> active, Func<bool> selected, Func<string> description,
        Action<bool> move, Func<bool, bool> leave, Action<bool> choose)
    {
        _active = active;
        _selected = selected;
        _description = description;
        _move = move;
        _leave = leave;
        _choose = choose;

        // Source: TimePicker.kt, ClockText centres the text and gives the indication half the target's size.
        var ripple = new MaterialRipple(MaterialColors.OnSurface, MaterialCorners.Full) { Radius = TargetSize / 2 };
        AddChild(ripple.Wrap(Stack(text).AlignItems(Align.Center), this));
        // Source: ClockFace cross-fades the screens on DefaultEffects. Only the active screen takes input.
        // Ours: programmatic focus from the selector leaves the numbers out of the ordinary Tab order.
        this.Focusable().TabStop(false).Semantics(this)
            .Opacity(() => active() ? 1 : 0).Transition(StyleProperties.Opacity, MaterialMotionTokens.EffectsDefault)
            .OnControlKeyDown(OnKeyDown).OnKeyUp(OnKeyUp)
            .OnFocusChanged(focused => { if (!focused) _pressed = null; });
        Binding<bool>.Start(this, active, static (node, shown) => ((Node)node).AccessibilityHidden(!shown));
    }

    // Source: TimePicker.kt, ClockText.onKeyEvent. Arrows move focus without setting the time. A keyboard
    // activation on key up stays on this face, while the accessibility click can advance to minutes.
    private void OnKeyDown(KeyEventArgs e)
    {
        if (e.Handled || !_active() || (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0)
            return;
        if (e.Key == Key.Enter || e.Key == Key.Space)
            _pressed = e.Key;
        else if (e.Key.Named is NamedKey.ArrowDown or NamedKey.ArrowRight)
            _move(true);
        else if (e.Key.Named is NamedKey.ArrowUp or NamedKey.ArrowLeft)
            _move(false);
        else if (e.Key == Key.Tab)
        {
            e.Handled = _leave((e.Modifiers & KeyModifiers.Shift) != 0);
            return;
        }
        else
            return;
        e.Handled = true;
    }

    private void OnKeyUp(KeyEventArgs e)
    {
        if (e.Key != _pressed)
            return;
        _pressed = null;
        if (!e.Handled && _active())
        {
            _choose(false);
            e.Handled = true;
        }
    }

    void ISemanticBehaviour.Describe(SemanticsBuilder semantics) =>
        semantics.Name(_description()).Selected(_selected()).Actions(SemanticActions.Click);

    bool ISemanticBehaviour.Perform(Node node, in SemanticActionRequest request)
    {
        if (request.Action != SemanticAction.Click || !_active())
            return false;
        _choose(true);
        return true;
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        LayoutChild content = children[0];
        Size size = content.Measure(constraints);
        content.Place(0, 0);
        return size;
    }
}

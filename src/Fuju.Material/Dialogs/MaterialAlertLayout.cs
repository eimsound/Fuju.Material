using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The alert's natural size, reserving room for the actions before its contents.</summary>
internal sealed class MaterialAlertLayout : Layout
{
    // Source: AlertDialog.kt, AlertDialogDefaults.dialogPadding and textPadding.
    internal const float Inset = 24;
    private readonly float _textGap;

    internal MaterialAlertLayout(Node? body, Node actions, bool hasText)
    {
        _textGap = hasText ? 24 : 0;
        // Source: AlertDialog.kt, AlertDialogContent gives the text the space left by the actions.
        // Ours: scroll the heading and icon with the text so a long title cannot hide the actions.
        if (body is not null)
        {
            ScrollViewNode scroll = ScrollView(body, ScrollAxes.Vertical).ScrollBars(false);
            // Ours: the body needs a keyboard stop only when it can scroll. Focusing a
            // button already brings it into view, so its enclosing viewport takes none.
            AddChild(scroll.TabStop(() => scroll.MaxScrollOffset.Y > 0).TestId("material-dialog-scroll"));
            AddChild(MaterialUI.NonInteractiveScrollbar(scroll, isFadeEnabled: false));
        }
        AddChild(ScrollView(actions, ScrollAxes.Vertical).ScrollBars(false).TabStop(false));
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        int last = children.Count - 1;
        // Ours: in a short window, reduce vertical padding to 16 and the gap to 8
        // before scrolling. Reserve up to a touch target for the body if the actions
        // themselves need to scroll. The ordinary alert keeps all three 24 dp spaces.
        float inset = Math.Min(16, constraints.MaxHeight / 8);
        float available = constraints.MaxHeight - 2 * inset;
        float gap = Math.Min(_textGap, Math.Min(8, available / 8));
        float reserve = last == 0 ? 0 : Math.Min(MaterialButton.TouchTargetSize, (available - gap) / 2);
        Size actions = children[last].Measure(new Constraints(0, constraints.MaxWidth, 0, available - gap - reserve));
        Size body = default;
        if (last != 0)
            body = children[0].Measure(new Constraints(Math.Max(constraints.MinWidth, actions.Width), constraints.MaxWidth,
                0, Math.Max(0, available - gap - actions.Height)));

        float used = body.Height + actions.Height;
        Size size = constraints.Constrain(new Size(Math.Max(body.Width, actions.Width), used + 2 * Inset + _textGap));
        float space = Math.Max(0, size.Height - used);
        gap = Math.Clamp(space - 2 * Inset, gap, _textGap);
        inset = (space - gap) / 2;
        if (last != 0)
        {
            children[0].Place(0, inset);
            // Keep the cue in the end padding so it never covers text.
            children[1].Measure(Constraints.Tight(new Size(body.Width + 16, body.Height)));
            children[1].Place(0, inset);
        }
        children[last].Place(size.Width - actions.Width, size.Height - actions.Height - inset);
        return size;
    }
}

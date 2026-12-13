using Fuju.Input;

namespace Fuju.Material;

/// <summary>
/// The keyboard behaviour the destinations of one bar, rail or drawer share: the arrow keys move focus among them and
/// select nothing, and the group is one <c>Tab</c> stop.
/// </summary>
/// <remarks>
/// <para>
/// Source: NavigationItem.kt, NavigationBar.kt and NavigationDrawer.kt make each destination a <c>selectable</c> or a
/// selectable <c>Surface</c>, which a click, <c>Enter</c> or <c>Space</c> selects; an arrow key only moves focus.
/// </para>
/// <para>
/// Ours: Compose leaves every destination in <c>Tab</c> order. A desktop window's navigation is one stop, entered at the
/// selected destination, as Fuju's own radio groups and tab strips are, so <c>Tab</c> reaches the page in one press
/// however many destinations there are.
/// </para>
/// </remarks>
internal sealed class MaterialNavigationGroup(bool horizontal)
{
    private readonly List<Member> _members = [];
    private readonly Signal<bool> _focusInside = new(false);

    /// <summary>Adds a destination, in visual order.</summary>
    /// <param name="node">The destination's focusable root.</param>
    /// <param name="isSelected">Whether it is the selected destination; tracked.</param>
    /// <param name="isEnabled">Whether it can be chosen; tracked.</param>
    public Node Add(Node node, Func<bool> isSelected, Func<bool> isEnabled)
    {
        var member = new Member(node, isSelected, isEnabled, _members.Count);
        _members.Add(member);
        node.TabStop(() => !_focusInside.Value && IsEntry(member));
        node.OnFocusChanged(focused => _focusInside.Value = focused || IsFocusInside());
        node.OnControlKeyDown(e => OnKey(member, e), first: true);
        return node;
    }

    /// <summary>Whether <c>Tab</c> enters the group here: the selected destination, or the first enabled one.</summary>
    private bool IsEntry(Member member)
    {
        Member? selected = null, firstEnabled = null;
        foreach (Member m in _members)
        {
            if (!m.IsEnabled())
                continue;
            firstEnabled ??= m;
            if (selected is null && m.IsSelected())
                selected = m;
        }

        return member == (selected ?? firstEnabled);
    }

    private bool IsFocusInside()
    {
        foreach (Member m in _members)
        {
            if (m.Node.IsMounted && m.Node.IsFocused)
                return true;
        }

        return false;
    }

    private void OnKey(Member member, KeyEventArgs e)
    {
        if (e.Handled || e.Target != member.Node
            || (e.Modifiers & (KeyModifiers.Alt | KeyModifiers.Meta | KeyModifiers.Control)) != 0)
            return;
        bool rtl = member.Node.ResolvedDirection == LayoutDirection.RightToLeft;
        int step = e.Key.Named switch
        {
            NamedKey.ArrowDown when !horizontal => 1,
            NamedKey.ArrowUp when !horizontal => -1,
            NamedKey.ArrowRight when horizontal => rtl ? -1 : 1,
            NamedKey.ArrowLeft when horizontal => rtl ? 1 : -1,
            _ => 0,
        };
        if (step == 0)
            return;
        e.Handled = true;
        for (int i = member.Index + step; i >= 0 && i < _members.Count; i += step)
        {
            Member next = _members[i];
            if (next.Node.IsMounted && next.IsEnabled() && next.Node.Focus())
                return;
        }
    }

    private sealed record Member(Node Node, Func<bool> IsSelected, Func<bool> IsEnabled, int Index);
}

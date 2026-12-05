using Fuju.Accessibility;
using Fuju.Input;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Factories for the full-width Material 3 Expressive docked toolbar.</summary>
/// <remarks>This is independent from the contextual floating toolbar and from the legacy bottom app bar.</remarks>
public static class MaterialDockedToolbar
{
    /// <summary>Creates a full-width, 64-pixel docked toolbar. Actions retain 48-pixel targets and scroll horizontally when needed.</summary>
    internal static Node Standard(params Node[] actions) => Build(actions, false);

    /// <summary>Creates a vibrant primary-container docked toolbar.</summary>
    internal static Node Vibrant(params Node[] actions) => Build(actions, true);

    private static Node Build(Node[] actions, bool vibrant)
    {
        ArgumentNullException.ThrowIfNull(actions);
        Node[] slots = actions.Select(action => action.MinWidth(48).MinHeight(48)).ToArray();
        ScrollViewNode? scroller = null;
        Node strip = Row(slots).Gap(32).AlignItems(Align.Center).Padding(16, 0, 16, 0)
            .OnControlKeyDown(e =>
            {
                if (e.Handled ||
                    e.Key.Named is not (NamedKey.ArrowLeft or NamedKey.ArrowRight)) return;
                Node? focused = e.Target;
                int current = Array.FindIndex(slots, slot => focused is not null && slot.IsAncestorOrSelf(focused));
                if (current < 0)
                {
                    return;
                }
                int step = e.Key.Named == NamedKey.ArrowRight ? 1 : -1;
                if (focused!.IsRightToLeft)
                {
                    step = -step;
                }
                int next = current;
                for (int i = 0; i < slots.Length; i++)
                {
                    next += step;
                    if (next < 0 || next >= slots.Length)
                    {
                        return;
                    }
                    if (!slots[next].IsEffectivelyEnabled)
                    {
                        continue;
                    }
                    if (!slots[next].Focus())
                    {
                        return;
                    }
                    Scroller.BringIntoView(slots[next]);
                    e.Handled = true;
                    return;
                }
            });
        scroller = ScrollView(strip, ScrollAxes.Horizontal).ScrollBars(false).Clip().Focusable(false);
        return scroller
            .Height(64)
            .Background(vibrant ? MaterialColors.PrimaryContainer : MaterialColors.SurfaceContainer)
            .Foreground(vibrant ? MaterialColors.OnPrimaryContainer : MaterialColors.OnSurface)
            .Role(SemanticRole.Toolbar).AccessibleName("Toolbar");
    }
}

using Fuju.Accessibility;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>The bottom app bar: a full-width bar 80 high with actions at its start and room for a FAB at its end.</summary>
/// <remarks>
/// Follows androidx.compose.material3 1.5.0, AppBar.kt, <c>BottomAppBar(actions, floatingActionButton)</c>. A
/// <see cref="MaterialBottomAppBarScrollBehavior"/> slides the bar away as the content scrolls. Compose's samples give
/// the FAB BottomAppBarDefaults.bottomAppBarFabColor (a secondary container) and no shadow; the FAB here is whatever the
/// caller passes.
/// </remarks>
public static class MaterialBottomAppBar
{
    /// <summary>The bar's height.</summary>
    public const float Height = 80; // Source: AppBar.kt, BottomAppBar: `containerHeight = BottomAppBarTokens.ContainerHeight`.

    /// <summary>The padding at the bar's start, top and end.</summary>
    public const float Padding = 4; // Source: AppBar.kt, BottomAppBarHorizontalPadding and BottomAppBarVerticalPadding, both `16.dp - 12.dp`.

    /// <summary>The space between the FAB and the bar's padded end.</summary>
    public const float FabEndPadding = 12; // Source: AppBar.kt, FABHorizontalPadding, `16.dp - BottomAppBarHorizontalPadding`.

    /// <summary>The space between the FAB and the bar's padded top.</summary>
    public const float FabTopPadding = 8; // Source: AppBar.kt, FABVerticalPadding, `12.dp - BottomAppBarVerticalPadding`.

    /// <summary>Creates a bottom app bar.</summary>
    internal static Node Create(Node? floatingActionButton, Node[] actions, MaterialBottomAppBarScrollBehavior? scrollBehavior = null)
    {
        ArgumentNullException.ThrowIfNull(actions);
        if (actions.Any(static action => action is null))
            throw new ArgumentException("Bottom app bar actions cannot contain null.", nameof(actions));
        // Source: AppBar.kt, BottomAppBar: the actions are a Row with Arrangement.Start and Alignment.CenterVertically.
        // BottomAppBarDefaults.containerColor is BottomAppBarTokens.ContainerColor (SurfaceContainer), the content colour
        // is contentColorFor it, the shape is CornerNone and BottomAppBarDefaults.ContainerElevation is 0.
        // Ours: Compose gives the bar no role and no name. A desktop screen reader is told it is a toolbar, named
        // "Bottom app bar" until the caller names it with AccessibleName.
        Node bar = new Bar(Row(actions).AlignItems(Align.Center), floatingActionButton)
            .Background(MaterialColors.SurfaceContainer).Foreground(MaterialColors.OnSurface)
            .Role(SemanticRole.Toolbar).DefaultName(static () => MaterialText.BottomAppBar);
        return scrollBehavior is null ? bar : scrollBehavior.Host(bar);
    }

    private sealed class Bar : Layout
    {
        private readonly Node _actions;
        private readonly Node? _fab;

        public Bar(Node actions, Node? fab)
        {
            _actions = actions;
            _fab = fab;
            AddChild(actions);
            if (fab is not null)
                AddChild(fab);
        }

        // Source: AppBar.kt, BottomAppBar and BottomAppBarLayout: a Row of `fillMaxWidth().height(containerHeight)
        // .padding(contentPadding)` centred vertically; the actions take `weight(1f)`, and the FAB sits at the top start
        // of a `fillMaxHeight().padding(top = FABVerticalPadding, end = FABHorizontalPadding)` box after them.
        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            float height = Math.Clamp(Height, constraints.MinHeight, constraints.MaxHeight);
            float inner = MathF.Max(0, height - Padding);
            int actions = -1, fab = -1;
            for (int i = 0; i < children.Count; i++)
            {
                if (ReferenceEquals(children[i].Node, _actions))
                    actions = i;
                else if (ReferenceEquals(children[i].Node, _fab))
                    fab = i;
            }

            Size button = fab >= 0 ? children[fab].Measure(new Constraints(0, float.PositiveInfinity, 0, MathF.Max(0, inner - FabTopPadding))) : default;
            float fabRoom = fab < 0 ? 0 : button.Width + FabEndPadding;
            bool bounded = float.IsFinite(constraints.MaxWidth);
            float room = bounded ? MathF.Max(0, constraints.MaxWidth - (2 * Padding) - fabRoom) : float.PositiveInfinity;
            Size row = actions >= 0 ? children[actions].Measure(new Constraints(0, room, 0, inner)) : default;
            float width = bounded ? constraints.MaxWidth : MathF.Max(constraints.MinWidth, row.Width + (2 * Padding) + fabRoom);
            if (actions >= 0)
                children[actions].Place(Padding, Padding + ((inner - row.Height) / 2));
            if (fab >= 0)
                children[fab].Place(width - Padding - FabEndPadding - button.Width, Padding + FabTopPadding);
            return new Size(width, height);
        }
    }
}

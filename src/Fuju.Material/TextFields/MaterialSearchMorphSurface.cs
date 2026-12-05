using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;


/// <summary>
/// The surface a search grows into: the field at the top, the results beneath it, and the container both sit on, its corner
/// closing from 28 dp to square as the search carries it over the window.
/// </summary>
internal sealed class MaterialSearchMorphSurface : Layout
{
    private const int HeaderIndex = 0, ResultsIndex = 1;
    private readonly float _collapsedCorner;
    private readonly Signal<float> _progress;

    internal MaterialSearchMorphSurface(Node header, Node results, float collapsedCorner, Signal<float> progress)
    {
        _collapsedCorner = collapsedCorner;
        _progress = progress;
        AddChild(header);
        AddChild(results);
    }

    /// <summary>Runs once, on the first layout, which is when the field it holds has bounds to be focused with.</summary>
    internal Action? FirstLayout { get; set; }

    /// <summary>How far the search has grown: 0 at the field's own bounds, 1 filling the window.</summary>
    internal float Progress => Math.Clamp(_progress.Value, 0, 1);

    /// <summary>
    /// How visible the results are. The reference fades them in after the growth has started and out as it closes
    /// (AnimationForContentFadeInSpec and FadeOutSpec); the fade here rides the growth's own timeline, showing from a third
    /// of the way there, since both are driven by the one expansion the caller can also steer.
    /// </summary>
    private float Content => Math.Clamp((Progress - 0.33f) / 0.67f, 0, 1);


    /// <summary>Repaints the surface while the search it belongs to moves.</summary>
    internal void Invalidate()
    {
        InvalidateLayout();
        InvalidatePaint();
    }

    /// <summary>
    /// Lets go of everything it holds: every child is detached, which clears its parent, before the slots are dropped. A
    /// child left in the array unmounted would be painted without a host, and one left with a parent could not be reused.
    /// </summary>
    internal void Empty()
    {
        for (int i = Children.Length - 1; i >= 0; i--)
            Detach(Children[i]);
        ReplaceChildren(default);
    }

    /// <inheritdoc/>
    protected override void PaintContent(PaintContext context)
    {
        Size size = Bounds.Size;
        if (size.Width <= 0 || size.Height <= 0)
            return;
        context.FillQuad(new Rect(0, 0, size.Width, size.Height),
            context.Theme.Get(MaterialSearchBarDefaults.ContainerColor), default, default,
            new CornerRadii(_collapsedCorner * (1 - Progress)));
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(constraints.MaxWidth, constraints.MaxHeight));
        // The header is the field's own height while the search is closed and FullScreenHeaderContainerHeight once it is
        // open, growing between them with the expansion, as SearchBarLayout's animated top padding does.
        float header = MaterialSearchBarDefaults.InputFieldHeight
            + (2 * MaterialSearchBarDefaults.VerticalPadding * Progress);
        children[HeaderIndex].Measure(Constraints.Tight(new Size(size.Width, header)));
        children[HeaderIndex].Place(0, 0);
        float resultsTop = Math.Min(size.Height, header);
        children[ResultsIndex].Measure(Constraints.Tight(new Size(size.Width, Math.Max(0, size.Height - resultsTop))));
        children[ResultsIndex].Place(0, resultsTop);
        children[ResultsIndex].Node.Opacity(Content);
        if (size.Width > 0 && size.Height > 0 && FirstLayout is { } first)
        {
            FirstLayout = null;
            first();
        }

        return size;
    }
}

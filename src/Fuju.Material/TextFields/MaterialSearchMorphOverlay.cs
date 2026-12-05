using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;


/// <summary>Places the growing surface between the field's own bounds and the window.</summary>
internal sealed class MaterialSearchMorphOverlay : Layout
{
    private readonly Node _scrim;
    private readonly Rect _from;
    private readonly WindowHost _host;
    private readonly MaterialSearchMorphSurface _surface;
    private readonly Signal<float> _progress;

    internal MaterialSearchMorphOverlay(MaterialSearchMorphSurface surface, Rect from, WindowHost host, Signal<float> progress)
    {
        _from = from;
        _host = host;
        _surface = surface;
        _progress = progress;
        // The dimming is a layer of its own: hanging its opacity on the root would fade the search with it. Tracked, so it
        // follows the growth — a plain read would freeze at the value it had when it was built.
        _scrim = Stack().Background(MaterialColors.Scrim)
            .Opacity(() => 0.32f * Math.Clamp(_progress.Value, 0, 1));
        AddChild(_scrim);
        AddChild(surface);
    }

    /// <summary>Lays the overlay out again, which is what moves the surface as the search grows.</summary>
    internal void Relayout() => InvalidateLayout();

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(new Size(_host.Size.Width, _host.Size.Height));
        children[0].Measure(Constraints.Tight(size));
        children[0].Place(0, 0);

        float progress = Math.Clamp(_progress.Value, 0, 1);
        float x = Lerp(_from.X, 0, progress);
        float y = Lerp(_from.Y, 0, progress);
        float width = Lerp(_from.Width, size.Width, progress);
        float height = Lerp(_from.Height, size.Height, progress);
        children[1].Measure(Constraints.Tight(new Size(Math.Min(width, size.Width), Math.Min(height, size.Height))));
        children[1].Place(Math.Max(0, Math.Min(x, size.Width - width)), Math.Max(0, Math.Min(y, size.Height - height)));
        return size;
    }

    private static float Lerp(float from, float to, float amount) => from + ((to - from) * amount);
}

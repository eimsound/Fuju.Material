using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>Material 3's scaffold, as Fuju builds one.</summary>
public static class MaterialScaffold
{
    /// <summary>The gap between the floating action button and the window's edge or the bar under it, in logical pixels.</summary>
    public const float FabSpacing = 16;

    /// <summary>The inset a snackbar keeps from the window's edges, from SnackbarHost's 12 dp padding.</summary>
    public const float SnackbarInset = 12;

    /// <summary>The width a snackbar stops growing at, from Snackbar.kt's <c>ContainerMaxWidth</c>.</summary>
    public const float SnackbarMaxWidth = 600;

    /// <summary>Creates a scaffold around the app's content; add its bars, button and snackbar to it.</summary>
    /// <param name="content">The content, laid out in the space the bars leave.</param>
    internal static MaterialScaffoldNode Create(Node content) => new(content);
}

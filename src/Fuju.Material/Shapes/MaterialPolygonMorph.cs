// Adapted from androidx.graphics:graphics-shapes 1.0.1 (Morph.kt), Copyright 2022-2024 The Android Open Source Project,
// Apache License 2.0. Material3 1.5.0 pins androidx.graphics:graphics-shapes:1.0.1.

using Fuju.Graphics;
using static Fuju.Material.MaterialMath;
using static Fuju.Material.MaterialPolygonMath;

namespace Fuju.Material;

/// <summary>
/// Morphs one <see cref="MaterialPolygon"/> into another, from the reference's <c>Morph</c>: the two outlines' corners are
/// paired up in order round the outlines, each shape's curves are cut wherever the other's need a partner, and the paired curves are interpolated.
/// </summary>
/// <remarks>
/// <para>
/// Two polygons rarely have the same number of curves, so morphing is mostly about deciding which part of one answers to
/// which part of the other: corners are paired with the nearest that keeps their order, convex with convex, and the space
/// between them is
/// interpolated by <see cref="MaterialProgressMapper"/>. Curves are then cut at the points where their partners end, which is
/// what makes the two lists line up one to one.
/// </para>
/// <para>
/// Ours: <see cref="AddTo(PathBuilder, float, Rect)"/> draws the morph into a box, as <see cref="MaterialPolygon.AddTo(PathBuilder, Rect)"/>
/// does for one shape, so a component can animate between two of its shapes without knowing the geometry.
/// </para>
/// </remarks>
public sealed class MaterialPolygonMorph
{
    private readonly (MaterialPolygonCubic From, MaterialPolygonCubic To)[] _matched;

    /// <summary>Prepares the morph between two shapes, which the reference does once and the caller then samples.</summary>
    /// <param name="start">The shape at progress 0.</param>
    /// <param name="end">The shape at progress 1.</param>
    public MaterialPolygonMorph(MaterialPolygon start, MaterialPolygon end)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(end);
        Start = start;
        End = end;
        _matched = Match(start, end);
    }

    /// <summary>The shape at progress 0.</summary>
    public MaterialPolygon Start { get; }

    /// <summary>The shape at progress 1.</summary>
    public MaterialPolygon End { get; }

    /// <summary>How many paired curves the morph has, which is what both outlines are cut into.</summary>
    public int CurveCount => _matched.Length;

    /// <summary>The box the morph covers at any progress, which is the union of both shapes'.</summary>
    public Rect Bounds()
    {
        Rect first = Start.Bounds(), second = End.Bounds();
        float left = MathF.Min(first.X, second.X), top = MathF.Min(first.Y, second.Y);
        float right = MathF.Max(first.X + first.Width, second.X + second.Width);
        float bottom = MathF.Max(first.Y + first.Height, second.Y + second.Height);
        return new Rect(left, top, right - left, bottom - top);
    }

    /// <summary>
    /// The shape at a progress between the two, as its outline's curves: 0 is exactly <see cref="Start"/>, 1 exactly
    /// <see cref="End"/>, and anything between is the two interpolated curve by curve.
    /// </summary>
    public IReadOnlyList<MaterialPolygonCubic> CubicsAt(float progress)
    {
        var result = new MaterialPolygonCubic[_matched.Length];
        for (int i = 0; i < _matched.Length; i++)
            result[i] = Interpolate(_matched[i], progress);
        return result;
    }

    /// <summary>Adds the shape at a progress between the two to a path, in the shapes' own coordinates.</summary>
    public void AddTo(PathBuilder path, float progress)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (_matched.Length == 0)
            return;
        MaterialPolygonCubic first = Interpolate(_matched[0], progress);
        path.MoveTo(first.Anchor0.X, first.Anchor0.Y);
        foreach ((MaterialPolygonCubic from, MaterialPolygonCubic to) in _matched)
        {
            MaterialPolygonCubic cubic = Interpolate((from, to), progress);
            path.CubicTo(cubic.Control0.X, cubic.Control0.Y, cubic.Control1.X, cubic.Control1.Y, cubic.Anchor1.X,
                cubic.Anchor1.Y);
        }

        path.Close();
    }

    /// <summary>
    /// Adds the shape at a progress between the two to a path, fitted into the given box the way
    /// <see cref="MaterialPolygon.AddTo(PathBuilder, Rect)"/> fits a single shape.
    /// </summary>
    public void AddTo(PathBuilder path, float progress, Rect bounds)
    {
        ArgumentNullException.ThrowIfNull(path);
        Rect source = Bounds();
        if (source.Width <= 0 || source.Height <= 0)
            return;
        float scale = MathF.Min(bounds.Width / source.Width, bounds.Height / source.Height);
        float offsetX = bounds.X + ((bounds.Width - (source.Width * scale)) / 2) - (source.X * scale);
        float offsetY = bounds.Y + ((bounds.Height - (source.Height * scale)) / 2) - (source.Y * scale);
        Point Map(Point point) => new((point.X * scale) + offsetX, (point.Y * scale) + offsetY);

        if (_matched.Length == 0)
            return;
        for (int i = 0; i < _matched.Length; i++)
        {
            MaterialPolygonCubic cubic = Interpolate(_matched[i], progress);
            MaterialPolygonCubic mapped = new(
                Map(cubic.Anchor0), Map(cubic.Control0), Map(cubic.Control1), Map(cubic.Anchor1));
            if (i == 0)
                path.MoveTo(mapped.Anchor0.X, mapped.Anchor0.Y);
            path.CubicTo(mapped.Control0.X, mapped.Control0.Y, mapped.Control1.X, mapped.Control1.Y, mapped.Anchor1.X,
                mapped.Anchor1.Y);
        }

        path.Close();
    }

    private static MaterialPolygonCubic Interpolate((MaterialPolygonCubic From, MaterialPolygonCubic To) pair,
        float progress) => new(
        Lerp(pair.From.Anchor0, pair.To.Anchor0, progress),
        Lerp(pair.From.Control0, pair.To.Control0, progress),
        Lerp(pair.From.Control1, pair.To.Control1, progress),
        Lerp(pair.From.Anchor1, pair.To.Anchor1, progress));

    /// <summary>
    /// Pairs the curves of the two outlines, from the reference's <c>Morph.match</c>: features pin the mapping down, the
    /// second outline is cut and rotated to start where the first's mapped point falls, and then the two are walked together,
    /// cutting whichever curve runs past the other.
    /// </summary>
    private static (MaterialPolygonCubic From, MaterialPolygonCubic To)[] Match(MaterialPolygon start, MaterialPolygon end)
    {
        // Source: Morph.kt, match: each shape is measured by angle about its own centre.
        MaterialMeasuredPolygon first = MaterialMeasuredPolygon.Measure(new MaterialAngleMeasurer(start.Center), start);
        MaterialMeasuredPolygon second = MaterialMeasuredPolygon.Measure(new MaterialAngleMeasurer(end.Center), end);
        MaterialProgressMapper mapper = MaterialFeatureMapping.Map(first.Features, second.Features);

        float cutPoint = mapper.Map(0);
        MaterialMeasuredPolygon shifted = second.CutAndShift(cutPoint);

        List<(MaterialPolygonCubic, MaterialPolygonCubic)> matched = [];
        int firstIndex = 0, secondIndex = 0;
        MaterialMeasuredCubic? left = first.Cubics.Count > 0 ? first.Cubics[firstIndex++] : null;
        MaterialMeasuredCubic? right = shifted.Cubics.Count > 0 ? shifted.Cubics[secondIndex++] : null;
        while (left is not null && right is not null)
        {
            float leftEnd = firstIndex == first.Cubics.Count ? 1 : left.EndOutlineProgress;
            float rightEnd = secondIndex == shifted.Cubics.Count
                ? 1
                : mapper.MapBack(MaterialMeasuredPolygon.PositiveModulo(right.EndOutlineProgress + cutPoint, 1));
            float shared = MathF.Min(leftEnd, rightEnd);

            MaterialMeasuredCubic leftPiece;
            if (leftEnd > shared + AngleEpsilon)
            {
                (leftPiece, left) = left.CutAtProgress(shared);
            }
            else
            {
                leftPiece = left;
                left = firstIndex < first.Cubics.Count ? first.Cubics[firstIndex++] : null;
            }

            MaterialMeasuredCubic rightPiece;
            if (rightEnd > shared + AngleEpsilon)
            {
                (rightPiece, right) = right.CutAtProgress(
                    MaterialMeasuredPolygon.PositiveModulo(mapper.Map(shared) - cutPoint, 1));
            }
            else
            {
                rightPiece = right;
                right = secondIndex < shifted.Cubics.Count ? shifted.Cubics[secondIndex++] : null;
            }

            matched.Add((leftPiece.Cubic, rightPiece.Cubic));
        }

        return [.. matched];
    }
}

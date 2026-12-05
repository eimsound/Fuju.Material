// Adapted from androidx.graphics:graphics-shapes 1.0.1 (Utils.kt), Copyright 2022-2024 The Android Open Source Project,
// Apache License 2.0.

using Fuju.Graphics;

namespace Fuju.Material;

/// <summary>A box under construction, which the shapes accumulate into point by point.</summary>
internal struct MaterialBounds
{
    private float _minX, _minY, _maxX, _maxY;
    private bool _any;

    /// <summary>Grows the box to hold a point.</summary>
    internal MaterialBounds Include(Point point)
    {
        if (!_any)
        {
            _minX = _maxX = point.X;
            _minY = _maxY = point.Y;
            _any = true;
            return this;
        }

        _minX = MathF.Min(_minX, point.X);
        _minY = MathF.Min(_minY, point.Y);
        _maxX = MathF.Max(_maxX, point.X);
        _maxY = MathF.Max(_maxY, point.Y);
        return this;
    }

    /// <summary>The box, or an empty rect when nothing was added.</summary>
    internal readonly Rect ToRect() => _any ? new Rect(_minX, _minY, _maxX - _minX, _maxY - _minY) : default;
}

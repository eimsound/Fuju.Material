// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Graphics;

namespace Fuju.Material;

// The field's decoration, drawn under the editor: the filled field's container and indicator, or the outlined field's
// border with a measured gap for the floating label, in the standard or tonal roles and the standard or rounded shape.
// Every colour is a Material role resolved at paint time, so a baseline or generated scheme follows.
public sealed partial class MaterialTextFieldNode
{
    private void PaintDecoration(CanvasContext canvas)
    {
        Size size = canvas.Size;
        if (!(size.Width > 0) || !(size.Height > 0))
            return;

        var bounds = new Rect(0, 0, size.Width, size.Height);
        bool disabled = canvas.IsDisabled;
        bool tonal = _tonal.Value;
        // Source: TextFieldDefaults.kt, TextFieldColors.indicatorColor and containerColor: disabled first, then error, then
        // focus. They take no hover state, so a hovered field keeps its colours. A disabled field has the unfocused
        // thickness (IndicatorLineNode, animateBorderStrokeAsState).
        float focus = disabled ? 0 : Math.Clamp(FocusProgress, 0, 1);
        float error = disabled ? 0 : Math.Clamp(ErrorProgress, 0, 1);
        float stroke = disabled ? MaterialTextFieldTokens.RestingStroke : MathF.Max(0, StrokeWidth);
        CornerRadii corners = ResolveCorners(canvas);

        if (Variant == MaterialTextFieldVariant.Filled)
        {
            // Source: androidx.compose.material3 1.5.0, TextFieldDefaults.kt defaultTextFieldColors: ContainerColor
            // SurfaceContainerHighest, and the pinned default resolver keeps it when disabled (disabledContainerColor =
            // ContainerColor). tonalTextFieldColors instead uses SurfaceContainer, ErrorContainer in error and
            // SurfaceContainer at 0.38 disabled, with a transparent indicator in every state.
            Color fill = FilledFill(canvas, tonal, disabled, error);
            DrawFilledSurface(canvas, bounds, corners, fill);
            if (!tonal && stroke > 0)
            {
                canvas.PushClip(bounds, corners);
                canvas.FillRect(
                    new Rect(0, size.Height - stroke, size.Width, stroke),
                    FilledIndicatorColor(canvas, disabled, error, focus));
                canvas.PopClip();
            }

            return;
        }

        Color? surface = OutlinedFill(canvas, tonal, disabled, error);
        if (surface is { } outlinedFill)
            canvas.FillRoundedRect(bounds, corners, outlinedFill);

        float width = stroke;
        Color color = OutlinedStrokeColor(canvas, tonal, disabled, error, focus);
        float progress = Math.Clamp(LabelProgress, 0, 1);
        float cutoutWidth = _labelWidth * progress;
        // A label above the container never cuts the outline: only one that floats into it does.
        if (!_hasLabel || !LabelIsInside || !(cutoutWidth > 0))
        {
            canvas.DrawRect(bounds, default, color, width, corners);
            return;
        }

        // Source: androidx.compose.material3 1.5.0, OutlinedTextField.kt's outlineCutout: the cutout's width and height
        // are the label's measured size times the label's progress, held at the start padding with 4 px on each side.
        // The three bands keep the side and bottom strokes; the middle one only from below the label, so the gap is at
        // the top and opens and closes with the label.
        float cutoutLeft = MaterialTextFieldTokens.HorizontalPadding - MaterialTextFieldTokens.CutoutPadding;
        float left = canvas.IsRightToLeft
            ? Math.Clamp(size.Width - cutoutLeft - cutoutWidth - (2 * MaterialTextFieldTokens.CutoutPadding), 0, size.Width)
            : Math.Clamp(cutoutLeft, 0, size.Width);
        float right = Math.Clamp(left + cutoutWidth + (2 * MaterialTextFieldTokens.CutoutPadding), 0, size.Width);
        float band = (_labelHeight * progress) / 2;
        if (left > 0)
            DrawClipped(canvas, new Rect(0, 0, left, size.Height), bounds, color, width, corners);
        if (right < size.Width)
            DrawClipped(canvas, new Rect(right, 0, size.Width - right, size.Height), bounds, color, width, corners);
        if (right > left)
            DrawClipped(canvas, new Rect(left, band, right - left, size.Height - band), bounds, color, width, corners);
    }

    /// <summary>
    /// Source: androidx.compose.material3 1.5.0, ShapeKeyTokens.CornerMedium (12 px) for
    /// TextFieldDefaults.roundedShape and OutlinedTextFieldDefaults.roundedShape; otherwise the filled
    /// ContainerShape cornerExtraSmallTop (4 px on the top corners only) and the outlined cornerExtraSmall (4 px on all).
    /// </summary>
    private CornerRadii ResolveCorners(CanvasContext canvas)
    {
        if (_rounded)
            return new CornerRadii(canvas.Resolve(MaterialCorners.Medium));
        return Variant == MaterialTextFieldVariant.Filled
            ? new CornerRadii(MaterialTextFieldTokens.Corner, MaterialTextFieldTokens.Corner, 0, 0)
            : new CornerRadii(MaterialTextFieldTokens.Corner);
    }

    private static void DrawFilledSurface(CanvasContext canvas, Rect bounds, CornerRadii corners, Color fill)
    {
        if (fill.A < 1)
            canvas.FillRoundedRect(bounds, corners, fill);
        else
            canvas.DrawRect(bounds, fill, default, 0, corners);
    }

    private static void DrawClipped(CanvasContext canvas, Rect clip, Rect bounds, Color color, float width, CornerRadii corners)
    {
        if (!(clip.Width > 0) || !(clip.Height > 0))
            return;
        canvas.PushClip(clip);
        canvas.DrawRect(bounds, default, color, width, corners);
        canvas.PopClip();
    }

    /// <summary>
    /// Source: androidx.compose.material3 1.5.0, TextFieldDefaults.kt defaultTextFieldColors and tonalTextFieldColors.
    /// </summary>
    private static Color FilledFill(CanvasContext canvas, bool tonal, bool disabled, float error)
    {
        if (!tonal)
            return canvas.Resolve(MaterialColors.SurfaceContainerHighest);
        if (disabled)
            return MaterialStateLayer.Over(canvas.Resolve(MaterialColors.SurfaceContainer), MaterialStateLayer.Disabled);
        return Blend(canvas.Resolve(MaterialColors.SurfaceContainer), canvas.Resolve(MaterialColors.ErrorContainer), error);
    }

    /// <summary>
    /// Source: androidx.compose.material3 1.5.0, OutlinedTextFieldDefaults.tonalColors: OnPrimary normally, ErrorContainer
    /// in error, OnPrimary at 0.38 disabled. The standard outlined field has no fill.
    /// </summary>
    private static Color? OutlinedFill(CanvasContext canvas, bool tonal, bool disabled, float error)
    {
        if (!tonal)
            return null;
        if (disabled)
            return MaterialStateLayer.Over(canvas.Resolve(MaterialColors.OnPrimary), MaterialStateLayer.Disabled);
        return Blend(canvas.Resolve(MaterialColors.OnPrimary), canvas.Resolve(MaterialColors.ErrorContainer), error);
    }

    /// <summary>
    /// Source: androidx.compose.material3 1.5.0, TextFieldDefaults.kt defaultTextFieldColors, from
    /// tokens/FilledTextFieldTokens.kt: ActiveIndicatorColor OnSurfaceVariant, FocusActiveIndicatorColor Primary,
    /// ErrorActiveIndicatorColor Error, disabled OnSurface at 0.38. The tokens' Hover colours are not read:
    /// TextFieldColors.indicatorColor takes enabled, isError and focused only.
    /// </summary>
    private static Color FilledIndicatorColor(CanvasContext canvas, bool disabled, float error, float focus)
    {
        if (disabled)
            return MaterialStateLayer.Over(canvas.Resolve(MaterialColors.OnSurface), MaterialStateLayer.Disabled);
        Color state = Blend(canvas.Resolve(MaterialColors.OnSurfaceVariant), canvas.Resolve(MaterialColors.Primary), focus);
        return Blend(state, canvas.Resolve(MaterialColors.Error), error);
    }

    /// <summary>
    /// Source: androidx.compose.material3 1.5.0, TextFieldDefaults.kt defaultOutlinedTextFieldColors, from
    /// tokens/OutlinedTextFieldTokens.kt: OutlineColor Outline, FocusOutlineColor Primary, ErrorOutlineColor Error,
    /// disabled OnSurface at 0.12; the tokens' Hover colours are not read. tonalOutlinedTextFieldColors uses
    /// OutlineVariant in every non-error state (including focus and disabled) and Error in error.
    /// </summary>
    private static Color OutlinedStrokeColor(CanvasContext canvas, bool tonal, bool disabled, float error, float focus)
    {
        if (tonal)
        {
            return disabled
                ? canvas.Resolve(MaterialColors.OutlineVariant)
                : Blend(canvas.Resolve(MaterialColors.OutlineVariant), canvas.Resolve(MaterialColors.Error), error);
        }

        if (disabled)
            return MaterialStateLayer.Over(canvas.Resolve(MaterialColors.OnSurface), 0.12f);
        Color state = Blend(canvas.Resolve(MaterialColors.Outline), canvas.Resolve(MaterialColors.Primary), focus);
        return Blend(state, canvas.Resolve(MaterialColors.Error), error);
    }

    private static Color Blend(Color from, Color to, float amount)
    {
        if (amount <= 0)
            return from;
        if (amount >= 1)
            return to;
        return new Color(
            MaterialMath.Lerp(from.R, to.R, amount),
            MaterialMath.Lerp(from.G, to.G, amount),
            MaterialMath.Lerp(from.B, to.B, amount),
            MaterialMath.Lerp(from.A, to.A, amount));
    }
}

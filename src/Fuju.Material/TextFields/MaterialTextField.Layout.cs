using Fuju.Typography;

namespace Fuju.Material;

// The field's layout: the decoration under the editor, the label over the top of it, the editor itself, and the icons at
// the ends. The editor's bounds never depend on whether the label floats, on the outline's thickness or on an error, so
// the caret, the text and the input method's candidate window stay where they are while the decoration changes.
public sealed partial class MaterialTextFieldNode
{
    // Source: ExposedDropdownMenu.kt, ExposedDropdownMenuBox tracks the field width as it is laid out.
    // Only a read-only dropdown uses this. An editable dropdown asks the popup for MatchesAnchorWidth.
    internal Signal<float>? DropdownWidth { get; }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        UpdateFloatState();
        float available = constraints.MaxWidth;
        // The editor covers the whole field, icons included, so a press anywhere in it reaches the text field. The icon
        // slots and the prefix/suffix are its padding: 48 px and the 4 px inset Compose keeps between an icon and text,
        // and PrefixSuffixTextPadding 2 px beside auxiliary text.
        float baseStart = _leading is not null
            ? MaterialTextFieldTokens.IconSlot + IconInset
            : MaterialTextFieldTokens.HorizontalPadding;
        float baseEnd = _trailing is not null
            ? MaterialTextFieldTokens.IconSlot + IconInset
            : MaterialTextFieldTokens.HorizontalPadding;
        // Source: internal/TextFieldImpl.kt, TextFieldMeasurePolicy measures the prefix in the room the icons
        // leave and the suffix in what the prefix leaves, each once.
        // Ours: keep at least a touch target for text entry whenever the field has room.
        const float minimumInput = 48;
        float affixBudget = float.IsFinite(available)
            ? MathF.Max(0, available - baseStart - baseEnd - minimumInput - 2 * MaterialTextFieldTokens.AffixGap)
            : float.PositiveInfinity;
        bool hasPrefix = _prefix.IsVisible;
        bool hasSuffix = _suffix.IsVisible;
        Size prefixSize = hasPrefix ? Measure(children, _prefix, new Constraints(0, affixBudget, 0, float.PositiveInfinity)) : default;
        Size suffixSize = hasSuffix
            ? Measure(children, _suffix, new Constraints(0, MathF.Max(0, affixBudget - prefixSize.Width), 0, float.PositiveInfinity))
            : default;
        float prefixBlock = prefixSize.Width > 0 ? prefixSize.Width + MaterialTextFieldTokens.AffixGap : 0;
        float suffixBlock = suffixSize.Width > 0 ? suffixSize.Width + MaterialTextFieldTokens.AffixGap : 0;
        float startInset = baseStart + prefixBlock;
        float endInset = baseEnd + suffixBlock;

        // Ours: size the field from the editor. Even in a non-stretching row a long label shrinking
        // into its cutout must not change the width of the input and move the controls beside it.
        float width = constraints.Constrain(new Size(startInset + minimumInput + endInset, 0)).Width;
        _hasLabel = _label.IsVisible;
        bool labelAbove = _hasLabel && LabelPosition == MaterialTextFieldLabelPosition.Above;
        Size labelSize = default;
        float progress = labelAbove ? 1 : Math.Clamp(LabelProgress, 0, 1);
        float floatedHeight = _hasLabel ? SetLabelMetrics(children.Grid, progress) : 0;
        if (_hasLabel && !labelAbove)
        {
            // Source: internal/TextFieldImpl.kt, showAffix omits hidden affixes. In the outline,
            // OutlinedTextFieldMeasurePolicy.labelHorizontalConstraintOffset releases the icons' space.
            // Ours: keep the editor's affix padding stable and let the label use the row above the affixes.
            float labelInsets = baseStart + baseEnd;
            if (Variant == MaterialTextFieldVariant.Outlined)
                labelInsets = MaterialMath.Lerp(labelInsets, 2 * MaterialTextFieldTokens.HorizontalPadding, progress);
            float labelMax = MathF.Max(0, width - labelInsets);
            labelSize = Measure(children, _label, new Constraints(0, labelMax, 0, float.PositiveInfinity));
        }

        // Source: internal/TextFieldImpl.kt, topPaddingForLabelCutout and minimizedLabelHalfHeight: a field whose label
        // floats into its outline keeps half the minimized label's line above the container, so the label overhangs
        // into the field's own bounds rather than over whatever is above it.
        float cutoutTop = _hasLabel && !labelAbove && Variant == MaterialTextFieldVariant.Outlined ? floatedHeight / 2 : 0;
        float editorTop = _hasLabel && !labelAbove
            ? Variant == MaterialTextFieldVariant.Filled
                ? MaterialTextFieldTokens.FilledLabelTop + floatedHeight
                : MathF.Max(MaterialTextFieldTokens.HorizontalPadding, floatedHeight / 2)
            : MaterialTextFieldTokens.HorizontalPadding;
        float editorBottom = _hasLabel && !labelAbove && Variant == MaterialTextFieldVariant.Filled
            ? MaterialTextFieldTokens.FilledLabelTop
            : MaterialTextFieldTokens.HorizontalPadding;
        var editorPadding = new Insets(startInset, editorTop, endInset, editorBottom);
        if (_editor.ContentPadding != editorPadding)
            _editor.Padding(editorPadding);

        // A label above the container has its own row: it wraps to the field's width instead of widening it.
        float labelRow = 0;
        if (labelAbove)
        {
            labelSize = Measure(children, _label, new Constraints(
                0, MathF.Max(0, width - (2 * MaterialTextFieldTokens.AboveLabelInset)), 0, float.PositiveInfinity));
            labelRow = labelSize.Height + MaterialTextFieldTokens.AboveLabelGap;
        }

        // The supporting row takes its space first: the editor is capped by what is left.
        Size supportingSize = default;
        if (_error.IsVisible)
        {
            supportingSize = Measure(children, _error, new Constraints(0, MathF.Max(0, width - (2 * MaterialTextFieldTokens.HorizontalPadding)), 0, float.PositiveInfinity));
        }
        else if (_supporting.IsVisible)
        {
            supportingSize = Measure(children, _supporting, new Constraints(0, MathF.Max(0, width - (2 * MaterialTextFieldTokens.HorizontalPadding)), 0, float.PositiveInfinity));
        }

        float supportingBlock = supportingSize.Height > 0 ? MaterialTextFieldTokens.SupportingGap + supportingSize.Height : 0;
        float availableHeight = constraints.MaxHeight;
        float outside = labelRow + cutoutTop + supportingBlock;
        float editorMaxHeight = float.IsFinite(availableHeight) ? MathF.Max(0, availableHeight - outside) : float.PositiveInfinity;
        (float leastEditor, float mostEditor) = EditorLines(editorPadding);
        Size editorSize = Measure(children, _editor, new Constraints(width, width,
            MathF.Min(leastEditor, editorMaxHeight), MathF.Min(mostEditor, editorMaxHeight)));
        float fieldHeight = MathF.Max(MaterialTextFieldTokens.MinHeight, editorSize.Height);
        if (float.IsFinite(availableHeight) && fieldHeight + outside > availableHeight)
            fieldHeight = MathF.Max(0, availableHeight - outside);

        Measure(children, _decoration, Constraints.Tight(new Size(width, fieldHeight)));
        if (!_labelWidth.Equals(labelSize.Width))
        {
            _labelWidth = labelSize.Width;
            _decoration.Invalidate(); // The outline's cutout is as wide as the floated label.
        }

        _labelHeight = labelSize.Height;

        // Everything in the container is placed below the label's row or the cutout's reserve; at most one is non-zero.
        float top = labelRow + cutoutTop;
        Place(children, _decoration, 0, top);
        if (_leading is { } leading)
        {
            Measure(children, leading, Constraints.Tight(new Size(MaterialTextFieldTokens.IconSlot, MaterialTextFieldTokens.IconSlot)));
            Place(children, leading, 0, top + ((fieldHeight - MaterialTextFieldTokens.IconSlot) / 2));
        }

        if (_trailing is { } trailing)
        {
            Measure(children, trailing, Constraints.Tight(new Size(MaterialTextFieldTokens.IconSlot, MaterialTextFieldTokens.IconSlot)));
            Place(children, trailing, width - MaterialTextFieldTokens.IconSlot,
                top + ((fieldHeight - MaterialTextFieldTokens.IconSlot) / 2));
        }

        float editorY = _editor.IsMultiline ? 0 : MathF.Max(0, (fieldHeight - editorSize.Height) / 2);
        bool labelClear = true;
        if (labelAbove)
        {
            Place(children, _label, MaterialTextFieldTokens.AboveLabelInset, 0);
        }
        else if (_hasLabel)
        {
            // Source: internal/TextFieldImpl.kt, labelStartY and placeOutlinedTextField. A single-line
            // field centres the expanded label. Multiline content starts at the top padding.
            float restingY = !_editor.IsMultiline
                ? (fieldHeight - labelSize.Height) / 2
                : Variant == MaterialTextFieldVariant.Filled
                    ? MaterialTextFieldTokens.FilledLabelTop + (floatedHeight / 2)
                    : MaterialTextFieldTokens.HorizontalPadding;
            float floatedY = Variant == MaterialTextFieldVariant.Filled
                ? MaterialTextFieldTokens.FilledLabelTop
                : -labelSize.Height / 2;
            float floatedX = Variant == MaterialTextFieldVariant.Outlined ? MaterialTextFieldTokens.HorizontalPadding : baseStart;
            float labelY = MaterialMath.Lerp(restingY, floatedY, progress);
            Place(children, _label, MaterialMath.Lerp(baseStart, floatedX, progress), top + labelY);
            labelClear = children.Grid.Round(labelY + labelSize.Height) <= children.Grid.Round(editorY + editorTop);
        }

        // Ours: the editor draws its own placeholder at full opacity. Keep it out of the label's row
        // until the two lines separate, including on an interrupted transition.
        if (_labelClear != labelClear)
        {
            _labelClear = labelClear;
            UpdatePlaceholder();
        }

        Place(children, _editor, 0, top + editorY);
        if (prefixSize.Width > 0)
            Place(children, _prefix, baseStart, top + editorY + editorTop);
        if (suffixSize.Width > 0)
            Place(children, _suffix, width - baseEnd - suffixSize.Width, top + editorY + editorTop);
        float supportingY = top + fieldHeight + MaterialTextFieldTokens.SupportingGap;
        if (_error.IsVisible)
        {
            Place(children, _error, MaterialTextFieldTokens.HorizontalPadding, supportingY);
            Place(children, _supporting, 0, 0);
        }
        else if (_supporting.IsVisible)
        {
            Place(children, _supporting, MaterialTextFieldTokens.HorizontalPadding, supportingY);
            Place(children, _error, 0, 0);
        }
        else
        {
            Place(children, _supporting, 0, 0);
            Place(children, _error, 0, 0);
        }

        Size measured = constraints.Constrain(new Size(width, top + fieldHeight + supportingBlock));
        if (DropdownWidth is { } dropdown)
            dropdown.Value = measured.Width;
        return measured;
    }

    // Source: internal/TextFieldImpl.kt, DecoratedLabel interpolates bodyLarge and bodySmall by labelProgress.
    // The editor and the decoration carry the two roles in the field's own subtree theme. Resolve them
    // independently of the animated label so neither its size nor focus changes the input's reserved space.
    private float SetLabelMetrics(PixelGrid grid, float progress)
    {
        if (WindowHost is not { } host)
            return 0;

        ITextSystem text = host.TextSystem;
        InheritedFont large = _editor.ResolveInheritedFont(text);
        InheritedFont small = _decoration.ResolveInheritedFont(text);
        float largeHeight = LineHeight(large);
        float smallHeight = LineHeight(small);
        float size = MaterialMath.Lerp(large.Size, small.Size, progress);
        // Resolved fonts include the system's scale. A TextNode applies it when measuring its own settings.
        float scale = host.SystemAppearance.TextScale;
        if (!(scale > 0) || !float.IsFinite(scale))
            scale = 1;
        _label.TextSize = size / scale;
        _label.TextLineHeight = MaterialMath.Lerp(largeHeight, smallHeight, progress) / scale;
        int weight = (int)MathF.Round(MaterialMath.Lerp(large.Weight, small.Weight, progress));
        float spacing = MaterialMath.Lerp(large.LetterSpacing, small.LetterSpacing, progress) / size;
        if (weight != _labelWeight)
            _label.FontWeight(_labelWeight = weight);
        if (spacing != _labelSpacing)
            _label.LetterSpacing(_labelSpacing = spacing);

        return grid.Round(smallHeight);

        float LineHeight(in InheritedFont font)
        {
            if (font.LineHeight > 0)
                return font.LineHeight;
            FontMetrics metrics = text.GetFontMetrics(font.Font, font.Size);
            return grid.Round(metrics.Ascent) + grid.Round(metrics.Descent);
        }
    }

    /// <summary>The least and most height of the input for <see cref="MinLines"/> and <see cref="MaxLines"/>.</summary>
    /// <remarks>Source: TextFieldImpl.kt and HeightInLinesModifier.kt, <c>heightInLines(minLines, maxLines)</c>: the
    /// input is at least <c>minLines</c> and at most <c>maxLines</c> lines of its text style tall, and scrolls beyond.</remarks>
    private (float Least, float Most) EditorLines(Insets padding)
    {
        if (!_editor.IsMultiline || (_minLines <= 1 && _maxLines == int.MaxValue) || WindowHost is not { } host)
            return (0, float.PositiveInfinity);
        InheritedFont font = _editor.ResolveInheritedFont(host.TextSystem);
        float line = font.LineHeight > 0
            ? font.LineHeight
            : host.TextSystem.GetFontMetrics(font.Font, font.Size) is var metrics ? metrics.Ascent + metrics.Descent : 0;
        float frame = padding.Top + padding.Bottom;
        return (frame + _minLines * line, _maxLines == int.MaxValue ? float.PositiveInfinity : frame + _maxLines * line);
    }

    /// <summary>The inset beside a 48 px icon slot: 16 px less the slot's own 12 px padding.</summary>
    private static float IconInset => MaterialTextFieldTokens.HorizontalPadding -
        ((MaterialTextFieldTokens.IconSlot - MaterialTextFieldTokens.IconSize) / 2);

    private static Size Measure(LayoutChildren children, Node node, Constraints constraints)
    {
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            if (ReferenceEquals(child.Node, node))
                return child.Measure(constraints);
        }

        return default;
    }

    private static void Place(LayoutChildren children, Node node, float x, float y)
    {
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            if (ReferenceEquals(child.Node, node))
            {
                child.Place(x, y);
                return;
            }
        }
    }
}

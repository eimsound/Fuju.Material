using Fuju.Theming;
namespace Fuju.Material;

// The field's layout: the decoration under the editor, the label over the top of it, the editor itself, and the icons at
// the ends. The editor's bounds never depend on whether the label floats, on the outline's thickness or on an error, so
// the caret, the text and the input method's candidate window stay where they are while the decoration changes.
public sealed partial class MaterialTextFieldNode
{
    // Source: ExposedDropdownMenu.kt, ExposedDropdownMenuBox tracks the field width as it is laid out.
    // Only a read-only dropdown uses this. An editable dropdown asks the popup for MatchesAnchorWidth.
    internal Signal<float>? DropdownWidth { get; set; }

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
        float labelRestX = _leading is not null ? MaterialTextFieldTokens.IconSlot + IconInset : MaterialTextFieldTokens.HorizontalPadding;
        // Keep a useful editing area even when both 48 px icon targets and long affixes are present: 48 px are kept for
        // the editor (and the Compose 2 px gaps). Source: TextFieldMeasurePolicy measures the prefix in the room the icons
        // leave and the suffix in what the prefix leaves, each once.
        float affixBudget = float.IsFinite(available)
            ? MathF.Max(0, available - baseStart - baseEnd - 48 - 2 * MaterialTextFieldTokens.AffixGap)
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

        _hasLabel = _label.IsVisible;
        bool labelAbove = _hasLabel && LabelPosition == MaterialTextFieldLabelPosition.Above;
        Size labelSize = default;
        float progress = Math.Clamp(LabelProgress, 0, 1);
        float floatedHeight = 0;
        if (_hasLabel && !labelAbove)
        {
            // Main has no public resolved-style API for custom layout. Switch roles at the transition midpoint and
            // derive Body Small's fixed 16/24 height ratio from the measured role, preserving system text scaling.
            float labelMax = float.IsFinite(available) ? MathF.Max(0, available - labelRestX - endInset - prefixBlock) : float.PositiveInfinity;
            labelSize = Measure(children, _label, new Constraints(0, labelMax, 0, float.PositiveInfinity));
            floatedHeight = _floats.Value ? labelSize.Height : labelSize.Height * (16f / 24f);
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

        float labelBlock = _hasLabel && !labelAbove ? labelRestX + labelSize.Width + endInset : 0;
        float affixBlock = baseStart + prefixBlock + suffixBlock + baseEnd;
        float width = constraints.Constrain(new Size(MathF.Max(labelBlock, affixBlock), 0)).Width;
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
        Size editorSize = Measure(children, _editor, new Constraints(width, width, 0, editorMaxHeight));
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

        if (labelAbove)
        {
            Place(children, _label, MaterialTextFieldTokens.AboveLabelInset, 0);
        }
        else if (_hasLabel)
        {
            float restingY = Variant == MaterialTextFieldVariant.Filled
                ? MaterialTextFieldTokens.FilledLabelTop + (floatedHeight / 2)
                : MaterialTextFieldTokens.HorizontalPadding;
            float floatedY = Variant == MaterialTextFieldVariant.Filled
                ? MaterialTextFieldTokens.FilledLabelTop
                : -labelSize.Height / 2;
            float restingX = labelRestX;
            float floatedX = Variant == MaterialTextFieldVariant.Outlined ? MaterialTextFieldTokens.HorizontalPadding : labelRestX;
            Place(children, _label, restingX + ((floatedX - restingX) * progress),
                top + restingY + ((floatedY - restingY) * progress));
        }
        else
        {
            Place(children, _label, 0, 0);
        }

        float editorY = _editor.IsMultiline
            ? 0
            : MathF.Max(0, (fieldHeight - editorSize.Height) / 2);
        Place(children, _editor, 0, top + editorY);
        if (prefixSize.Width > 0)
            Place(children, _prefix, baseStart, top + editorTop);
        if (suffixSize.Width > 0)
            Place(children, _suffix, width - baseEnd - suffixSize.Width, top + editorTop);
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

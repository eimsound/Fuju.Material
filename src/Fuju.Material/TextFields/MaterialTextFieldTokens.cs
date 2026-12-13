// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

namespace Fuju.Material;

/// <summary>
/// The measurements of the Material text fields, with the Compose 1.5.0 token each comes from.
/// </summary>
/// <remarks>
/// Colours are Material roles resolved at paint time, so a generated scheme set on the theme follows. The core editor
/// keeps its own caret, selection and placeholder colours because it has no per-editor setting for them.
/// </remarks>
internal static class MaterialTextFieldTokens
{
    // Source: androidx.compose.material3 1.5.0, TextFieldDefaults.kt: MinHeight 56.dp and MinWidth 280.dp;
    // internal/TextFieldImpl.kt: TextFieldPadding 16.dp and SupportingTopPadding 4.dp; TextField.kt:
    // TextFieldWithLabelVerticalPadding 8.dp, the padding above an inside label and below the input;
    // OutlinedTextField.kt: OutlinedTextFieldInnerPadding 4.dp beside the label in the outline's cutout.
    internal const float MinHeight = 56;
    internal const float MinWidth = 280;
    internal const float HorizontalPadding = 16;
    internal const float FilledLabelTop = 8;
    internal const float SupportingGap = 4;
    internal const float CutoutPadding = 4;

    // Source: androidx.compose.material3 1.5.0, internal/TextFieldImpl.kt: AboveLabelHorizontalPadding 4.dp beside the
    // label's own row and AboveLabelBottomPadding 4.dp between it and the container.
    internal const float AboveLabelInset = 4;
    internal const float AboveLabelGap = 4;

    // Source: androidx.compose.material3 1.5.0, internal/TextFieldImpl.kt: the leading and trailing icons are 24.dp
    // (textFieldHorizontalIconPadding) in the minimum interactive component size of 48.dp. TextFieldDefaults.kt:
    // FocusedIndicatorThickness and FocusedBorderThickness 2.dp, UnfocusedIndicatorThickness and
    // UnfocusedBorderThickness 1.dp.
    internal const float IconSlot = 48;
    internal const float IconSize = 24;
    internal const float RestingStroke = 1;
    internal const float FocusedStroke = 2;

    // Source: androidx.compose.material3 1.5.0, tokens/ShapeTokens.kt: cornerExtraSmall 4.dp. The filled field rounds its
    // top corners only (cornerExtraSmallTop); the outlined field rounds all four.
    internal const float Corner = 4;

    // Source: androidx.compose.material3 1.5.0, internal/TextFieldImpl.kt: PrefixSuffixTextPadding 2.dp between a
    // prefix or suffix and the input.
    internal const float AffixGap = 2;

}

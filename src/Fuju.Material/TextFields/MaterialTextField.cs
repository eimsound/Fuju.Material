// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;
using Fuju.Typography;

namespace Fuju.Material;

/// <summary>
/// Material 3's filled and outlined text fields over Fuju's <see cref="TextEditorNode"/>: the floating label, placeholder,
/// supporting text and error, optional leading and trailing icons, and the field's focus, error, disabled and read-only
/// colours. The editor draws the caret, the selection and the placeholder in the colours and opacity the field sets.
/// </summary>
/// <remarks>
/// <para>
/// The editor is the field: it takes focus, typing, input-method compositions, selection, the clipboard and the
/// platform's editing keys. This node draws the Material decoration around it and never changes the editor's bounds when
/// the label floats, the outline thickens or an error appears, so the caret and input do not move.
/// </para>
/// <para>
/// Create one with <see cref="MaterialTextField.Filled(string, bool)"/> or
/// <see cref="MaterialTextField.Outlined(string, bool)"/> (or their bound forms), then set its label, supporting text and
/// icons with the modifiers of <see cref="MaterialModifiers"/>.
/// </para>
/// <example>
/// <code>
/// MaterialTextField.Filled(() =&gt; Email, v =&gt; Email = v)
///     .Label("Email")
///     .Placeholder("you@example.com")
///     .Supporting("We only use it to sign you in");
/// </code>
/// </example>
/// <para>
/// <b>Values.</b> The measurements and colours are androidx.compose.material3 1.5.0's field tokens: a 56 px minimum
/// height, a 280 px reference width, 16 px horizontal insets, a 4 px gap to the supporting text, 2 px between body-large
/// prefix/suffix text and the input, 1 px resting and 2 px focused strokes, and the type roles body large for the input
/// and resting label and body small for the floating label and supporting text.
/// </para>
/// <para>
/// <b>Opt-in presets.</b> <c>.Tonal()</c> selects <c>TextFieldDefaults.tonalColors()</c> or
/// <c>OutlinedTextFieldDefaults.tonalColors()</c>; <c>.Rounded()</c> selects their <c>roundedShape</c>
/// (<c>ShapeKeyTokens.CornerMedium</c>, 12 px on every corner). Both are off by default so the standard filled and
/// outlined field looks as before. <c>.Prefix(...)</c> and <c>.Suffix(...)</c> add the pinned field's auxiliary text.
/// </para>
/// <para>
/// <b>Transition.</b> The label leaves the input row and returns on Compose's fast spatial spring. Its font size, weight,
/// letter spacing and line height move between body large and body small with the label and the outline cutout;
/// the placeholder appears when the label is minimized, and the label foreground follows focus, error and rest. The
/// indicator's or outline's colour and the container's colour change on the fast effects spring and its thickness on the
/// fast spatial spring. An interrupted transition keeps its velocity and turns back from where it was, and reduced motion
/// puts everything straight into its state.
/// </para>
/// </remarks>
public sealed partial class MaterialTextFieldNode : Layout
{
    private readonly TextEditorNode _editor;
    private readonly Node _focusTarget;
    private readonly CanvasNode _decoration;
    private readonly TextNode _label;
    private readonly TextNode _supporting;
    private readonly TextNode _error;
    private readonly Signal<bool> _floats = new(false);
    private readonly Signal<bool> _tonal = new(false);
    private readonly Signal<string> _supportingText = new("");
    private readonly Signal<string> _errorText = new("");
    private readonly Signal<string> _prefixText = new("");
    private readonly Signal<string> _suffixText = new("");
    private readonly TextNode _prefix;
    private readonly TextNode _suffix;
    private Animated<float>? _labelAnimation;
    private Animated<float>? _affixAnimation;
    private Animated<float>? _placeholderAnimation;
    private Animated<float>? _focusAnimation;
    private Animated<float>? _strokeAnimation;
    private Animated<float>? _errorAnimation;
    private Effect? _fieldEffect;
    private Effect? _decorationEffect;
    private float _labelProgressTarget;
    private float _affixTarget;
    private float _placeholderTarget;
    private InputPhase _phase = InputPhase.UnfocusedEmpty;
    private bool _alwaysMinimized;
    private string _labelText = "";
    private string _placeholder = "";
    private int _minLines = 1, _maxLines = int.MaxValue;
    private bool _rounded;
    private Node? _leading;
    private Node? _trailing;
    private bool _leadingInteractive;
    private bool _trailingInteractive;
    private int _labelWeight;
    private float _labelSpacing = float.NaN;
    private float _labelWidth;
    private float _labelHeight;
    private bool _hasLabel;
    private Signal<int> _labelPosition = new((int)MaterialTextFieldLabelPosition.Inside);

    internal MaterialTextFieldNode(MaterialTextFieldVariant variant, TextEditorNode editor, bool readOnlyDropdown = false)
    {
        Variant = variant;
        _editor = editor;
        _editor.Style(MaterialTextFieldStyles.Editor);
        // The Fluent clear button is not Material's; a field adds one with TrailingIcon. A secure field keeps its reveal
        // button, which the core shows while the box is focused and holds a password: holding it shows the text.
        _editor.ShowsInnerButton = _editor.IsPassword;
        // Source: SecureTextField.kt, textObfuscationMode defaults to TextObfuscationMode.System.
        if (_editor.IsPassword)
            _editor.PasswordMasking = PasswordMasking.System;
        // Source: ExposedDropdownMenu.kt, expandable gives the primary anchor Role.DropdownList.
        // Ours: the read-only anchor owns focus, its label and the menu. The editor only draws the selection.
        _focusTarget = readOnlyDropdown ? this : editor;
        _focusTarget.OnFocusChanged(OnFieldFocusChanged);
        if (readOnlyDropdown)
        {
            DropdownWidth = new Signal<float>(0);
            _editor.IsReadOnly = true;
            _editor.Focusable(false).AccessibilityHidden();
        }
        else
        {
            _editor.Semantics(DescribeFieldSemantics);
        }

        // The outline reserves the minimized label's line even when the visible label is still body large.
        _decoration = new CanvasNode(PaintDecoration).TextStyle(MaterialTypography.BodySmall);
        _decoration.InteractionStateFrom(_focusTarget);
        _label = new TextNode { LineLimit = 1 };
        _label.Style(() => PickLabelStyle());
        _label.InteractionStateFrom(_focusTarget);
        _label.IsVisible = false;
        _label.AccessibilityHidden(); // The editor carries the label's text as its accessible name.
        _prefix = new TextNode { LineLimit = 1 };
        _prefix.Style(() => PickAffixStyle());
        _prefix.InteractionStateFrom(_focusTarget);
        _prefix.AccessibilityHidden();
        _prefix.IsVisible = false;
        _suffix = new TextNode { LineLimit = 1 };
        _suffix.Style(() => PickAffixStyle());
        _suffix.InteractionStateFrom(_focusTarget);
        _suffix.AccessibilityHidden();
        _suffix.IsVisible = false;
        _supporting = new TextNode { Wrapping = TextWrapping.Wrap };
        _supporting.Style(() => PickSupportingStyle());
        _supporting.AccessibilityHidden();
        _supporting.IsVisible = false;
        _error = new TextNode { Wrapping = TextWrapping.Wrap };
        _error.Style(() => PickErrorStyle());
        _error.LiveRegion(LiveRegion.Assertive);
        _error.IsVisible = false;

        AddChild(_decoration); // Below everything: the fill, indicator and outline.
        AddChild(_label);      // Below the editor in paint order, so a press on a resting label focuses the field.
        AddChild(_prefix);
        AddChild(_suffix);
        AddChild(_editor);
        AddChild(_supporting);
        AddChild(_error);

        MinimumWidth = MaterialTextFieldTokens.MinWidth;
        MinimumHeight = MaterialTextFieldTokens.MinHeight;
        UpdateAffixState();
        UpdateFloatState();
    }

    /// <summary>Which treatment the field draws.</summary>
    public MaterialTextFieldVariant Variant { get; }

    /// <summary>Where the label sits: inside the container, or in its own row above it.</summary>
    public MaterialTextFieldLabelPosition LabelPosition
    {
        get => (MaterialTextFieldLabelPosition)_labelPosition.Value;
        set
        {
            if (_labelPosition.Value == (int)value)
                return;
            _labelPosition.Value = (int)value;
            bool above = value == MaterialTextFieldLabelPosition.Above;
            _label.Wrapping = above ? TextWrapping.Wrap : TextWrapping.NoWrap;
            _label.LineLimit = above ? 0 : 1;
            UpdateFloatState();
            _decoration.Invalidate();
            InvalidateLayout();
        }
    }

    /// <summary>
    /// Whether an inside label stays minimized while the field is empty and unfocused, so the placeholder, prefix and
    /// suffix show beside it: <c>isAlwaysMinimized</c> of Compose's <c>TextFieldLabelPosition.Inside</c> and
    /// <c>Cutout</c>. Off by default. A label above the container is always minimized.
    /// </summary>
    public bool IsLabelAlwaysMinimized
    {
        get => _alwaysMinimized;
        set
        {
            if (_alwaysMinimized == value)
                return;
            _alwaysMinimized = value;
            UpdateFloatState();
        }
    }

    /// <summary>
    /// Whether the field uses Material's tonal colours: a SurfaceContainer fill with no indicator, or an OnPrimary fill
    /// with an OutlineVariant outline, from <c>TextFieldDefaults.tonalColors()</c> and
    /// <c>OutlinedTextFieldDefaults.tonalColors()</c>. Off by default; set with <c>.Tonal()</c>.
    /// </summary>
    public bool IsTonal
    {
        get => _tonal.Value;
        set
        {
            if (_tonal.Value == value)
                return;
            _tonal.Value = value;
            UpdateEditorTextColor();
            _decoration.Invalidate();
        }
    }

    /// <summary>
    /// Whether the field uses Compose's Expressive rounded shape: <c>ShapeKeyTokens.CornerMedium</c> (12 px) on every
    /// corner, from <c>TextFieldDefaults.roundedShape</c> and <c>OutlinedTextFieldDefaults.roundedShape</c>. Off by
    /// default: the filled field keeps its 4 px top corners and the outlined field its 4 px corners. Set with
    /// <c>.Rounded()</c>.
    /// </summary>
    public bool IsRounded
    {
        get => _rounded;
        set
        {
            if (value == _rounded)
                return;
            _rounded = value;
            _decoration.Invalidate();
        }
    }

    /// <summary>
    /// The editor inside the decoration, for the editing features this node does not wrap: <c>Selection</c>,
    /// <c>SelectAll</c>, <c>MaxLength</c>, <c>Wrap</c>, <c>EndButton</c> and so on.
    /// </summary>
    public TextEditorNode Editor => _editor;

    /// <summary>
    /// The label, shown in the input row while the field is empty and unfocused and minimized to the top when it is
    /// focused or holds text; a label above the container is always minimized. Empty for none. It is also the field's
    /// accessible name.
    /// </summary>
    public string LabelText
    {
        get => _labelText;
        set
        {
            value ??= "";
            if (string.Equals(value, _labelText, StringComparison.Ordinal))
                return;
            bool wasEmpty = _labelText.Length == 0;
            _labelText = value;
            _label.Content = value;
            _label.IsVisible = value.Length > 0;
            _editor.AccessibleName(value.Length > 0 ? value : null);
            UpdateFloatState();
            if (wasEmpty || value.Length == 0)
            {
                SetLabelProgress(_floats.Value ? 1 : 0, animate: false); // A new or removed label starts in its state.
                SetAffixProgress(_floats.Value ? 1 : 0, animate: false);
                UpdatePlaceholderState(animate: false);
            }
            _decoration.Invalidate(); // The outline's cutout follows the label's width.
            InvalidateLayout();
        }
    }

    /// <summary>
    /// The help text below the field, in the same slot as <see cref="ErrorText"/>; empty for none. It is also part of the
    /// field's accessible description, before an error.
    /// </summary>
    public string SupportingText
    {
        get => _supportingText.Value;
        set
        {
            value ??= "";
            if (string.Equals(value, _supportingText.Value, StringComparison.Ordinal))
                return;
            _supportingText.Value = value;
            _supporting.Content = value;
            _supporting.IsVisible = value.Length > 0 && !IsError;
            InvalidateLayout();
        }
    }

    /// <summary>
    /// The error message below the field, which replaces the supporting text and makes the field invalid: the outline or
    /// indicator, the label, the message, a trailing icon and the caret turn to <c>Error</c>.
    /// Empty for no error. It is announced when it appears and is part of the field's accessible description.
    /// </summary>
    public string ErrorText
    {
        get => _errorText.Value;
        set
        {
            value ??= "";
            if (string.Equals(value, _errorText.Value, StringComparison.Ordinal))
                return;
            _errorText.Value = value;
            _error.Content = value;
            _error.IsVisible = value.Length > 0;
            _supporting.IsVisible = _supportingText.Value.Length > 0 && value.Length == 0;
            UpdateEditorTextColor();
            UpdateDecorationState(animate: true);
            _decoration.Invalidate();
            InvalidateLayout();
        }
    }

    /// <summary>Whether the field shows an error: <see cref="ErrorText"/> is not empty.</summary>
    public bool IsError => _errorText.Value.Length > 0;

    /// <summary>
    /// The least number of lines a multi-line field is tall: TextField.kt's <c>minLines</c>. One by default.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than one or more than <see cref="MaxLines"/>.</exception>
    /// <exception cref="InvalidOperationException">The field takes a single line.</exception>
    public int MinLines
    {
        get => _minLines;
        set
        {
            if (!_editor.IsMultiline)
                throw new InvalidOperationException("A single-line field has one line.");
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, _maxLines);
            if (value == _minLines)
                return;
            _minLines = value;
            InvalidateLayout();
        }
    }

    /// <summary>
    /// The most lines a multi-line field grows to before its input scrolls: TextField.kt's <c>maxLines</c>. No limit
    /// (<see cref="int.MaxValue"/>) by default.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than one or less than <see cref="MinLines"/>.</exception>
    /// <exception cref="InvalidOperationException">The field takes a single line.</exception>
    public int MaxLines
    {
        get => _maxLines;
        set
        {
            if (!_editor.IsMultiline)
                throw new InvalidOperationException("A single-line field has one line.");
            ArgumentOutOfRangeException.ThrowIfLessThan(value, Math.Max(1, _minLines));
            if (value == _maxLines)
                return;
            _maxLines = value;
            InvalidateLayout();
        }
    }

    /// <summary>
    /// The hint shown while the field is empty, once the label is minimized: at once under a label above the container.
    /// It is the field's accessible placeholder while it shows.
    /// </summary>
    public string PlaceholderText
    {
        get => _placeholder;
        set
        {
            value ??= "";
            if (string.Equals(value, _placeholder, StringComparison.Ordinal))
                return;
            _placeholder = value;
            UpdatePlaceholder();
        }
    }

    /// <summary>
    /// Auxiliary text shown before the input while the label is minimized, as Compose's <c>prefix</c>: a currency symbol or an
    /// address scheme. Empty for none. It is body-large text in the field's prefix role and part of the accessible value.
    /// </summary>
    public string PrefixText
    {
        get => _prefixText.Value;
        set
        {
            value ??= "";
            if (string.Equals(value, _prefixText.Value, StringComparison.Ordinal))
                return;
            _prefixText.Value = value;
            _prefix.Content = value;
            _prefix.IsVisible = value.Length > 0;
            UpdateAffixState();
            InvalidateLayout();
        }
    }

    /// <summary>
    /// Auxiliary text shown after the input while the label is minimized, as Compose's <c>suffix</c>: a unit or a domain. Empty
    /// for none. It is body-large text in the field's suffix role and part of the accessible value.
    /// </summary>
    public string SuffixText
    {
        get => _suffixText.Value;
        set
        {
            value ??= "";
            if (string.Equals(value, _suffixText.Value, StringComparison.Ordinal))
                return;
            _suffixText.Value = value;
            _suffix.Content = value;
            _suffix.IsVisible = value.Length > 0;
            UpdateAffixState();
            InvalidateLayout();
        }
    }

    /// <summary>The label's progress from resting (0) to floated (1), or the value the node is about to animate from.</summary>
    private float LabelProgress => _labelAnimation?.Value ?? _labelProgressTarget;

    /// <summary>Whether the label is in the container, where it rests in the input row and floats: not above it.</summary>
    private bool LabelIsInside => LabelPosition == MaterialTextFieldLabelPosition.Inside;

    /// <summary>How far the indicator and the container are from the unfocused colour (0) to the focused one (1).</summary>
    private float FocusProgress => _focusAnimation?.Value ?? (_focusTarget.IsFocused ? 1 : 0);

    /// <summary>How far the indicator and the container are from the state's colour (0) to the error colour (1).</summary>
    private float ErrorProgress => _errorAnimation?.Value ?? (IsError ? 1 : 0);

    /// <summary>The indicator's or outline's thickness: 1 px unfocused, 2 px focused, or between them.</summary>
    private float StrokeWidth => _strokeAnimation?.Value ?? TargetStroke;

    private float TargetStroke => _focusTarget.IsFocused ? MaterialTextFieldTokens.FocusedStroke : MaterialTextFieldTokens.RestingStroke;

    /// <summary>
    /// Moves the indicator, outline and container to the field's focus and error state.
    /// Source: TextField.kt, IndicatorLineNode.invalidateIndicator, and internal/TextFieldImpl.kt,
    /// animateBorderStrokeAsState: the colour on MotionSchemeKeyTokens.FastEffects and the thickness on FastSpatial;
    /// TextFieldDefaults.kt, Container: the container colour on FastEffects. A disabled field snaps, and paints its
    /// disabled roles whatever these values are.
    /// Ours: the colours are blended by two animated fractions, focus and error, because a colour role is resolved only
    /// when the decoration paints; Compose animates one colour to the state's.
    /// </summary>
    private void UpdateDecorationState(bool animate)
    {
        float focus = _focusTarget.IsFocused ? 1 : 0;
        float error = IsError ? 1 : 0;
        float stroke = TargetStroke;
        if (_focusAnimation is null || _errorAnimation is null || _strokeAnimation is null)
            return;
        if (!animate || !IsEffectivelyEnabled)
        {
            _focusAnimation.SnapTo(focus);
            _errorAnimation.SnapTo(error);
            _strokeAnimation.SnapTo(stroke);
            _decoration.Invalidate();
            return;
        }

        if (_focusAnimation.Target != focus)
            _ = _focusAnimation.AnimateTo(focus, MaterialMotionTokens.EffectsFast.At(this));
        if (_errorAnimation.Target != error)
            _ = _errorAnimation.AnimateTo(error, MaterialMotionTokens.EffectsFast.At(this));
        if (_strokeAnimation.Target != stroke)
            _ = _strokeAnimation.AnimateTo(stroke, MaterialMotionTokens.SpatialFast.At(this));
    }

    private float AffixProgress => _affixAnimation?.Value ?? _affixTarget;

    private float PlaceholderProgress => _placeholderAnimation?.Value ?? _placeholderTarget;

    // Source: internal/TextFieldImpl.kt, InputPhase and placeholderOpacity.
    private enum InputPhase : byte { Focused, UnfocusedEmpty, UnfocusedNotEmpty }

    /// <summary>
    /// Fades the placeholder with the input phase: in when the field is focused, and in an unfocused empty field only
    /// under a label that never expands. Entering focus and emptying an unfocused field fade on SlowEffects, others on
    /// FastEffects.
    /// </summary>
    private void UpdatePlaceholderState(bool animate)
    {
        InputPhase phase = _focusTarget.IsFocused ? InputPhase.Focused
            : _editor.Text.Length == 0 ? InputPhase.UnfocusedEmpty : InputPhase.UnfocusedNotEmpty;
        bool showsExpandedLabel = _labelText.Length > 0 && LabelIsInside && !_alwaysMinimized;
        float target = phase switch
        {
            InputPhase.Focused => 1,
            InputPhase.UnfocusedEmpty => showsExpandedLabel ? 0 : 1,
            _ => 0,
        };
        bool slow = (_phase, phase) is (InputPhase.UnfocusedEmpty, InputPhase.Focused)
            or (InputPhase.UnfocusedNotEmpty, InputPhase.UnfocusedEmpty);
        _phase = phase;
        if (_placeholderAnimation is not { } animation)
        {
            _placeholderTarget = target;
            UpdatePlaceholder();
            return;
        }

        if (animation.Target == target)
            return;
        if (animate)
            _ = animation.AnimateTo(target, slow ? MaterialMotionTokens.EffectsSlow.At(this) : MaterialMotionTokens.EffectsFast.At(this));
        else
        {
            animation.SnapTo(target);
            UpdatePlaceholder();
        }
    }

    /// <summary>The editor's text role for the current tone and state: tonal uses OnBackground while focused or in error.</summary>
    private void UpdateEditorTextColor()
    {
        ColorToken color = MaterialColors.OnSurface;
        if (_tonal.Value && (IsError || _focusTarget.IsFocused))
            color = MaterialColors.OnBackground;
        _editor.Foreground(color);
        // Source: FilledTextFieldTokens.kt and OutlinedTextFieldTokens.kt, CaretColor and ErrorFocusCaretColor.
        _editor.CaretColor(IsError ? MaterialColors.Error : MaterialColors.Primary);
    }

    /// <summary>Animates the prefix and suffix with the label's visibility; Compose fades them on FastEffects.</summary>
    private void UpdateAffixState()
    {
        bool shows = _prefixText.Value.Length > 0 || _suffixText.Value.Length > 0;
        SetAffixProgress(shows && _floats.Value ? 1 : 0, animate: shows && _labelText.Length > 0);
    }

    private void SetAffixProgress(float value, bool animate)
    {
        if (_affixAnimation is not { } animation)
        {
            _affixTarget = value;
            _prefix.GroupOpacity = value;
            _suffix.GroupOpacity = value;
            return;
        }

        if (animate)
        {
            _ = animation.AnimateTo(value, MaterialMotionTokens.EffectsFast.At(this));
            return;
        }

        animation.SnapTo(value);
        _prefix.GroupOpacity = value;
        _suffix.GroupOpacity = value;
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        // A retained field may have changed while it was off the page.
        UpdateFloatState();
        _labelAnimation = Animated.Create(_labelProgressTarget, WindowHost?.Clock);
        _affixAnimation = Animated.Create(_affixTarget, WindowHost?.Clock);
        _placeholderAnimation = Animated.Create(_placeholderTarget, WindowHost?.Clock);
        _focusAnimation = Animated.Create(_focusTarget.IsFocused ? 1 : 0, WindowHost?.Clock);
        _errorAnimation = Animated.Create(IsError ? 1 : 0, WindowHost?.Clock);
        _strokeAnimation = Animated.Create(TargetStroke, WindowHost?.Clock);
        _fieldEffect = Effect.Start(OnFieldProgressChanged);
        _decorationEffect = Effect.Start(OnDecorationProgressChanged);
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _fieldEffect?.Dispose();
        _fieldEffect = null;
        // Ours: the old clock cannot finish a detached field's transition. Resume at the target.
        _labelProgressTarget = _labelAnimation?.Target ?? _labelProgressTarget;
        _affixTarget = _affixAnimation?.Target ?? _affixTarget;
        _placeholderTarget = _placeholderAnimation?.Target ?? _placeholderTarget;
        _placeholderAnimation?.Stop();
        _placeholderAnimation = null;
        _labelAnimation?.Stop();
        _labelAnimation = null;
        _affixAnimation?.Stop();
        _affixAnimation = null;
        _decorationEffect?.Dispose();
        _decorationEffect = null;
        _focusAnimation?.Stop();
        _focusAnimation = null;
        _errorAnimation?.Stop();
        _errorAnimation = null;
        _strokeAnimation?.Stop();
        _strokeAnimation = null;
    }

    private void OnDecorationProgressChanged()
    {
        // The decoration's own tick: only its paint follows these, so the layout is left alone.
        _ = _focusAnimation?.Value;
        _ = _errorAnimation?.Value;
        _ = _strokeAnimation?.Value;
        _decoration.Invalidate();
    }

    private void OnFieldProgressChanged()
    {
        // The animations' own tick: the label's size and place, the outline's cutout, the placeholder and the auxiliary
        // text follow them every frame.
        _ = _labelAnimation?.Value;
        float affix = AffixProgress;
        _prefix.GroupOpacity = affix;
        _suffix.GroupOpacity = affix;
        UpdatePlaceholder();
        InvalidateLayout();
        _decoration.Invalidate();
    }

    private void SetLabelProgress(float value, bool animate)
    {
        if (_labelAnimation is not { } animation)
        {
            _labelProgressTarget = value;
            return;
        }

        if (animate)
            _ = animation.AnimateTo(value, MaterialMotionTokens.SpatialFast.At(this));
        else
            animation.SnapTo(value);
    }

    // Source: internal/TextFieldImpl.kt, showPlaceholder: the placeholder is composed, and so announced, while its
    // opacity is above zero.
    private void UpdatePlaceholder()
    {
        float opacity = PlaceholderProgress;
        _editor.PlaceholderOpacity = Math.Clamp(opacity, 0, 1);
        _editor.PlaceholderText = opacity > 0 ? _placeholder : "";
    }

    private void OnFieldFocusChanged(bool focused)
    {
        UpdateFloatState();
        UpdateEditorTextColor();
        UpdateDecorationState(animate: true);
        _decoration.Invalidate();
    }

    /// <summary>
    /// Minimizes the label, and shows the placeholder, prefix and suffix with it, when the field is focused, holds text or
    /// is composing, has no label, or has a label that never expands: one above the container or one always minimized.
    /// The editor's bounds are not touched: only the label's row, its size and the outline's cutout change.
    /// </summary>
    private void UpdateFloatState()
    {
        // Source: internal/TextFieldImpl.kt, TextFieldLabelPosition.showExpandedLabel: false for Above, and
        // !isAlwaysMinimized for Inside and Cutout. Where it is false labelProgress, placeholderOpacity and affixOpacity
        // are 1 in every InputPhase, so the label is body small and the placeholder and affixes show in an empty,
        // unfocused field.
        bool showsExpandedLabel = _labelText.Length > 0 && LabelIsInside && !_alwaysMinimized;
        bool floats = !showsExpandedLabel || _focusTarget.IsFocused || _editor.Text.Length > 0 || _editor.IsComposing;
        UpdatePlaceholderState(animate: IsMounted);
        if (_floats.Value == floats)
            return;

        _floats.Value = floats;
        // Source: androidx.compose.material3 1.5.0, internal/TextFieldImpl.kt labelProgress uses FastSpatial.
        SetLabelProgress(floats ? 1 : 0, animate: _labelText.Length > 0);
        UpdateAffixState();
        _decoration.Invalidate();
        InvalidateLayout();
    }

    private Style PickLabelStyle()
    {
        bool error = _errorText.Value.Length > 0;
        if (_tonal.Value)
        {
            return (_floats.Value, error) switch
            {
                (false, false) => MaterialTextFieldStyles.TonalLabelResting,
                (true, false) => MaterialTextFieldStyles.TonalLabelFloating,
                (false, true) => MaterialTextFieldStyles.TonalLabelRestingError,
                _ => MaterialTextFieldStyles.TonalLabelFloatingError,
            };
        }

        return (Variant, _floats.Value, error) switch
        {
            (MaterialTextFieldVariant.Filled, false, false) => MaterialTextFieldStyles.FilledLabelResting,
            (MaterialTextFieldVariant.Filled, true, false) => MaterialTextFieldStyles.FilledLabelFloating,
            (MaterialTextFieldVariant.Filled, false, true) => MaterialTextFieldStyles.FilledLabelRestingError,
            (MaterialTextFieldVariant.Filled, true, true) => MaterialTextFieldStyles.FilledLabelFloatingError,
            (MaterialTextFieldVariant.Outlined, false, false) => MaterialTextFieldStyles.OutlinedLabelResting,
            (MaterialTextFieldVariant.Outlined, true, false) => MaterialTextFieldStyles.OutlinedLabelFloating,
            (MaterialTextFieldVariant.Outlined, false, true) => MaterialTextFieldStyles.OutlinedLabelRestingError,
            _ => MaterialTextFieldStyles.OutlinedLabelFloatingError,
        };
    }

    private Style PickSupportingStyle() => _tonal.Value ? MaterialTextFieldStyles.TonalSupporting : MaterialTextFieldStyles.StandardSupporting;

    private Style PickErrorStyle() => _tonal.Value ? MaterialTextFieldStyles.TonalError : MaterialTextFieldStyles.StandardError;

    private Style PickAffixStyle() => !_tonal.Value
        ? MaterialTextFieldStyles.StandardAffix
        : _errorText.Value.Length > 0 ? MaterialTextFieldStyles.TonalAffixError : MaterialTextFieldStyles.TonalAffix;

    /// <summary>The help first, then the error, as the field's accessible description; an error also makes it invalid.</summary>
    private void DescribeFieldSemantics(SemanticsBuilder semantics)
    {
        string prefix = _prefixText.Value;
        string suffix = _suffixText.Value;
        // The editor expands tokens, formats the displayed text and leaves a password's value unset.
        if ((prefix.Length > 0 || suffix.Length > 0) && semantics.CurrentValue is { } value)
            semantics.Value(prefix + value + suffix);

        string help = _supportingText.Value;
        string error = _errorText.Value;
        string description = help.Length == 0 ? error : error.Length == 0 ? help : help + "\n" + error;
        semantics.Description(description.Length > 0 ? description : null);
        if (error.Length > 0)
            semantics.Invalid();
    }

    internal void SetIcon(bool leading, VectorPath? glyph, string? accessibleName, Action? onClick) =>
        SetSlot(leading, glyph is null ? null : new IconNode { IconPath = glyph }, accessibleName, onClick);

    /// <summary>
    /// Puts a node in one of the field's 48 px icon slots. A control whose glyph moves — the exposed dropdown's chevron
    /// that turns over while the menu opens — supplies its own node instead of a fixed path.
    /// </summary>
    internal void SetSlot(bool leading, Node? content, string? accessibleName, Action? onClick)
    {
        Node? existing = leading ? _leading : _trailing;
        if (existing is not null)
        {
            RemoveChildAt(IndexOf(existing));
            SetSlotState(leading, null, interactive: false);
        }

        if (content is null)
        {
            InvalidateLayout();
            return;
        }

        if (onClick is not null && string.IsNullOrEmpty(accessibleName))
            throw new ArgumentException("An interactive icon needs an accessible name.", nameof(accessibleName));

        content.Width(MaterialTextFieldTokens.IconSlot)
            .Height(MaterialTextFieldTokens.IconSlot);
        if (content is IconNode icon)
        {
            icon.Padding((MaterialTextFieldTokens.IconSlot - MaterialTextFieldTokens.IconSize) / 2);
        }
        content.Style(() => _tonal.Value
            ? ((leading ? false : _errorText.Value.Length > 0) ? MaterialTextFieldStyles.TonalErrorIcon : MaterialTextFieldStyles.TonalIcon)
            : ((leading ? false : _errorText.Value.Length > 0) ? MaterialTextFieldStyles.StandardErrorIcon : MaterialTextFieldStyles.StandardIcon));
        if (onClick is null)
        {
            content.AccessibilityHidden();
        }
        else
        {
            content.Clickable(onClick).AccessibleName(accessibleName);
        }

        bool interactive = onClick is not null;
        InsertChild(IconIndex(leading, interactive), content);
        SetSlotState(leading, content, interactive);
        InvalidateLayout();
    }

    private void SetSlotState(bool leading, Node? content, bool interactive)
    {
        if (leading)
        {
            _leading = content;
            _leadingInteractive = interactive;
        }
        else
        {
            _trailing = content;
            _trailingInteractive = interactive;
        }
    }

    private int IndexOf(Node node)
    {
        ReadOnlySpan<Node> nodes = Children;
        for (int i = 0; i < nodes.Length; i++)
        {
            if (ReferenceEquals(nodes[i], node))
                return i;
        }

        return -1;
    }

    /// <summary>
    /// Where a slot goes in the paint order: a decorative icon below the editor, so a press on it focuses the field, and
    /// an interactive one above the editor, so it receives the press and is a tab stop.
    /// </summary>
    private int IconIndex(bool leading, bool interactive)
    {
        if (!interactive)
        {
            // After the decoration and, for the trailing slot, after a decorative leading icon.
            return !leading && _leading is not null && !_leadingInteractive ? IndexOf(_leading) + 1 : 1;
        }

        int afterEditor = IndexOf(_editor) + 1;
        return !leading && _leading is not null && _leadingInteractive ? IndexOf(_leading) + 1 : afterEditor;
    }
}

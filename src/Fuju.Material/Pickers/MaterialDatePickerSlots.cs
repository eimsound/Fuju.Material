using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A caller's title and headline for a date picker, in place of the picker's own.</summary>
/// <param name="title">Builds the title; a builder that returns <see langword="null"/> leaves the title out, and
/// <see langword="null"/> keeps the picker's own.</param>
/// <param name="headline">Builds the headline, in the same way.</param>
internal readonly struct MaterialDatePickerSlots(Func<Node?>? title, Func<Node?>? headline)
{
    internal Func<Node?>? Title { get; } = title;

    internal Func<Node?>? Headline { get; } = headline;

    /// <summary>A caller's title, in the type and colour the header gives it.</summary>
    /// <remarks>Source: DatePicker.kt, DatePickerHeader: the title is in HeaderSupportingTextFont and
    /// titleContentColor, at the bottom start of its box. The caller's title brings its own padding, as
    /// DatePickerDefaults.DatePickerTitle does.</remarks>
    internal Node? TitleOf(Func<Node?> build) => build() is { } node
        ? Stack(node).AlignItems(Align.Start).TextStyle(MaterialTypography.LabelLarge)
            .Foreground(MaterialColors.OnSurfaceVariant)
        : null;

    /// <summary>A caller's headline, in the type and colour the header gives it.</summary>
    /// <remarks>Source: DatePicker.kt, DateEntryContainer: the headline is in the picker's headline style and
    /// headlineContentColor, and takes the row beside the mode toggle.</remarks>
    internal Node? HeadlineOf(Func<Node?> build, TextStyleToken style) => build() is { } node
        ? Stack(node).AlignItems(Align.Start).TextStyle(style).Foreground(MaterialColors.OnSurfaceVariant)
        : null;
}

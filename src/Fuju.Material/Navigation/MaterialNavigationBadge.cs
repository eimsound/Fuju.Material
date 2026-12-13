using System.Globalization;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A badge on a navigation destination: the small dot, a count or a short value. A bar or rail destination wears it on
/// its icon; a drawer destination shows a count or value after its label.
/// </summary>
/// <remarks>
/// In the reference the badge is content the caller composes: a <c>BadgedBox</c> around the icon of a
/// <c>NavigationBarItem</c>, <c>ShortNavigationBarItem</c>, <c>NavigationRailItem</c> or <c>WideNavigationRailItem</c>,
/// and the <c>badge</c> slot of a <c>NavigationDrawerItem</c>. Here a destination is data, so the badge is too.
/// </remarks>
public sealed class MaterialNavigationBadge
{
    private readonly Func<string>? _value;
    private readonly Func<int>? _count;

    private MaterialNavigationBadge(Func<string>? value, Func<int>? count)
    {
        _value = value;
        _count = count;
    }

    /// <summary>The small badge: a dot with no content.</summary>
    public static MaterialNavigationBadge Dot { get; } = new(null, null);

    /// <summary>A badge showing a count.</summary>
    /// <param name="count">The count.</param>
    public static MaterialNavigationBadge Count(int count) => new(null, () => count);

    /// <summary>A badge showing a count that changes.</summary>
    /// <param name="count">The count; tracked.</param>
    public static MaterialNavigationBadge Count(Func<int> count)
    {
        ArgumentNullException.ThrowIfNull(count);
        return new(null, count);
    }

    /// <summary>A badge showing a short value, such as "New".</summary>
    /// <param name="value">The value.</param>
    public static MaterialNavigationBadge Value(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        return new(() => value, null);
    }

    /// <summary>Whether this is the dot, which has nothing to show after a drawer destination's label.</summary>
    internal bool IsDot => _value is null && _count is null;

    /// <summary>The badge an icon wears; a new node each time, since a node has one parent.</summary>
    internal Node CreateForIcon() => _count is { } count
        ? MaterialBadge.Number(count)
        : _value is { } value ? MaterialBadge.Content(value) : MaterialBadge.Dot();

    /// <summary>The text a drawer destination shows after its label; tracked.</summary>
    internal string Text() => _count is { } count
        ? count().ToString(CultureInfo.CurrentCulture)
        : _value?.Invoke() ?? string.Empty;

    /// <summary>An icon with this badge on its top-end corner, taking the icon's own size.</summary>
    internal static Node Attach(Node icon, MaterialNavigationBadge? badge) =>
        badge is null ? icon : MaterialBadge.Attached(icon, badge.CreateForIcon());
}

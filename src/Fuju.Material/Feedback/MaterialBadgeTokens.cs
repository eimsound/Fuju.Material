using Fuju.Theming;

namespace Fuju.Material;

// Source: pinned AndroidX Material3 1.5.0 BadgeTokens.kt and Badge.kt at 919e948eaa351c590e7e6fc89d4014fad7a6e78c.
/// <summary>Generated Material 3 badge dimensions and colors (BadgeTokens.kt).</summary>
public static class MaterialBadgeTokens
{
    /// <summary>Small dot diameter.</summary>
    public const float Size = 6;
    /// <summary>Content badge minimum diameter.</summary>
    public const float LargeSize = 16;
    /// <summary>Horizontal content inset.</summary>
    public const float HorizontalPadding = 4;
    /// <summary>Dot offset from the anchor corner.</summary>
    public const float DotOffset = 6;
    /// <summary>Content badge horizontal anchor offset.</summary>
    public const float ContentHorizontalOffset = 12;
    /// <summary>Content badge vertical anchor offset.</summary>
    public const float ContentVerticalOffset = 14;
    /// <summary>Badge container uses the error role.</summary>
    public static readonly ColorToken Container = MaterialColors.Error;
    /// <summary>Badge text uses on-error.</summary>
    public static readonly ColorToken Content = MaterialColors.OnError;
}

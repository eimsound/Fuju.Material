namespace Fuju.Material;

internal static class MaterialSemantics
{
    // Ours: a binding to AccessibleName would write the default back over an application's
    // .AccessibleName(...) on mount or on a language change. Read defaults only when needed.
    internal static T DefaultName<T>(this T node, Func<string> name) where T : Node =>
        node.Semantics(s =>
        {
            if (s.CurrentName is null)
                s.Name(name());
        });
}

using Godot;

namespace Uzay.Game;

/// <summary>Parça adı: varyant parçalarda (C7, "laser@hardened") temel ad + varyant eki.</summary>
public static class PartNames
{
    public static string Name(string id)
    {
        int at = id.IndexOf('@');
        if (at < 0) return TranslationServer.Translate("PART_" + id.ToUpperInvariant());
        return TranslationServer.Translate("PART_" + id[..at].ToUpperInvariant()) + " · " + TranslationServer.Translate("VARIANT_" + id[(at + 1)..].ToUpperInvariant());
    }
}

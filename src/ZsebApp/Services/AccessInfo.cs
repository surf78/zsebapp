using ZsebApp.Models;

namespace ZsebApp.Services;

/// <summary>
/// Az aktuális felhasználó jogai. Admin = a közös tár tulajdonosa, vagy aki nincs bejelentkezve (csak helyi tárolás).
/// A védelem csak a felületen van (a Firestore szabályok nem tiltják az írást).
/// </summary>
public sealed record AccessInfo(bool IsAdmin, bool ReadOnly, IReadOnlyCollection<string> HiddenTabs)
{
    public static readonly AccessInfo Full = new(true, false, []);

    /// <summary>Útvonal első része ("" = Teendők, "beallitasok", …) alapján: láthatja-e.</summary>
    public bool CanSeePath(string firstSegment)
    {
        if (firstSegment == "beallitasok") return IsAdmin;
        var tab = AppTabs.Hideable.FirstOrDefault(t => t.Path == firstSegment);
        return tab.Key is null || !HiddenTabs.Contains(tab.Key);
    }

    public static AccessInfo For(SyncState s, AppSettings settings)
    {
        if (!s.Connected || s.IsOwner) return Full;
        var m = (settings.MemberAccess ?? []).FirstOrDefault(x => string.Equals(x.Email, s.Email, StringComparison.OrdinalIgnoreCase));
        // Beállítás nélküli tagnál is: az új fülek (pl. Barátok) csak a tulajdonos engedélyével látszanak.
        m ??= new MemberAccess { Email = s.Email ?? "" };
        return new AccessInfo(false, m.ReadOnly, m.EffectiveHidden());
    }
}

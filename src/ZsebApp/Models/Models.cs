namespace ZsebApp.Models;

public sealed class TodoItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public bool Done { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? CompletedAt { get; set; }
    /// <summary>Ki vette fel (közös használatnál a bejelentkezett felhasználó neve).</summary>
    public string? CreatedBy { get; set; }
    /// <summary>Teendő-csoport (pl. „Bevásárlás”); null = csoport nélkül.</summary>
    public string? Group { get; set; }
}

public sealed class Note
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public bool IsEmpty => string.IsNullOrWhiteSpace(Title) && string.IsNullOrWhiteSpace(Body);
}

public sealed class Expense
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Összeg forintban.</summary>
    public int Amount { get; set; }
    public string Category { get; set; } = Categories.Default;
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Now);
    public string Description { get; set; } = "";
}

/// <summary>Egy banki SMS (K&amp;H) feldolgozva: terhelés vagy jóváírás, összeg, egyenleg. A Bank naplóban jelenik meg.</summary>
public sealed class BankEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Mikor érkezett az SMS (a Parancsok küldi; ha nincs, a feldolgozás ideje).</summary>
    public DateTime ReceivedAt { get; set; } = DateTime.Now;
    /// <summary>A tranzakció időpontja az SMS szövegéből (ha benne van).</summary>
    public DateTime? TransactionAt { get; set; }
    /// <summary>"Terhelés", "Jóváírás" vagy "Ismeretlen" (lásd <see cref="BankKinds"/>).</summary>
    public string Kind { get; set; } = BankKinds.Unknown;
    /// <summary>Az összeg forintban, pozitív szám (az irányt a <see cref="Kind"/> adja).</summary>
    public long Amount { get; set; }
    /// <summary>Az SMS-ben szereplő felhasználható összeg / egyenleg.</summary>
    public long? Balance { get; set; }
    /// <summary>Kereskedő / partner / közlemény, ha kiolvasható.</summary>
    public string Merchant { get; set; } = "";
    /// <summary>Az SMS teljes szövege.</summary>
    public string Text { get; set; } = "";
    /// <summary>Terhelésnél az ebből létrehozott kiadás azonosítója.</summary>
    public Guid? ExpenseId { get; set; }
    /// <summary>Csak ennél a tételnél megadott név (felülírja a párosítást).</summary>
    public string? Label { get; set; }
    /// <summary>Honnan jött: null = SMS / kézi beillesztés, egyébként <see cref="BankSources"/> (bank API, Apple Pay, push).</summary>
    public string? Source { get; set; }
    /// <summary>Az Enable Banking tranzakció kulcsa – az EB tételen, és azon az SMS tételen, amelyikkel párba állt.</summary>
    public string? Ref { get; set; }
    /// <summary>Függő (még nem könyvelt, pl. kártyás zárolás) Enable Banking tétel kulcsa; a könyvelt tétel ehhez kapcsolódik.</summary>
    public string? PendingRef { get; set; }
    /// <summary>Még nincs könyvelve (a K&amp;H app már levonja). A könyvelt tétel érkezésekor false lesz.</summary>
    public bool Pending { get; set; }

    public DateTime When => TransactionAt ?? ReceivedAt;
    /// <summary>Csak dátum ismert (az Enable Banking könyvelési napot ad, időpontot nem).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool DateOnlyKnown => Source == BankSources.EnableBanking && TransactionAt is { TimeOfDay.Ticks: 0 };
}

public static class BankSources
{
    /// <summary>Enable Banking – a bank API-ja (Google Apps Script), könyvelt tételek.</summary>
    public const string EnableBanking = "eb";
    /// <summary>Apple Pay fizetés – iPhone Parancsok, Tárca „Tranzakció” automatizálás.</summary>
    public const string ApplePay = "applepay";
    /// <summary>A K&amp;H mobilbank push-üzenete – iPhone Parancsok, iOS 27 „Értesítés” automatizálás.</summary>
    public const string Push = "push";

    /// <summary>A naplóban látható csatornanév; SMS-nél (null) is.</summary>
    public static string Label(string? source) => source switch
    {
        EnableBanking => "bank API",
        ApplePay => "Apple Pay",
        Push => "push",
        _ => "SMS",
    };
}

/// <summary>Párosítás: ha a banki SMS partnere <see cref="Match"/>, a naplóban és a kiadásoknál <see cref="Name"/> látszik.</summary>
public sealed class BankAlias
{
    /// <summary>A partner neve, ahogy az SMS-ben szerepel.</summary>
    public string Match { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>A kiadás kategóriája ennél a partnernél (null = a tipp marad).</summary>
    public string? Category { get; set; }
}

public static class BankKinds
{
    public const string Debit = "Terhelés";
    public const string Credit = "Jóváírás";
    public const string Unknown = "Ismeretlen";
}

/// <summary>Egy hónap számlája / utalása, pl. Ház (Petrőczy) – Gázszámla – 2026-10 – Rendezetlen – 12 340 Ft.</summary>
public sealed class Bill
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    /// <summary>Csoport, pl. "Ház (Petrőczy)", "Rendszeres utalás". Üres = Egyéb.</summary>
    public string Group { get; set; } = "";
    /// <summary>Összeg forintban.</summary>
    public int Amount { get; set; }
    /// <summary>false = Rendezetlen (alapértelmezett), true = Fizetve.</summary>
    public bool Paid { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? PaidAt { get; set; }

    /// <summary>Túlfizetés: fizetve, de a kelleténél többet (zöld, mint a Fizetve). Csak Paid = true mellett értelmes.</summary>
    public bool Overpaid { get; set; }

    /// <summary>Fizetési határidő (nem kötelező). JSON-ban "date" néven – a korábbi verzió ezt használta.</summary>
    [System.Text.Json.Serialization.JsonPropertyName("date")]
    public DateOnly? DueDate { get; set; }

    /// <summary>Melyik hónap számlája, "yyyy-MM". Régi adatoknál üres – ott a határidő / rögzítés hónapja számít.</summary>
    public string? Month { get; set; }

    /// <summary>Ha fix tételből (sablonból) jött létre, annak azonosítója.</summary>
    public Guid? TemplateId { get; set; }

    /// <summary>A számla dátuma szűréshez: határidő, ha nincs, a hónap 1-je, ha az sincs, a rögzítés napja.</summary>
    public DateOnly EffectiveDate =>
        DueDate ?? (Month is { } m && BillMonth.TryParse(m, out var d) ? d : DateOnly.FromDateTime(CreatedAt));

    public string EffectiveMonth => Month ?? BillMonth.Key(EffectiveDate);
}

/// <summary>Fix (minden hónapban esedékes) tétel, pl. Ház (Petrőczy) – Víz.</summary>
public sealed class BillTemplate
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Group { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>Alapértelmezett összeg (pl. rendszeres utalásnál); null, ha havonta változik.</summary>
    public int? DefaultAmount { get; set; }
    /// <summary>Hónapok ("2026-12"), amelyekben ez a fix tétel nem jelenik meg (törölve csak abból a hónapból).</summary>
    public List<string>? SkipMonths { get; set; }
    /// <summary>A határidő napja a hónapban (1–31); null, ha nincs megadva.</summary>
    public int? DueDay { get; set; }
}

public static class BillDefaults
{
    public const string OtherGroup = "Egyéb";

    /// <summary>Az első indításkor létrehozott fix tételek: üres (2026-12 óta – az új, külön ZsebApp nulláról indul;
    /// a meglévő háztartások tételei a közös tárból jönnek).</summary>
    public static List<BillTemplate> Create() => [];
}

/// <summary>Hónap-kulcs ("2026-10") kezelése.</summary>
public static class BillMonth
{
    public static string Key(DateOnly d) => $"{d.Year:D4}-{d.Month:D2}";

    public static bool TryParse(string key, out DateOnly firstDay)
    {
        firstDay = default;
        if (key.Length != 7 || key[4] != '-') return false;
        if (!int.TryParse(key[..4], out var y) || !int.TryParse(key[5..], out var m) || m is < 1 or > 12) return false;
        firstDay = new DateOnly(y, m, 1);
        return true;
    }
}

/// <summary>Jelszó és egyéb beállítások.</summary>
public sealed class AppSettings
{
    /// <summary>A „Minden adat törlése” jelszavának SHA-256 kivonata (nem a jelszó maga).</summary>
    public string? DeletePasswordHash { get; set; }

    /// <summary>A teendők csoportjai (a sorrend a létrehozásé). Régi beállításokban nincs – üres lista.</summary>
    public List<string> TodoGroups { get; set; } = [];

    /// <summary>Bank napló: partner → saját név párosítások (pl. „Unicredit Bank Hungary Zrt., Budapest” → „PayPal számla”).</summary>
    public List<BankAlias> BankAliases { get; set; } = [];

    /// <summary>A K&amp;H számla legutóbbi egyenlege a bank API-ból (Enable Banking, minden lekérésnél), és mikor kértük le.</summary>
    public long? BankBalance { get; set; }
    public DateTime? BankBalanceAt { get; set; }

    /// <summary>„Alap” (külön, nulláról indított) ZsebApp: nincs Iskola fül és bank kapcsolat, a mérőket a felhasználó veszi fel.
    /// István háztartásában false (régi beállításokban nincs).</summary>
    public bool Basic { get; set; }

    /// <summary>Saját mérőlista; null = a beépített lista (<see cref="MeterTypes.Builtin"/>).</summary>
    public List<MeterDef>? CustomMeters { get; set; }

    /// <summary>Izabella Google Maps helymegosztási linkje (Iskola → „Izabella helye” gomb). Csak a közös tárban van, a repóban nem.</summary>
    public string? LocationLink { get; set; }

    /// <summary>A közös tár tulajdonosának e-mail címe (a tulajdonos telefonja írja be; a barát-értesítőkhöz).</summary>
    public string? OwnerEmail { get; set; }

    /// <summary>Határidők / emlékeztetők (Határidők fül). Régi beállításokban nincs – üres lista.</summary>
    public List<Reminder> Reminders { get; set; } = [];

    /// <summary>Jogosultságok a közös tár tagjainak (a tulajdonos = admin, rá nem vonatkozik). Akinek nincs sora: írhat, mindent lát.</summary>
    public List<MemberAccess> MemberAccess { get; set; } = [];

    /// <summary>Mérőórák diktálási határideje (minden hónap N. napjáig). Régi beállításokban nincs – üres lista.</summary>
    public List<MeterDeadline> MeterDeadlines { get; set; } = [];
}

/// <summary>Egy mérő diktálási határideje: minden hónap <see cref="Day"/>. napjáig (a hónapnál rövidebb hónapban az utolsó nap).</summary>
public sealed class MeterDeadline
{
    public string Meter { get; set; } = "";
    public int Day { get; set; }
}

/// <summary>Mérőóra-leolvasás, pl. Gáz – 12 345,678 m³ – 2026.10.21.</summary>
public sealed class MeterReading
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>A mérő neve: "Gáz", "Áram – Ház", "Víz – Locsoló (586)" vagy "Víz – Főóra (405)" (lásd <see cref="MeterTypes"/>).</summary>
    public string Meter { get; set; } = "";
    public decimal Value { get; set; }
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Now);
    public string Note { get; set; } = "";
}

public sealed record MeterType(string Name, string Unit, string Color, string Icon);

public static class MeterTypes
{
    /// <summary>
    /// Az aktuális háztartás mérői: ha a beállításokban saját lista van (<see cref="AppSettings.CustomMeters"/>, pl. egy
    /// újonnan létrehozott, külön ZsebAppban), az; különben a beépített lista (István háztartása). Az AppData állítja.
    /// </summary>
    public static IReadOnlyList<MeterType> All => custom ?? Builtin;

    private static IReadOnlyList<MeterType>? custom;

    public static void SetCustom(IEnumerable<MeterDef>? defs) =>
        custom = defs?.Select(d => new MeterType(d.Name, d.Unit, d.Color, d.Icon)).ToList();

    public static readonly IReadOnlyList<MeterType> Builtin =
    [
        new("Gáz", "m³", "#ff7a00", "flame"),
        new("Áram – Ház", "kWh", "#e0a800", "bolt"),
        new("Víz – Locsoló (586)", "m³", "#12a37a", "drop"),
        new("Víz – Főóra (405)", "m³", "#0a8fc4", "drop"),
    ];

    public static MeterType Get(string name) => All.FirstOrDefault(m => m.Name == name) ?? new MeterType(name, "", "#7a8a99", "gauge");

    /// <summary>Az új mérőnél választható fajták (ikon, szín, mértékegység).</summary>
    public static readonly IReadOnlyList<(string Label, string Unit, string Color, string Icon)> Kinds =
    [
        ("Gáz", "m³", "#ff7a00", "flame"),
        ("Áram", "kWh", "#e0a800", "bolt"),
        ("Víz", "m³", "#0a8fc4", "drop"),
        ("Egyéb", "", "#7a8a99", "gauge"),
    ];
}

/// <summary>Saját mérő (külön ZsebAppban a felhasználó veszi fel).</summary>
public sealed class MeterDef
{
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "";
    public string Color { get; set; } = "#7a8a99";
    public string Icon { get; set; } = "gauge";
}

/// <summary>Teljes adatmentés (export / import).</summary>
/// <remarks>
/// Kétféle mentés van: <see cref="BackupKinds.Data"/> (teendők, jegyzetek, kiadások, számlák, mérőórák) és
/// <see cref="BackupKinds.Settings"/> (fix számlatételek + törlési jelszó). A régi, típus nélküli mentés mindent tartalmaz.
/// </remarks>
public sealed class Backup
{
    public int Version { get; set; } = 1;
    /// <summary>"data" | "settings" | null (régi, teljes mentés).</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Kind { get; set; }
    public DateTime ExportedAt { get; set; } = DateTime.Now;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<TodoItem>? Todos { get; set; } = [];
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<Note>? Notes { get; set; } = [];
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<Expense>? Expenses { get; set; } = [];
    /// <summary>Régebbi mentésekben nincs benne – ilyenkor üres lista.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<Bill>? Bills { get; set; } = [];
    /// <summary>Régebbi mentésekben nincs benne – ilyenkor üres lista.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<MeterReading>? Meters { get; set; } = [];
    /// <summary>Fix számlatételek. Régebbi mentésekben nincs benne (null) – ilyenkor a jelenlegiek maradnak.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<BillTemplate>? BillTemplates { get; set; }
    /// <summary>Bank napló (K&amp;H SMS-ek). Régebbi mentésekben nincs benne (null) – ilyenkor a jelenlegi marad.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<BankEntry>? Bank { get; set; }
    /// <summary>Program-beállítások (törlési jelszó). Csak a beállítás-mentésben van.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public AppSettings? Settings { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsSettings => Kind == BackupKinds.Settings;
}

public static class BackupKinds
{
    public const string Data = "data";
    public const string Settings = "settings";
}

public sealed record Category(string Name, string Color);

public static class Categories
{
    public const string Default = "Egyéb";

    public static readonly IReadOnlyList<Category> All =
    [
        new("Élelmiszer", "#34c759"),
        new("Közlekedés", "#007aff"),
        new("Rezsi", "#ff9500"),
        new("Szórakozás", "#af52de"),
        new("Egészség", "#ff2d55"),
        new("Ruházat", "#5ac8fa"),
        new("Egyéb", "#8e8e93"),
    ];

    public static string ColorOf(string name) =>
        All.FirstOrDefault(c => c.Name == name)?.Color ?? "#8e8e93";
}

/// <summary>Iskola (KRÉTA) – házi feladat. A kreta-sync írja a Firestore-ba (households/{hid}/iskola_hazi), az app csak olvassa.</summary>
public sealed class IskolaHazi
{
    public string Id { get; set; } = "";
    public string? Tantargy { get; set; }
    public string? Tanar { get; set; }
    public string? Szoveg { get; set; }
    public DateTime? FeladasDatum { get; set; }
    public DateTime? Hatarido { get; set; }
    /// <summary>A határidő napja magyar idő szerint ("yyyy-MM-dd").</summary>
    public string? HataridoNap { get; set; }
    public int? CsatolmanyDb { get; set; }
    public DateTime? ElsoLatva { get; set; }
    public bool Olvasott { get; set; }
}

/// <summary>Iskola (KRÉTA) – jegy / értékelés (households/{hid}/iskola_jegyek).</summary>
public sealed class IskolaJegy
{
    public string Id { get; set; } = "";
    public string? Tantargy { get; set; }
    /// <summary>Pl. "Jeles(5)".</summary>
    public string? Ertek { get; set; }
    public int? SzamErtek { get; set; }
    public int? Suly { get; set; }
    public string? Tema { get; set; }
    public string? Tipus { get; set; }
    public string? Tanar { get; set; }
    public DateTime? Datum { get; set; }
    public string? DatumNap { get; set; }
    public DateTime? ElsoLatva { get; set; }
    public bool Olvasott { get; set; }
}

public sealed class IskolaStatus
{
    public DateTime? UtolsoSzinkron { get; set; }
    public string? UtolsoHiba { get; set; }
    public DateTime? UtolsoHibaIdo { get; set; }
}

/// <summary>A JS-ből érkező teljes iskolai állapot.</summary>
public sealed class IskolaData
{
    public List<IskolaHazi> Hazi { get; set; } = [];
    public List<IskolaJegy> Jegyek { get; set; } = [];
    public IskolaStatus? Status { get; set; }
}

/// <summary>Egy tag jogai: csak olvasás, illetve a rejtett felületek (<see cref="AppTabs"/> kulcsai).</summary>
public sealed class MemberAccess
{
    public string Email { get; set; } = "";
    public bool ReadOnly { get; set; }
    public List<string> HiddenTabs { get; set; } = [];

    /// <summary>
    /// A fülek, amelyekről a tulajdonos már döntött ennél a tagnál. Ami nincs benne (később jött új fül, pl. Barátok),
    /// az alapból REJTETT – a tulajdonosnak kell bekapcsolnia. null = régi mentés (a Barátok előtti fülek).
    /// </summary>
    public List<string>? KnownTabs { get; set; }

    private static readonly string[] LegacyKnown = ["teendok", "hataridok", "jegyzetek", "kiadasok", "szamlak", "iskola"];

    /// <summary>A ténylegesen rejtett fülek: a kifejezetten elrejtettek + az új, még nem engedélyezett fülek.</summary>
    public List<string> EffectiveHidden()
    {
        var hidden = (HiddenTabs ?? []).Select(t => t == "jegyzetek" ? "hataridok" : t).ToList();
        var known = KnownTabs ?? new List<string>(LegacyKnown);
        // Régi „Barát” tag: minden más fül kifejezetten rejtve volt, csak a Barátok látszott.
        if (KnownTabs is null && LegacyKnown.Where(k => k != "jegyzetek").All(hidden.Contains)) known.Add("baratok");
        return hidden
            .Concat(AppTabs.Hideable.Select(t => t.Key).Where(k => !known.Contains(k)))
            .Distinct().ToList();
    }

    /// <summary>Az új fülek rejtését kifejezetté teszi, és minden mostani fület ismertnek jelöl (módosítás előtt).</summary>
    public void Normalize()
    {
        HiddenTabs = EffectiveHidden();
        KnownTabs = AppTabs.Hideable.Select(t => t.Key).ToList();
    }
}

/// <summary>A tagonként elrejthető felületek (kulcs, felirat). A Beállításokat csak az admin látja.</summary>
public static class AppTabs
{
    public static readonly IReadOnlyList<(string Key, string Label, string Path)> Hideable =
    [
        ("teendok", "Teendők", ""),
        ("hataridok", "Határidők", "hataridok"),
        ("kiadasok", "Kiadások", "kiadasok"),
        ("szamlak", "Számlák", "szamlak"),
        ("iskola", "Iskola", "iskola"),
        ("baratok", "Barátok", "baratok"),
    ];
}

/// <summary>
/// Határidő-emlékeztető, pl. „Mérőóra diktálás” minden hónap 12-éig. Ismétlődőnél minden alkalom (havonta, hetente…)
/// külön elvégezhető (<see cref="DoneDates"/>). A lejárat előtt 3 nappal e-mail is megy (Apps Script).
/// </summary>
public sealed class Reminder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    /// <summary>Az (első) határidő; ismétlődőnél ettől kezdve van minden alkalom.</summary>
    public DateOnly Due { get; set; }
    /// <summary><see cref="ReminderRepeat"/>: none | weekly | monthly | yearly.</summary>
    public string Repeat { get; set; } = ReminderRepeat.None;
    /// <summary>Havi / éves ismétlésnél az eredeti nap (pl. 31 → rövid hónapban az utolsó nap).</summary>
    public int? AnchorDay { get; set; }
    /// <summary>Összeg forintban (nem kötelező), pl. a befizetendő számla.</summary>
    public long? Amount { get; set; }
    public string Note { get; set; } = "";
    /// <summary>Régi mező (egyszeri elvégezve) – a <see cref="DoneDates"/> váltotta fel.</summary>
    public bool Done { get; set; }
    /// <summary>Az elvégzett alkalmak dátumai ("yyyy-MM-dd").</summary>
    public List<string> DoneDates { get; set; } = [];

    public bool IsDone(DateOnly occurrence) =>
        (DoneDates ?? []).Contains(occurrence.ToString("yyyy-MM-dd")) || (Done && Repeat == ReminderRepeat.None);
}

public static class ReminderRepeat
{
    public const string None = "none";
    public const string Weekly = "weekly";
    public const string Monthly = "monthly";
    public const string Yearly = "yearly";

    public static readonly IReadOnlyList<(string Key, string Label)> All =
        [(None, "Nincs"), (Weekly, "Hetente"), (Monthly, "Havonta"), (Yearly, "Évente")];

    public static string Label(string? key) => All.FirstOrDefault(x => x.Key == key).Label ?? "Nincs";

    /// <summary>Az alkalmak dátumai a [from, to] időszakban (az első határidő előtt nincs alkalom).</summary>
    public static IEnumerable<DateOnly> Occurrences(Reminder r, DateOnly from, DateOnly to)
    {
        if (to < r.Due) yield break;
        var day = r.AnchorDay ?? r.Due.Day;
        DateOnly Clamp(int y, int m) => new(y, m, Math.Min(day, DateTime.DaysInMonth(y, m)));
        switch (r.Repeat)
        {
            case Weekly:
            {
                var d = r.Due;
                if (d < from) d = d.AddDays((from.DayNumber - d.DayNumber + 6) / 7 * 7);
                for (; d <= to; d = d.AddDays(7)) if (d >= from) yield return d;
                break;
            }
            case Monthly:
            {
                var start = from > r.Due ? from : r.Due;
                for (var cur = new DateOnly(start.Year, start.Month, 1); cur <= to; cur = cur.AddMonths(1))
                {
                    var d = Clamp(cur.Year, cur.Month);
                    if (d >= from && d <= to && d >= r.Due) yield return d;
                }
                break;
            }
            case Yearly:
                for (var y = Math.Max(from.Year, r.Due.Year); y <= to.Year; y++)
                {
                    var d = Clamp(y, r.Due.Month);
                    if (d >= from && d <= to && d >= r.Due) yield return d;
                }
                break;
            default:
                if (r.Due >= from && r.Due <= to) yield return r.Due;
                break;
        }
    }
}

/// <summary>Barátok fül: egy ember egy napra vonatkozó jelölése (ráér / talán). Azonosító = e-mail + nap (stabil).</summary>
public sealed class FriendAvail
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>"yyyy-MM-dd"</summary>
    public string Day { get; set; } = "";
    /// <summary><see cref="FriendStates"/>: yes | maybe (válasznál: yes = jön, no = nem jön).</summary>
    public string State { get; set; } = FriendStates.Yes;

    /// <summary>null / "avail" = ráérés-jelölés; "meetup" = kitűzött találkozó; "reply" = válasz egy találkozóra.</summary>
    public string? Kind { get; set; }
    /// <summary>Ráérésnél a napszakok (de / du / este); üres = egész nap.</summary>
    public List<string>? Parts { get; set; }
    /// <summary>Találkozó: időpont ("19:00"), helyszín, megjegyzés.</summary>
    public string? Time { get; set; }
    public string? Place { get; set; }
    public string? Note { get; set; }
    /// <summary>Válasz: melyik találkozóra (az Id szövegként).</summary>
    public string? MeetupId { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsAvail => Kind is null or "avail";
}

public static class FriendParts
{
    public static readonly IReadOnlyList<(string Key, string Label)> All = [("de", "Délelőtt"), ("du", "Délután"), ("este", "Este")];

    public static string Text(List<string>? parts) =>
        parts is null || parts.Count == 0 ? "egész nap" : string.Join(", ", All.Where(p => parts.Contains(p.Key)).Select(p => p.Label.ToLowerInvariant()));
}

public static class FriendMaps
{
    /// <summary>Google Maps keresési link a megadott helyre; ha a hely már maga egy link, azt adja vissza.</summary>
    public static string Url(string place)
    {
        var p = (place ?? "").Trim();
        if (p.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || p.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return p;
        return "https://www.google.com/maps/search/?api=1&query=" + Uri.EscapeDataString(p);
    }
}

public static class FriendStates
{
    public const string Yes = "yes";
    public const string Maybe = "maybe";
    public const string No = "no";
}

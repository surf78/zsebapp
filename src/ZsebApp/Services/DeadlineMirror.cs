using System.Text.Json;
using ZsebApp.Models;

namespace ZsebApp.Services;

/// <summary>
/// Az e-mailes emlékeztetők listája a Google Apps Scriptnek (<c>households/{hid}/remind/{kulcs}</c>):
/// minden, aminek határideje van és még nincs elintézve – Határidők, rendezetlen számlák, mérőóra-diktálás.
/// A szkript a lejárat előtti 3. naptól minden nap e-mailt küld róluk, amíg el nem végzik (ezután kikerülnek a listából).
/// </summary>
public static class DeadlineMirror
{
    public static string Build(AppData data, DateOnly today)
    {
        var from = today.AddDays(-60);
        var to = today.AddDays(14);
        var items = new List<Dictionary<string, string>>();

        void Add(string id, string title, DateOnly due, string note, long amount) => items.Add(new()
        {
            ["id"] = id,
            ["t"] = title,
            ["d"] = due.ToString("yyyy-MM-dd"),
            ["n"] = note,
            ["a"] = amount > 0 ? Fmt.Ft(amount) : "",
        });

        // 1. Határidők (el nem végzett alkalmak)
        foreach (var r in data.Settings.Reminders ?? [])
            foreach (var d in ReminderRepeat.Occurrences(r, from, to).Where(d => !r.IsDone(d)))
                Add("r" + r.Id.ToString("N"), r.Title, d, r.Note, r.Amount ?? 0);

        // 2. Számlák: rendezetlen, határidővel (az elmúlt 2 hónap, ez és a következő hónap)
        var first = new DateOnly(today.Year, today.Month, 1);
        for (var i = -2; i <= 1; i++)
        {
            var monthKey = BillMonth.Key(first.AddMonths(i));
            foreach (var row in BillViews.Month(data.Bills, data.BillTemplates, monthKey).Rows)
            {
                if (row.Paid || row.DueDate is not { } due || due < from || due > to) continue;
                var group = string.IsNullOrWhiteSpace(row.Group) ? "" : row.Group + " – ";
                Add("b" + row.Key + "|" + monthKey, $"{group}{row.Name} befizetése", due, "Számla", row.Amount);
            }
        }

        // 3. Mérőóra-diktálás: az e havi határidő, amíg nincs leolvasás (lejárat után már nem lehet diktálni)
        foreach (var md in data.Settings.MeterDeadlines ?? [])
        {
            if (MeterMath.Deadline(data.Meters, md.Meter, md.Day, today) is not { } st) continue;
            if (st.DoneThisMonth || st.Missed || st.Due > to) continue;
            Add("m" + md.Meter + "|" + BillMonth.Key(st.Due), $"Mérőóra diktálás: {md.Meter}", st.Due, "Mérőóra", 0);
        }

        return JsonSerializer.Serialize(items.OrderBy(x => x["d"]).ToList(), AppJsonContext.Default.ListDictionaryStringString);
    }
}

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
    /// <param name="friendEmails">A Barátok fület látó tagok e-mail címei (a találkozókról nekik megy levél).</param>
    public static string Build(AppData data, DateOnly today, IReadOnlyCollection<string> friendEmails)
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

        // 4. Barátok: kitűzött (még előttünk álló) találkozók – k = "meetup", to = címzettek, no = akik nem jönnek.
        //    A szkript egyszer értesít az új találkozóról, és az előző napon emlékeztet (a „nem jövök”-öt nem).
        if (friendEmails.Count > 0)
        {
            foreach (var mt in data.Friends.Where(f => f.Kind == "meetup" && string.CompareOrdinal(f.Day, today.ToString("yyyy-MM-dd")) >= 0))
            {
                var mid = mt.Id.ToString("N");
                var no = data.Friends.Where(f => f.Kind == "reply" && f.MeetupId == mid && f.State == "no").Select(f => f.Email.ToLowerInvariant());
                var note = string.Join(" · ", new[] { mt.Time, mt.Note, "kitűzte: " + mt.Name }.Where(x => !string.IsNullOrWhiteSpace(x)));
                items.Add(new()
                {
                    ["id"] = "f" + mid,
                    ["t"] = "Találkozó" + (string.IsNullOrWhiteSpace(mt.Place) ? "" : ": " + mt.Place),
                    ["d"] = mt.Day,
                    ["n"] = note,
                    ["a"] = "",
                    ["k"] = "meetup",
                    ["to"] = string.Join(",", friendEmails),
                    ["m"] = string.IsNullOrWhiteSpace(mt.Place) ? "" : FriendMaps.Url(mt.Place),
                    ["no"] = string.Join(",", no),
                });
            }
        }

        return JsonSerializer.Serialize(items.OrderBy(x => x["d"]).ToList(), AppJsonContext.Default.ListDictionaryStringString);
    }
}

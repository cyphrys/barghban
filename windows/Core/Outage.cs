using System.Text.RegularExpressions;
namespace BarghBan.Core;

public enum OutageSource { Bale, Manual, Test }

public sealed record Outage
{
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
    public OutageSource Source { get; init; }
    public string Subscriber { get; init; } = "";
    public string Bill { get; init; } = "";
    public string Reason { get; init; } = "";
    /// User chose to ignore this outage completely.
    public bool Skipped { get; init; }
    /// Alerts continue but this PC stays on.
    public bool KeepOn { get; init; }
    public string Id => Start.ToUniversalTime().ToString("yyyyMMddHHmm");
    public bool Overlaps(Outage o) => Start < o.End && o.Start < End;
}

public static partial class MessageParser
{
    /// True when the chat opened but its newest notice could not be understood, so "no outage" would be a guess.
    public static bool Unreadable(IReadOnlyList<string> texts, string nameEnding)
    {
        if (texts.Count == 0) return true;
        foreach (var t in texts.Reverse())
        {
            if (Parse(t, nameEnding).Count > 0) return false;
            var n = Fa.Normalize(t); var m = Name().Match(n);
            if (m.Success ? Clean(m.Groups[1].Value).EndsWith(Clean(nameEnding), StringComparison.Ordinal) : AnyDate().IsMatch(n)) return true;
        }
        return false;
    }
    [GeneratedRegex(@"[0-9]{4}\s*[/\-.]\s*[0-9]{1,2}\s*[/\-.]\s*[0-9]{1,2}")] private static partial Regex AnyDate();
    [GeneratedRegex(@"مشترک\s*محترم\s*:\s*([^\n]+)")] private static partial Regex Name();
    [GeneratedRegex(@"شناسه\s*قبض\s*:\s*([0-9*]+)")] private static partial Regex BillRx();
    [GeneratedRegex(@"تاریخ[^\n:]*قطع\s*برق\s*:\s*([0-9]{4})\s*[/\-.]\s*([0-9]{1,2})\s*[/\-.]\s*([0-9]{1,2})")] private static partial Regex Date();
    [GeneratedRegex(@"ساعت\s*شروع[^\n:]*:\s*([0-9]{1,2})\s*:\s*([0-9]{2})")] private static partial Regex StartRx();
    [GeneratedRegex(@"ساعت\s*پایان[^\n:]*:\s*([0-9]{1,2})\s*:\s*([0-9]{2})")] private static partial Regex EndRx();
    [GeneratedRegex(@"علت\s*قطع\s*برق\s*:\s*([^\n]+)")] private static partial Regex ReasonRx();
    // Labels in order, so a page that drops line breaks still parses.
    [GeneratedRegex(@"(مشترک\s*محترم\s*:|شناسه\s*قبض\s*:|تاریخ[^\n:]{0,20}قطع\s*برق\s*:|ساعت\s*شروع|ساعت\s*پایان|علت\s*قطع\s*برق\s*:|از\s*صبر\s*و)")] private static partial Regex Labels();

    /// One chat message in, zero or more outages out. The name must match on the subscriber line itself:
    /// the word also occurs in the company line, which must never count.
    public static List<Outage> Parse(string message, string nameEnding)
    {
        var result = new List<Outage>();
        var want = Clean(nameEnding);
        if (string.IsNullOrWhiteSpace(message) || message.Length > 20_000 || want.Length == 0) return result;
        var t = Labels().Replace(Fa.Normalize(message), "\n$1");
        var starts = Name().Matches(t);
        for (var i = 0; i < starts.Count; i++)
        {
            if (!Clean(starts[i].Groups[1].Value).EndsWith(want, StringComparison.Ordinal)) continue;
            var block = t[starts[i].Index..(i + 1 < starts.Count ? starts[i + 1].Index : t.Length)];
            var dates = Date().Matches(block);
            var bill = BillRx().Match(block).Groups[1].Value;
            var reason = ReasonRx().Match(block).Groups[1].Value.Trim(' ', '*', '\r');
            for (var k = 0; k < dates.Count; k++)
            {
                var part = block[dates[k].Index..(k + 1 < dates.Count ? dates[k + 1].Index : block.Length)];
                var s = StartRx().Matches(part); var e = EndRx().Matches(part);
                if (s.Count != e.Count) continue;
                for (var j = 0; j < s.Count; j++)
                {
                    int I(Match m, int g) => int.Parse(m.Groups[g].Value);
                    var d = dates[k];
                    if (!IranTime.TryToUtc(I(d, 1), I(d, 2), I(d, 3), I(s[j], 1), I(s[j], 2), out var a)) continue;
                    if (!IranTime.TryToUtc(I(d, 1), I(d, 2), I(d, 3), I(e[j], 1), I(e[j], 2), out var b)) continue;
                    if (b <= a) b = b.AddDays(1);
                    if (b - a > TimeSpan.FromHours(16)) continue;
                    result.Add(new Outage { Start = a, End = b, Bill = bill, Reason = reason, Subscriber = starts[i].Groups[1].Value.Trim() });
                }
            }
        }
        return result;
    }
    static string Clean(string s) => Fa.Normalize(s).Replace("*", "").Replace("…", "").Trim(' ', '\r', '\t', '.', '،');

    /// Newer messages win over an outage they overlap; separate times on one day are both kept.
    public static List<Outage> Merge(IEnumerable<Outage> known, IEnumerable<Outage> incoming, DateTimeOffset now)
    {
        // The chat still holds the old notice next to the corrected one: settle that first, so a re-read cannot undo the user's choices.
        var fresh = new List<Outage>();
        foreach (var n in incoming) { fresh.RemoveAll(o => o.Source == n.Source && o.Overlaps(n)); fresh.Add(n); }
        var list = known.ToList();
        foreach (var n in fresh)
        {
            var same = list.FirstOrDefault(o => o.Id == n.Id);
            if (same is not null)
            {
                if (same.Source == OutageSource.Bale || n.Source == OutageSource.Manual)
                    list[list.IndexOf(same)] = n with { Skipped = same.Skipped, KeepOn = same.KeepOn };
                continue;
            }
            // Never rewrite an outage that already started, and never let a bot message erase a manual one.
            list.RemoveAll(o => o.Source == OutageSource.Bale && n.Source == OutageSource.Bale && o.Start > now && o.Overlaps(n));
            list.Add(n);
        }
        return list.OrderBy(o => o.Start).ToList();
    }
}

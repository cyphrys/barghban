using System.Text;
using System.Text.RegularExpressions;
namespace BarghBan.Core;

/// Whose notices count. Kept as one line of text: names or bill numbers separated by commas, or "*" for every notice in the chosen chat.
public static partial class Who
{
    public const string All = "*";
    [GeneratedRegex(@"\.{2,}|[•●∗⁎٭✱×…*]+")] private static partial Regex Mask();
    [GeneratedRegex(@"(?<!\p{L})(?:آقای|اقای|خانم|جناب|سرکار)(?!\p{L})")] private static partial Regex Titles();

    /// Every run of hidden letters becomes one star; spelling variants become one letter; spaces and signs go.
    static string Squash(string s, bool spaces = false)
    {
        var b = new StringBuilder();
        foreach (var c in Mask().Replace(Titles().Replace(Fa.Normalize(s), " "), "*"))
        {
            var k = c switch { 'أ' or 'إ' or 'آ' or 'ٱ' => 'ا', 'ة' or 'ۀ' => 'ه', 'ؤ' => 'و', 'ئ' => 'ی', _ => char.ToLowerInvariant(c) };
            if (char.IsLetterOrDigit(k)) b.Append(k); else if (k == '*') { if (b.Length == 0 || b[^1] != '*') b.Append(k); } else if (spaces && b.Length > 0 && b[^1] != ' ') b.Append(' ');
        }
        return b.ToString().Trim();
    }
    static string Words(string s) => " " + Squash(s, true).Replace('*', ' ') + " ";

    /// shown = as the bot writes it, partly hidden. typed = letters after the stars, the full name, or a name picked from the list.
    public static bool Fits(string shown, string typed)
    {
        var m = Squash(shown); var e = Squash(typed); var t = e.Trim('*'); if (t.Length == 0 || m.Trim('*').Length == 0) return false;
        if (m == e) return true; if (t.Contains('*')) return false;
        var seen = m.Split('*', StringSplitOptions.RemoveEmptyEntries);
        if (seen.Any(f => f.EndsWith(t, StringComparison.Ordinal))) return true;
        if (t.Length >= 2 && m.Contains('*') && m[0] != '*' && seen[0].StartsWith(t, StringComparison.Ordinal)) return true;
        if (t.Length >= 2 && Words(shown).Contains(Words(typed), StringComparison.Ordinal)) return true;
        // The full name was typed: every visible piece must be in it, in order, and at the right end.
        if (!m.Contains('*') || seen.Sum(f => f.Length) < 2) return false;
        if (m[0] != '*' && !t.StartsWith(seen[0], StringComparison.Ordinal) || m[^1] != '*' && !t.EndsWith(seen[^1], StringComparison.Ordinal)) return false;
        var at = 0; foreach (var f in seen) { var i = f == seen[^1] && m[^1] != '*' ? t.Length - f.Length : t.IndexOf(f, at, StringComparison.Ordinal); if (i < at) return false; at = i + f.Length; }
        return true;
    }
    static IEnumerable<string> Entries(string filter) => filter.Split(['،', ',', '؛', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    public static bool Match(string filter, string name, string bill) => filter.Trim() == All || Entries(filter).Any(e =>
        Squash(e) is var q && q.Any(char.IsLetter) ? Fits(name, e) : q.Count(char.IsDigit) >= 4 && bill != "" && (Squash(bill) == q || !q.Contains('*') && bill.Any(char.IsDigit) && Fits(bill, q)));
    /// What the user typed, tidied; empty when it is too short to tell people apart.
    public static string Clean(string typed) => string.Join("، ", Entries(typed).Select(e => e.Trim(' ', '*', '.', '«', '»', ':')).Where(e => Squash(e) is var q && (q.Any(char.IsLetter) ? q.Count(char.IsLetter) >= 2 : q.Count(char.IsDigit) >= 4)));
    /// For the screen.
    public static string Show(string filter) => filter.Trim() == All ? "همهٔ پیام‌های این گفت‌وگو" : filter;
    public static string Tidy(string name) => name.Replace('،', ' ').Replace(',', ' ').Replace('؛', ' ').Replace(';', ' ').Trim();
}

/// A subscriber seen in the chat, offered to the user as a choice. Entry is what gets saved.
public sealed record Person(string Name, string Bill, string Place, string Entry);

public static partial class MessageParser
{
    sealed record Found(Outage Outage, string Name, string Bill, string Place);

    [GeneratedRegex(@"قطع|خاموش")] private static partial Regex Topic();
    [GeneratedRegex(@"(?:لغو|کنسل)\s*(?:شد|گردید|می)")] private static partial Regex Cancelled();
    [GeneratedRegex(@"رفع\s*خاموشی|کد\s*(?:ره|پی)گیری|بدهی|پرداخت")] private static partial Regex Service();
    [GeneratedRegex(@"(?<!\p{L})(?<!شناسه\s?|شماره\s?|کد\s?|رمز\s?)(?:مشترک\s*(?:محترم|گرامی|عزیز|ارجمند)?|نام(?:\s*و\s*نام\s*خانوادگی)?(?:\s*(?:مشترک|مالک|متقاضی))?)\s*:\s*([^\n]+)|مشترک\s*(?:محترم|گرامی|عزیز|ارجمند)[ ،]+([^\n:،]*(?:[*•●×]|\.\.)[^\n:،]*)")] private static partial Regex Name();
    [GeneratedRegex(@"(?:شناسه|شماره)\s*(?:قبض|اشتراک|مشترک)[^\n:0-9]{0,12}:?\s*([0-9*•●×]+(?:\.{2,}[0-9]+)?)")] private static partial Regex BillRx();
    [GeneratedRegex(@"علت[^\n:]{0,24}:\s*([^\n]+)")] private static partial Regex ReasonRx();
    [GeneratedRegex(@"(?:شرکت\s*توزیع[^\n:]*|شهر(?:ستان)?|آدرس|نشانی)\s*:\s*([^\n]+)")] private static partial Regex PlaceRx();
    // Labels in order, so a page that drops line breaks still parses.
    [GeneratedRegex(@"((?:مشترک\s*(?:محترم|گرامی)|نام\s*مشترک)\s*:|شناسه\s*قبض|تاریخ[^\n:0-9]{0,24}:|(?:ساعت|زمان)\s*(?:شروع|پایان|آغاز|اتمام|قطع|وصل)|علت[^\n:]{0,24}:|از\s*صبر\s*و)")] private static partial Regex Labels();
    [GeneratedRegex(@"^\s*(?:با\s*)?سلام|^(?:مشترک|نام|شناسه|شماره|تاریخ|ساعت|زمان|علت)[^\n]*:")] private static partial Regex NotName();

    const string MonthNames = "فروردین|اردیبهشت|خرداد|تیر|مرداد|امرداد|شهریور|مهر|آبان|ابان|آذر|اذر|دی|بهمن|اسفند";
    static readonly string[][] Months = [["فروردین"], ["اردیبهشت"], ["خرداد"], ["تیر"], ["مرداد", "امرداد"], ["شهریور"], ["مهر"], ["آبان", "ابان"], ["آذر", "اذر"], ["دی"], ["بهمن"], ["اسفند"]];
    [GeneratedRegex(@"(?<![0-9/.\-])(?:([0-9]{4})\s?[/\-.]\s?([0-9]{1,2})\s?[/\-.]\s?([0-9]{1,2})|([0-9]{1,2})\s?[/\-.]\s?([0-9]{1,2})\s?[/\-.]\s?([0-9]{4})|([0-9]{2})/([0-9]{1,2})/([0-9]{1,2}))(?![0-9/])|(?<![0-9:/.\-])([0-9]{1,2})\s*(?:ام\s*)?(" + MonthNames + @")(?!\p{L})(?:\s*ماه)?(?:\s*(?:سال\s*)?([0-9]{4}))?")] private static partial Regex DateRx();
    [GeneratedRegex(@"صدور|ارسال|ثبت|پرداخت|مهلت|سررسید|قرائت|بدهی|درج|تهیه|به\s*روز\s*رسانی")] private static partial Regex OtherDate();

    const string Part = @"(?:\s*(صبح|بامداد|بعد\s*از\s*ظهر|ظهر|عصر|شب|ب\.ظ|ق\.ظ|[ap]m)(?!\p{L}))?";
    [GeneratedRegex(@"(?<![0-9:/])([0-9]{1,2})\s?:\s?([0-9]{2})(?:\s?:\s?[0-9]{2})?(?![0-9:/])" + Part
        + @"|(?<=(?:ساعت|از|تا|الی|لغایت|بین|و)\s{0,3}:?\s{0,3})(?<![0-9])([0-9]{1,2})(?![0-9])(?!\s*[:/.\-]\s*[0-9])(?!\s*(?:روز|ماه|ساعت|دقیقه|درصد|" + MonthNames + @")(?!\p{L}))(?:\s*و\s*([0-9]{1,2})\s*دقیقه|\s*و\s*(نیم)(?!\p{L}))?" + Part, RegexOptions.IgnoreCase)] private static partial Regex TimeRx();
    [GeneratedRegex(@"(ساعت\s*:?\s*[0-9]{1,2})\s*-\s*([0-9]{1,2})(?![0-9:/\-.])")] private static partial Regex HourDash();
    [GeneratedRegex(@"((?:ساعت|تا|الی)\s*:?\s*[0-9]{1,2})\.([0-9]{2})(?![0-9./])")] private static partial Regex HourDot();
    [GeneratedRegex(@"^\s*(?:تا|الی|لغایت|-)\s*(?:ساعت)?\s*:?\s*$|^[\s|]*$")] private static partial Regex Joins();
    [GeneratedRegex(@"پایان|اتمام|خاتمه|وصل|انتها|تا\s*ساعت|لغایت|الی|(?<!\p{L})تا\s*:?\s*$")] private static partial Regex EndWord();
    [GeneratedRegex(@"شروع|آغاز|ابتدا|(?:ساعت|زمان)\s*(?:قطع|خاموشی)")] private static partial Regex StartWord();
    [GeneratedRegex(@"(?<!\p{L})از\s*(?:ساعت)?\s*:?\s*$")] private static partial Regex FromWord();

    enum Role { None, Start, End }
    sealed class Clock { public int At, Stop, H, M; public string Part = ""; public Role Role; public bool Joined, Sure; }
    readonly record struct Day(int At, int Y, int M, int D);

    static int Hour(int h, string part) => part switch
    {
        "" => h,
        "صبح" or "بامداد" or "ق.ظ" or "am" => h == 12 ? 0 : h,
        "ظهر" => h is >= 1 and <= 4 ? h + 12 : h,
        "شب" => h == 12 ? 24 : h is >= 6 and < 12 ? h + 12 : h,
        _ => h < 12 ? h + 12 : h
    };

    static List<Day> Days(string b, DateTimeOffset now)
    {
        var all = new List<(Day d, bool other)>();
        foreach (Match m in DateRx().Matches(b))
        {
            int I(int g) => int.Parse(m.Groups[g].Value); Day d;
            if (m.Groups[1].Success) d = new(m.Index, I(1), I(2), I(3)); else if (m.Groups[4].Success) d = new(m.Index, I(6), I(5), I(4)); else if (m.Groups[7].Success) d = new(m.Index, 1400 + I(7), I(8), I(9));
            else
            {
                var mon = Array.FindIndex(Months, x => x.Contains(m.Groups[11].Value)) + 1; var (y, tm, _) = IranTime.PersianDate(now);
                if (!m.Groups[12].Success) { if (mon - tm > 6) y--; else if (tm - mon > 6) y++; } else y = I(12); // no year written: the nearest one
                d = new(m.Index, y, mon, I(10));
            }
            var line = b.LastIndexOf('\n', Math.Max(0, m.Index - 1)) + 1; if (b[line..m.Index].Trim() == "" && line > 1) line = b.LastIndexOf('\n', line - 2) + 1;
            if (all.Count > 0 && all[^1].d.At >= line) line = all[^1].d.At;
            all.Add((d, OtherDate().IsMatch(b[line..m.Index])));
        }
        return all.Where(x => !x.other).Select(x => x.d).ToList();
    }

    static List<Clock> Clocks(string b)
    {
        var l = new List<Clock>();
        foreach (Match m in TimeRx().Matches(b))
        {
            var full = m.Groups[1].Success; var part = Regex.Replace((full ? m.Groups[3] : m.Groups[7]).Value, @"\s", "").ToLowerInvariant();
            l.Add(new() { At = m.Index, Stop = m.Index + m.Length, H = int.Parse(m.Groups[full ? 1 : 4].Value), M = full ? int.Parse(m.Groups[2].Value) : m.Groups[5].Success ? int.Parse(m.Groups[5].Value) : m.Groups[6].Success ? 30 : 0, Part = part });
        }
        for (var i = 0; i + 1 < l.Count; i++)
        {
            var mid = b[l[i].Stop..l[i + 1].At]; var line = b.LastIndexOf('\n', Math.Max(0, l[i].At - 1)) + 1;
            if (Joins().IsMatch(mid) || mid.Trim() is "و" or "و ساعت" && Regex.IsMatch(b[line..l[i].At], "بین")) { l[i].Role = Role.Start; l[i + 1].Role = Role.End; l[i].Joined = l[i + 1].Joined = true; i++; }
        }
        for (var i = 0; i < l.Count; i++)
        {
            var c = l[i]; if (c.Joined) continue;
            var line = b.LastIndexOf('\n', Math.Max(0, c.At - 1)) + 1; if (b[line..c.At].Trim() == "" && line > 1) line = b.LastIndexOf('\n', line - 2) + 1;
            var left = b[Math.Min(c.At, Math.Max(line, i > 0 ? l[i - 1].Stop : 0))..c.At];
            if (EndWord().IsMatch(left)) c.Role = Role.End; else if (StartWord().IsMatch(left)) { c.Role = Role.Start; c.Sure = true; } else if (FromWord().IsMatch(left)) c.Role = Role.Start;
        }
        return l;
    }

    static List<Found> Read(string message, DateTimeOffset? at = null, bool pasted = false)
    {
        var result = new List<Found>(); if (string.IsNullOrWhiteSpace(message) || message.Length > 20_000) return result;
        var t = Fa.Normalize(message); if (!pasted && !Topic().IsMatch(t) || Cancelled().IsMatch(t)) return result;
        t = HourDot().Replace(HourDash().Replace(Labels().Replace(t, "\n$1"), "$1 تا $2"), "$1:$2"); var now = at ?? DateTimeOffset.UtcNow;
        var names = Name().Matches(t).Select(m => (m.Index, Text: (m.Groups[1].Success ? m.Groups[1] : m.Groups[2]).Value.Trim())).Where(n => !NotName().IsMatch(n.Text)).ToList();
        var request = Service().IsMatch(t); var place = PlaceRx().Match(t).Groups[1].Value.Trim(' ', '*', '\r');
        for (var i = 0; i < Math.Max(1, names.Count); i++)
        {
            var b = t[(i == 0 ? 0 : names[i].Index)..(i + 1 < names.Count ? names[i + 1].Index : t.Length)];
            var name = names.Count > 0 ? names[i].Text : ""; var bill = BillRx().Match(b).Groups[1].Value; var why = ReasonRx().Match(b).Groups[1].Value.Trim(' ', '*', '\r');
            var days = Days(b, now); var clocks = Clocks(b); if (days.Count == 0 || clocks.Count == 0) continue;
            var dayFirst = days[0].At < clocks[0].At;
            Day On(Clock c) => dayFirst ? days.Last(d => d.At < c.At) : days.FirstOrDefault(d => d.At > c.At, days[^1]);
            static bool Utc(Day d, int h, int m, out DateTimeOffset u) => IranTime.TryToUtc(d.Y, d.M, d.D, h, m, out u);
            void Add(Clock s, Clock? e)
            {
                var h = Hour(s.H, s.Part); var z = e is null ? 0 : Hour(e.H, e.Part);
                if (e is not null && s.Part == "" && e.Part is not ("" or "صبح" or "بامداد" or "ق.ظ" or "am") && h < 12 && h + 12 < z) h += 12; // "from 2 to 4 in the afternoon"
                var d = On(s); if (!Utc(d, h, s.M, out var a)) return; DateTimeOffset o = a.AddHours(2);
                if (e is not null) { var d2 = dayFirst ? On(e) : d; if (!Utc(d2, z, e.M, out o)) return; if (o <= a) { if (d2 != d && !Utc(d, z, e.M, out o)) return; if (o <= a) o = o.AddDays(1); } }
                if (o - a > TimeSpan.FromHours(16)) return;
                result.Add(new(new Outage { Start = a, End = o, Bill = bill, Reason = why, Subscriber = name }, name, bill, place));
            }
            Clock? open = null, early = null;
            void Alone() { if (open is not null && (open.Sure || !request)) Add(open, null); open = null; } // no end written: outages last two hours at most
            foreach (var c in clocks)
            {
                if (c.Role == Role.Start) { Alone(); if (early is not null && !c.Joined && On(early) == On(c)) { Add(c, early); early = null; } else { open = c; early = null; } }
                else if (c.Role == Role.End) { if (open is not null) { Add(open, c); open = null; } else early = c; }
            }
            Alone();
        }
        return result;
    }

    /// One chat message in, zero or more outages out, only for the chosen subscriber. The company line never counts as a name.
    public static List<Outage> Parse(string message, string filter, DateTimeOffset? now = null) => Read(message, now).Where(f => Who.Match(filter, f.Name, f.Bill)).Select(f => f.Outage).ToList();
    /// Text the user pasted or typed on purpose: it counts whatever name it carries. With several subscribers in it, the chosen one goes first.
    public static List<Outage> ParsePasted(string text, string filter)
    {
        var all = Read(text, null, true); var mine = all.Where(f => Who.Match(filter, f.Name, f.Bill)).ToList(); return (mine.Count > 0 ? mine : all).Select(f => f.Outage).ToList();
    }
    /// Everyone whose notices are in the chat, newest first, ready to choose from.
    public static List<Person> People(IEnumerable<string> texts)
    {
        var l = new List<Person>();
        foreach (var f in texts.Reverse().SelectMany(x => Read(x))) if (!l.Any(p => p.Name == f.Name && p.Bill == f.Bill)) l.Add(new(Who.Tidy(f.Name), f.Bill, f.Place, ""));
        return l.Select(p => p with { Entry = p.Name != "" && !l.Any(x => x != p && Who.Match(p.Name, x.Name, "")) ? p.Name : p.Bill.Count(char.IsDigit) >= 4 ? p.Bill : p.Name != "" ? p.Name : Who.All }).DistinctBy(p => p.Entry).ToList();
    }
    /// True when the newest notice could not be understood, so "no outage" would be a guess. An empty list is not a notice.
    public static bool Unreadable(IReadOnlyList<string> texts, string filter)
    {
        foreach (var t in texts.Reverse())
        {
            if (Parse(t, filter).Count > 0) return false; if (Read(t).Count > 0) continue;
            var n = Fa.Normalize(t); if (Topic().IsMatch(n) && !Service().IsMatch(n) && !Cancelled().IsMatch(n) && (Name().IsMatch(n) || BillRx().IsMatch(n)) && DateRx().IsMatch(n) && Regex.IsMatch(n, "ساعت|زمان")) return true;
        }
        return false;
    }
    /// Notices were read, but every one belongs to somebody else: most likely the name was typed differently from the bot's.
    public static bool OnlyOthers(IReadOnlyList<string> texts, string filter) => texts.Any(t => Read(t).Count > 0) && !texts.Any(t => Parse(t, filter).Count > 0);

    static bool SamePerson(Outage a, Outage b) => a.Bill != "" && b.Bill != "" ? Who.Match(a.Bill, "", b.Bill) || a.Bill == b.Bill : a.Subscriber == "" || b.Subscriber == "" || Who.Fits(a.Subscriber, b.Subscriber);

    /// Newer messages win over an outage they overlap; separate times on one day are both kept.
    public static List<Outage> Merge(IEnumerable<Outage> known, IEnumerable<Outage> incoming, DateTimeOffset now)
    {
        // The chat still holds the old notice next to the corrected one: settle that first, so a re-read cannot undo the user's choices.
        var fresh = new List<Outage>();
        foreach (var n in incoming) { fresh.RemoveAll(o => o.Source == n.Source && o.Overlaps(n) && SamePerson(o, n)); fresh.Add(n); }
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
            list.RemoveAll(o => o.Source == OutageSource.Bale && n.Source == OutageSource.Bale && o.Start > now && o.Overlaps(n) && SamePerson(o, n));
            list.Add(n);
        }
        return list.OrderBy(o => o.Start).ToList();
    }
}

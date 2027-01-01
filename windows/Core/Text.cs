using System.Text;
namespace BarghBan.Core;

public static class Fa
{
    /// Latin digits, Persian letter forms, no invisible direction marks.
    public static string Normalize(string s)
    {
        var b = new StringBuilder(s.Length);
        // Look-alike and joined letter forms first. Broken text that cannot be converted is read as it is.
        try { s = s.Normalize(NormalizationForm.FormKC); } catch (ArgumentException) { }
        foreach (var c in s)
        {
            if (c >= '۰' && c <= '۹') b.Append((char)('0' + (c - '۰')));
            else if (c >= '٠' && c <= '٩') b.Append((char)('0' + (c - '٠')));
            else if (c is 'ي' or 'ى' or 'ے') b.Append('ی');
            else if (c is 'ہ' or 'ە') b.Append('ه');
            else if (c == 'ك') b.Append('ک');
            else if (c is '：' or '∶' or '꞉') b.Append(':');
            else if (c is '–' or '—' or '−' or '‐' or '‑') b.Append('-');
            else if (c is '⁄' or '∕') b.Append('/');
            else if (c is '\u00A0' or '\t') b.Append(' ');
            else if (c is '\u0640' or '\u0670' or '\u00AD' or '\u200B' or '\u200D' or '\u2060' or '\uFE0F' or (>= '\u064B' and <= '\u065F') or '\u200C' or '\u200E' or '\u200F' or '\u061C' or '\uFEFF' || (c >= '\u202A' && c <= '\u202E') || (c >= '\u2066' && c <= '\u2069')) { }
            else b.Append(c);
        }
        return b.ToString();
    }

    public static string Digits(string s)
    {
        var b = new StringBuilder(s.Length);
        foreach (var c in s) b.Append(c is >= '0' and <= '9' ? (char)('۰' + (c - '0')) : c);
        return b.ToString();
    }
    public static string Digits(int n) => Digits(n.ToString(System.Globalization.CultureInfo.InvariantCulture));
}

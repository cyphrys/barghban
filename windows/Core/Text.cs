using System.Text;
namespace BarghBan.Core;

public static class Fa
{
    /// Latin digits, Persian letter forms, no invisible direction marks.
    public static string Normalize(string s)
    {
        var b = new StringBuilder(s.Length);
        foreach (var c in s)
        {
            if (c >= '۰' && c <= '۹') b.Append((char)('0' + (c - '۰')));
            else if (c >= '٠' && c <= '٩') b.Append((char)('0' + (c - '٠')));
            else if (c == 'ي' || c == 'ى') b.Append('ی');
            else if (c == 'ك') b.Append('ک');
            else if (c == '：') b.Append(':');
            else if (c == '\u00A0') b.Append(' ');
            else if (c is '\u200C' or '\u200E' or '\u200F' or '\u061C' or '\uFEFF' || (c >= '\u202A' && c <= '\u202E') || (c >= '\u2066' && c <= '\u2069')) { }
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

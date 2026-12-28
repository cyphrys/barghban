using System.IO;
using System.Media;
namespace BarghBan;
/// Two-tone chime made in memory, so there is no sound file to ship. Urgent = faster and three times.
public static class Chime
{
    static SoundPlayer? _p;
    public static void Play(bool urgent)
    {
        const int rate = 22050; var notes = urgent ? new[] { 880, 660, 880, 660, 880, 660 } : [784, 587]; var len = urgent ? 0.16 : 0.28;
        var n = (int)(rate * len); var ms = new MemoryStream(); var w = new BinaryWriter(ms); var bytes = n * notes.Length * 2;
        w.Write("RIFF"u8); w.Write(36 + bytes); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(bytes);
        foreach (var f in notes) for (var i = 0; i < n; i++)
            { var t = i / (double)rate; var env = Math.Min(1, t * 80) * Math.Exp(-t * (urgent ? 7 : 6)); w.Write((short)(env * 15000 * (Math.Sin(2 * Math.PI * f * t) + 0.3 * Math.Sin(4 * Math.PI * f * t)) / 1.3)); }
        ms.Position = 0; _p?.Dispose(); _p = new SoundPlayer(ms);
        try { _p.Play(); } catch (InvalidOperationException) { }
    }
}

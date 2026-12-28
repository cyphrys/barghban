using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using BarghBan.Core;
namespace BarghBan;

public sealed record LogItem(DateTimeOffset At, string Text);
public sealed class State
{
    public bool Enabled { get; set; } = true;
    public Plan Plan { get; set; } = new();
    public int PlanVersion { get; set; }
    public bool Sound { get; set; } = true;
    public bool StartWithWindows { get; set; } = true;
    public string NameEnding { get; set; } = "";
    public string ChatUid { get; set; } = "";
    public List<Outage> Outages { get; set; } = [];
    public List<LogItem> Log { get; set; } = [];
    public DateTimeOffset? LastTry { get; set; }
    public DateTimeOffset? LastOk { get; set; }
    public DateTimeOffset? ArmedUntil { get; set; }
    public bool DeleteBale { get; set; }
}

/// Everything stays in one file on this PC, encrypted for this Windows user (DPAPI).
public sealed class Store
{
    public string Dir { get; }
    string FilePath => Path.Combine(Dir, "state.dat");
    public State State { get; private set; } = new();
    public Store(string dir) { Dir = dir; Directory.CreateDirectory(dir); Load(); }

    void Load()
    {
        if (!File.Exists(FilePath) && !File.Exists(FilePath + ".bak")) { State.PlanVersion = 2; return; }
        if (TryLoad(FilePath)) return;
        var restored = TryLoad(FilePath + ".bak");
        try { File.Move(FilePath, FilePath + ".unreadable", true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        if (!restored) State = new() { PlanVersion = 2 };
        Log(restored ? "تنظیمات از نسخهٔ پشتیبان برگشت" : "تنظیمات ذخیره‌شده خوانده نشد؛ برنامه با تنظیمات اولیه شروع کرد");
    }
    bool TryLoad(string path)
    {
        try
        {
            var raw = ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser);
            State = JsonSerializer.Deserialize<State>(raw) ?? new();
            // Version 2 (2026-12-27): close programs from 9 min before, shut down at 5 min. Older saved times are moved once; other choices stay.
            if (State.PlanVersion < 2) { var n = new Plan(); State.Plan = State.Plan with { CloseMinutes = n.CloseMinutes, ForceMinutes = n.ForceMinutes }; State.PlanVersion = 2; }
            State.Plan = State.Plan.Safe();
            if (!State.ChatUid.All(char.IsAsciiDigit)) State.ChatUid = ""; return true;
        }
        catch (Exception e) when (e is CryptographicException or JsonException or IOException or UnauthorizedAccessException) { return false; }
    }
    public void Save()
    {
        var cut = DateTimeOffset.UtcNow.AddDays(-120);
        State.Outages.RemoveAll(o => o.End < cut);
        var data = ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(State), null, DataProtectionScope.CurrentUser);
        try
        {
            // Really on the disk before the old file is replaced: power may go at any moment.
            using (var f = new FileStream(FilePath + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None)) { f.Write(data); f.Flush(true); }
            if (File.Exists(FilePath)) File.Replace(FilePath + ".tmp", FilePath, FilePath + ".bak"); else File.Move(FilePath + ".tmp", FilePath);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
    public void Log(string text)
    {
        State.Log.Insert(0, new(DateTimeOffset.UtcNow, text));
        if (State.Log.Count > 200) State.Log.RemoveRange(200, State.Log.Count - 200);
        Save();
    }
}

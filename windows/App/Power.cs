using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
namespace BarghBan;

public interface IPower
{
    bool Simulated { get; }
    /// Arms a normal Windows shutdown. Windows itself keeps the timer, so it still happens if this app is closed by it.
    bool Arm(TimeSpan delay, string message);
    void Abort();
    void AskAppsToClose();
    /// Really quits apps that only hide next to the clock when asked to close.
    void QuitTrayApps();
}

public sealed class FakePower : IPower
{
    public bool Simulated => true;
    public List<string> Calls { get; } = [];
    public bool Arm(TimeSpan delay, string message) { Calls.Add($"arm {delay.TotalSeconds:0}s"); return true; }
    public void Abort() => Calls.Add("abort");
    public void AskAppsToClose() => Calls.Add("ask apps to close");
    public void QuitTrayApps() => Calls.Add("quit tray apps");
}

public sealed class WindowsPower : IPower
{
    public bool Simulated => false;
    const uint ReasonPlanned = 0x80000000; // planned, "other"

    public bool Arm(TimeSpan delay, string message)
    {
        if (!EnableShutdownRight()) return false;
        var seconds = (uint)Math.Clamp((int)delay.TotalSeconds, 5, 900);
        return InitiateSystemShutdownExW(null, message, seconds, true, false, ReasonPlanned);
    }
    public void Abort() { if (EnableShutdownRight()) AbortSystemShutdownW(null); }
    public void AskAppsToClose() { foreach (var w in Windows()) PostMessageW(w, 0x0010 /* WM_CLOSE */, 0, 0); }
    public void QuitTrayApps() => _ = TrayApps.Quit();

    /// Normal, visible top-level windows of other programs. Never the desktop, the taskbar or this app.
    internal static List<nint> Windows()
    {
        var list = new List<nint>(); var me = (uint)Environment.ProcessId; var explorer = new HashSet<uint>();
        foreach (var p in Process.GetProcessesByName("explorer")) { explorer.Add((uint)p.Id); p.Dispose(); }
        EnumWindows((h, _) =>
        {
            if (!IsWindowVisible(h) || GetWindow(h, 4 /* owner */) != 0) return true;
            GetWindowThreadProcessId(h, out var pid);
            if (pid == me || GetWindowTextLengthW(h) == 0) return true;
            if ((GetWindowLongPtrW(h, -20) & 0x80 /* tool window */) != 0) return true;
            if (DwmGetWindowAttribute(h, 14 /* cloaked */, out var cloaked, 4) == 0 && (cloaked & 5) != 0) return true; // hidden by its own app; windows on other virtual desktops (2) do count
            var cls = new StringBuilder(64); GetClassNameW(h, cls, 64);
            if (explorer.Contains(pid) && cls.ToString() != "CabinetWClass") return true;
            list.Add(h); return true;
        }, 0);
        return list;
    }

    static bool EnableShutdownRight()
    {
        if (!OpenProcessToken(GetCurrentProcess(), 0x28, out var token)) return false;
        try
        {
            if (!LookupPrivilegeValueW(null, "SeShutdownPrivilege", out var luid)) return false;
            var tp = new TokenPrivileges { Count = 1, Luid = luid, Attributes = 2 };
            return AdjustTokenPrivileges(token, false, ref tp, 0, 0, 0) && Marshal.GetLastWin32Error() == 0;
        }
        finally { CloseHandle(token); }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct TokenPrivileges { public uint Count; public long Luid; public uint Attributes; }
    delegate bool EnumProc(nint h, nint l);
    [DllImport("advapi32", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool InitiateSystemShutdownExW(string? machine, string msg, uint timeout, bool force, bool reboot, uint reason);
    [DllImport("advapi32", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool AbortSystemShutdownW(string? machine);
    [DllImport("advapi32", SetLastError = true)] static extern bool OpenProcessToken(nint p, uint access, out nint token);
    [DllImport("advapi32", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool LookupPrivilegeValueW(string? sys, string name, out long luid);
    [DllImport("advapi32", SetLastError = true)] static extern bool AdjustTokenPrivileges(nint t, bool off, ref TokenPrivileges tp, uint len, nint prev, nint ret);
    [DllImport("kernel32")] static extern nint GetCurrentProcess();
    [DllImport("kernel32")] static extern bool CloseHandle(nint h);
    [DllImport("user32")] static extern bool EnumWindows(EnumProc p, nint l);
    [DllImport("user32")] static extern bool IsWindowVisible(nint h);
    [DllImport("user32")] static extern nint GetWindow(nint h, uint cmd);
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(nint h, out uint pid);
    [DllImport("user32")] static extern int GetWindowTextLengthW(nint h);
    [DllImport("user32")] static extern nint GetWindowLongPtrW(nint h, int i);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetClassNameW(nint h, StringBuilder s, int n);
    [DllImport("user32")] static extern bool PostMessageW(nint h, uint m, nint w, nint l);
    [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(nint h, int a, out int v, int size);
}

/// Glasschat hides to the tray instead of closing. It is asked through Windows' Restart Manager, the way installers close running apps.
/// Only if it ignores that for 15 s is it ended. Not running: nothing happens.
public static class TrayApps
{
    static readonly string[] Names = ["Glasschat"];
    static List<Process> Find(Func<Process, bool>? only) => Names.SelectMany(Process.GetProcessesByName).Where(p => only?.Invoke(p) ?? true).ToList();
    public static Task<string> Quit(Func<Process, bool>? only = null) => Task.Run(async () =>
    {
        var list = Find(only); if (list.Count == 0) return "not running";
        try
        {
            var ids = new List<UniqueProcess>();
            foreach (var p in list) try { var t = p.StartTime.ToFileTime(); ids.Add(new() { Pid = (uint)p.Id, Low = (uint)t, High = (uint)(t >> 32) }); } catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { }
            if (RmStartSession(out var s, 0, new StringBuilder(64)) == 0)
            {
                _ = Task.Run(() => { try { if (RmRegisterResources(s, 0, null, (uint)ids.Count, ids.ToArray(), 0, null) == 0) RmShutdown(s, 0, 0); } finally { RmEndSession(s); } });
                for (var i = 0; i < 30; i++) { await Task.Delay(500); if (Find(only).Count == 0) return "closed itself"; }
            }
            foreach (var p in Find(only)) try { p.Kill(true); } catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception or AggregateException) { }
            return "ended";
        }
        finally { foreach (var p in list) p.Dispose(); }
    });
    [StructLayout(LayoutKind.Sequential)] struct UniqueProcess { public uint Pid, Low, High; }
    [DllImport("rstrtmgr", CharSet = CharSet.Unicode)] static extern int RmStartSession(out uint s, int flags, StringBuilder key);
    [DllImport("rstrtmgr", CharSet = CharSet.Unicode)] static extern int RmRegisterResources(uint s, uint nFiles, string[]? files, uint nApps, UniqueProcess[] apps, uint nServices, string[]? services);
    [DllImport("rstrtmgr")] static extern int RmShutdown(uint s, uint flags, nint status);
    [DllImport("rstrtmgr")] static extern int RmEndSession(uint s);
}

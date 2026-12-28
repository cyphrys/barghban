using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using BarghBan.Core;
namespace BarghBan;

public enum ReadResult { Ok, NotConnected, LoginNeeded, Failed, Unreadable }
public sealed record ChatRead(string State, string Uid, string[] Texts);

/// The app's own locked-down Bale window. The sign-in lives in this app's private folder, separate from any browser.
public sealed class BaleWindow : Window
{
    readonly WebView2 _web = new(); readonly TextBlock _hint; readonly Button _pin; readonly string _dir, _name;
    static readonly string Script = LoadScript();
    public event Action<string, List<Outage>>? Pinned;
#if DEBUG
    internal static Action<CoreWebView2>? TestHook;
#endif

    public BaleWindow(string dataDir, string nameEnding, bool hidden)
    {
        _dir = Path.Combine(dataDir, "bale"); _name = nameEnding;
        Title = "بله، در برق‌بان"; Width = 1080; Height = 760; Background = Ui.Deep; FontFamily = Ui.Text;
        if (hidden) { WindowStyle = WindowStyle.None; ShowInTaskbar = false; ShowActivated = false; WindowStartupLocation = WindowStartupLocation.Manual; Left = -32000; Top = -32000; }
        else WindowStartupLocation = WindowStartupLocation.CenterScreen;
        _hint = new TextBlock { Foreground = Brushes.White, FontSize = 15, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Text = "۱. وارد حساب بله شوید.  ۲. گفت‌وگوی ‎@barghemanbot‎ را باز کنید.  ۳. وقتی پیام خاموشی پیدا شد، دکمه روشن می‌شود." };
        _pin = new Button { Content = "همین گفت‌وگو را دنبال کن", IsEnabled = false, Style = Ui.Style("Primary"), Margin = new(24, 0, 0, 0) };
        var bar = new DockPanel { Background = Ui.Deep, FlowDirection = FlowDirection.RightToLeft };
        DockPanel.SetDock(_pin, Dock.Left); _pin.HorizontalAlignment = HorizontalAlignment.Left;
        var inner = new DockPanel { Margin = new(24, 14, 24, 14), LastChildFill = true }; DockPanel.SetDock(_pin, Dock.Right); inner.Children.Add(_pin); inner.Children.Add(_hint); bar.Children.Add(inner);
        var root = new DockPanel(); if (!hidden) { DockPanel.SetDock(bar, Dock.Top); root.Children.Add(bar); } root.Children.Add(_web); Content = root;
        Closed += (_, _) => _web.Dispose();
    }
    /// Scrolls to the lowest message, so an old reading position never hides today's notice.
    const string ToNewest = "(()=>{const i=[...document.querySelectorAll('[aria-label=\"message-item\"]')];if(i.length)i.reduce((a,b)=>b.getBoundingClientRect().bottom>a.getBoundingClientRect().bottom?b:a).scrollIntoView({block:'end'})})()";
    static string LoadScript() { using var s = typeof(BaleWindow).Assembly.GetManifestResourceStream("BarghBan.read-chat.js")!; using var r = new StreamReader(s); return r.ReadToEnd(); }

    public static bool Allowed(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == "https" && u.IsDefaultPort && u.UserInfo == "" && u.Host == "web.bale.ai";

    public async Task Start(string uid)
    {
        // Crash dumps stay local and the browser engine's own background traffic is turned off.
        var opt = new CoreWebView2EnvironmentOptions("--disable-background-networking --disable-component-update --disable-domain-reliability --disable-sync --no-pings") { IsCustomCrashReportingEnabled = true, AreBrowserExtensionsEnabled = false };
        var env = await CoreWebView2Environment.CreateAsync(null, _dir, opt);
        await _web.EnsureCoreWebView2Async(env);
        var c = _web.CoreWebView2; var s = c.Settings;
        s.AreHostObjectsAllowed = false; s.IsWebMessageEnabled = false; s.AreDevToolsEnabled = false; s.AreDefaultContextMenusEnabled = false; s.IsStatusBarEnabled = false;
        s.IsPasswordAutosaveEnabled = false; s.IsGeneralAutofillEnabled = false; s.IsReputationCheckingRequired = false; s.AreBrowserAcceleratorKeysEnabled = false;
        c.IsMuted = true;
        c.NavigationStarting += (_, e) => { if (!Allowed(e.Uri)) e.Cancel = true; };
        c.NewWindowRequested += (_, e) => e.Handled = true;
        c.DownloadStarting += (_, e) => e.Cancel = true;
        c.PermissionRequested += (_, e) => { e.State = CoreWebView2PermissionState.Deny; e.Handled = true; };
        c.LaunchingExternalUriScheme += (_, e) => e.Cancel = true;
#if DEBUG
        TestHook?.Invoke(c);
#endif
        c.Navigate(uid.Length > 0 && uid.All(char.IsAsciiDigit) ? "https://web.bale.ai/chat?uid=" + uid : "https://web.bale.ai/");
    }
    public async Task<ChatRead?> Read()
    {
        if (_web.CoreWebView2 is not { } c || !Allowed(c.Source)) return null;
        try { return JsonSerializer.Deserialize<ChatRead>(await c.ExecuteScriptAsync(Script), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); }
        catch (Exception e) when (e is JsonException or InvalidOperationException or System.Runtime.InteropServices.COMException) { return null; }
    }

    /// Setup window: watches the open chat and lets the user pick it once a real notice is visible.
    public void WatchForPin()
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) }; (string uid, List<Outage> found) hit = ("", []);
        t.Tick += async (_, _) =>
        {
            var r = await Read(); var found = r is null ? [] : r.Texts.SelectMany(x => MessageParser.Parse(x, _name)).ToList();
            hit = (r?.Uid ?? "", found); _pin.IsEnabled = hit.uid != "" && found.Count > 0;
            if (_pin.IsEnabled) _hint.Text = "پیام خاموشی شما در این گفت‌وگو پیدا شد. اگر این همان ‎@barghemanbot‎ است، دکمه را بزنید.";
            else if (r is { State: "chat", Texts.Length: > 0 }) _hint.Text = $"در این گفت‌وگو پیام خاموشی هست، ولی نام مشترک به «{_name}» ختم نمی‌شود.";
        };
        _pin.Click += (_, _) => { if (hit.uid != "") { Pinned?.Invoke(hit.uid, hit.found); Close(); } };
        Closed += (_, _) => t.Stop(); t.Start();
    }

    /// Silent check. Only the saved chat is ever read.
    public static async Task<(ReadResult, List<Outage>)> Check(string dataDir, string name, string uid)
    {
        if (uid == "") return (ReadResult.NotConnected, []);
        var w = new BaleWindow(dataDir, name, hidden: true);
        try
        {
            w.Show(); await w.Start(uid); int seen = 0, login = 0;
            for (var i = 0; i < 50; i++)
            {
                await Task.Delay(1000); var r = await w.Read(); if (r is null) continue;
                login = r.State == "login" ? login + 1 : 0; if (login >= 6) return (ReadResult.LoginNeeded, []);
                seen = r.State == "chat" && r.Uid == uid ? seen + 1 : 0;
                if (seen > 0) await w._web.CoreWebView2.ExecuteScriptAsync(ToNewest);
                // Wait a few seconds after the first messages so the newest ones have arrived too.
                if (seen < 6) continue; var bad = MessageParser.Unreadable(r.Texts, name);
                if (!bad || seen >= 15) return (bad ? ReadResult.Unreadable : ReadResult.Ok, r.Texts.SelectMany(x => MessageParser.Parse(x, name)).ToList());
            }
            return (ReadResult.Failed, []);
        }
        catch (Exception e) when (e is WebView2RuntimeNotFoundException or System.Runtime.InteropServices.COMException or InvalidOperationException or IOException or UnauthorizedAccessException) { return (ReadResult.Failed, []); }
        finally { w.Close(); }
    }
}

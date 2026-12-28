package app.barghban

import android.annotation.SuppressLint
import android.app.Presentation
import android.content.Context
import android.graphics.PixelFormat
import android.hardware.display.DisplayManager
import android.media.ImageReader
import android.os.Bundle
import android.os.Message
import android.view.ViewGroup
import android.webkit.*
import androidx.activity.ComponentActivity
import androidx.activity.OnBackPressedCallback
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.compose.ui.viewinterop.AndroidView
import androidx.work.*
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.delay
import kotlinx.coroutines.suspendCancellableCoroutine
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock
import kotlinx.coroutines.withContext
import org.json.JSONObject
import java.time.Instant
import java.util.concurrent.TimeUnit
import kotlin.coroutines.resume

data class ChatRead(val state: String, val uid: String, val texts: List<String>)

object Bale {
    fun allowed(url: String?): Boolean { val u = try { java.net.URI(url ?: return false) } catch (_: java.net.URISyntaxException) { return false }; return u.scheme == "https" && u.host == "web.bale.ai" && u.port == -1 && u.userInfo == null }
    fun address(uid: String) = if (uid.isNotEmpty() && uid.all { it in '0'..'9' }) "https://web.bale.ai/chat?uid=$uid" else "https://web.bale.ai/"

    @SuppressLint("SetJavaScriptEnabled")
    fun view(c: Context) = WebView(c).apply {
        settings.apply { javaScriptEnabled = true; domStorageEnabled = true; allowFileAccess = false; allowContentAccess = false; mixedContentMode = WebSettings.MIXED_CONTENT_NEVER_ALLOW; setGeolocationEnabled(false); setSupportMultipleWindows(false); javaScriptCanOpenWindowsAutomatically = false; mediaPlaybackRequiresUserGesture = true }
        CookieManager.getInstance().setAcceptThirdPartyCookies(this, false)
        webViewClient = object : WebViewClient() {
            override fun shouldOverrideUrlLoading(v: WebView, r: WebResourceRequest) = !allowed(r.url.toString())
            override fun shouldInterceptRequest(v: WebView, r: WebResourceRequest): WebResourceResponse? = if (BuildConfig.DEBUG) java.io.File(c.filesDir, "testpage.html").takeIf { it.exists() }?.let { WebResourceResponse("text/html", "utf-8", it.inputStream()) } else null // debug build only: a fake chat
            override fun onRenderProcessGone(v: WebView, d: RenderProcessGoneDetail) = true
        }
        webChromeClient = object : WebChromeClient() {
            override fun onPermissionRequest(r: PermissionRequest) = r.deny()
            override fun onCreateWindow(v: WebView, d: Boolean, g: Boolean, m: Message) = false
        }
        setDownloadListener { _, _, _, _, _ -> }
    }
    /** Scrolls to the lowest message, so an old reading position never hides today's notice. */
    private const val TO_NEWEST = """(()=>{const i=[...document.querySelectorAll('[aria-label="message-item"]')];if(i.length)i.reduce((a,b)=>b.getBoundingClientRect().bottom>a.getBoundingClientRect().bottom?b:a).scrollIntoView({block:'end'})})()"""
    suspend fun read(v: WebView): ChatRead? {
        if (!allowed(v.url)) return null; val js = v.context.assets.open("read-chat.js").bufferedReader().use { it.readText() }
        val raw = suspendCancellableCoroutine { k -> v.evaluateJavascript(js) { if (k.isActive) k.resume(it) } }
        return try { JSONObject(raw ?: return null).run { val t = getJSONArray("texts"); ChatRead(getString("state"), getString("uid"), List(t.length()) { t.getString(it) }) } } catch (_: org.json.JSONException) { null }
    }

    /** Silent check on a private off-screen display, so the page is laid out as if visible. Only the saved chat is read. */
    suspend fun check(c: Context): String { val asked = Instant.now().epochSecond
        return one.withLock { val s = Store(c).load(); if (s.result == "ok" && s.lastOk >= asked) "ok" else read(c) } } // the app and its background job asked together: one look is enough
    private val one = Mutex()
    private suspend fun read(c: Context): String = withContext(Dispatchers.Main) {
        val s = Store(c).load(); if (s.uid.isEmpty()) return@withContext "none"
        val img = ImageReader.newInstance(480, 960, PixelFormat.RGBA_8888, 2).apply { setOnImageAvailableListener({ it.acquireLatestImage()?.close() }, android.os.Handler(android.os.Looper.getMainLooper())) }
        val vd = c.getSystemService(DisplayManager::class.java).createVirtualDisplay("barghban", 480, 960, 160, img.surface, DisplayManager.VIRTUAL_DISPLAY_FLAG_OWN_CONTENT_ONLY)
        var web: WebView? = null; var show: Presentation? = null; var result = "failed"; var found = emptyList<Outage>()
        try {
            show = Presentation(c, vd.display, R.style.OffScreen); web = view(show.context); show.setContentView(web); show.show(); web.loadUrl(address(s.uid)); var seen = 0; var login = 0
            for (i in 0 until 50) {
                delay(1000); val r = read(web) ?: continue
                login = if (r.state == "login") login + 1 else 0; if (login >= 6) { result = "login"; break }
                seen = if (r.state == "chat" && r.uid == s.uid) seen + 1 else 0
                if (seen > 0) web.evaluateJavascript(TO_NEWEST, null)
                if (seen < 6) continue; val bad = Parser.unreadable(r.texts, s.name)
                if (!bad || seen >= 15) { result = if (bad) "unreadable" else "ok"; found = r.texts.flatMap { Parser.parse(it, s.name) }; break }
            }
        } catch (_: RuntimeException) { result = "failed" } finally { web?.let { (it.parent as? ViewGroup)?.removeView(it); it.destroy() }; try { show?.dismiss() } catch (_: RuntimeException) {}; vd.release(); img.close() }
        if (!Store(c).load().enabled) return@withContext result // switched off meanwhile
        if (result == "ok") Alarms.accept(c, found, "ok") else {
            val before = s.result; Store(c).update { it.copy(result = result, lastTry = Instant.now().epochSecond, fails = it.fails + 1) }
            if (found.isNotEmpty()) { Store(c).update { it.copy(outages = Parser.merge(it.outages, found, Instant.now())) }; Alarms.schedule(c) }
            if ((result == "unreadable" && before != result) || (result == "failed" && s.fails == 2)) Alarms.info(c, "برق‌بان خاموشی‌ها را نمی‌بیند", if (result == "failed") "چند بار پشت سر هم بررسی بله ممکن نشد. بله را خودتان ببینید." else "گفت‌وگو باز شد ولی پیام خاموشی خوانده نشد. بله را خودتان ببینید.")
            if (result == "login" && before != "login") Alarms.info(c, "نشست بله بسته شده است", "برای خواندن پیام‌های خاموشی، برق‌بان را باز کنید و دوباره وارد بله شوید.")
        }
        result
    }
}

class CheckWorker(c: Context, p: WorkerParameters) : CoroutineWorker(c, p) {
    override suspend fun doWork(): Result {
        val s = Store(applicationContext).load(); if (!s.enabled || s.uid.isEmpty()) return Result.success()
        if (s.result == "ok" && Instant.now() < CheckPlan.next(Instant.now(), s.lastOk, s.outages)) return Result.success() // already covered: Bale is not opened
        return if (Bale.check(applicationContext) == "failed" && runAttemptCount < 3) Result.retry() else Result.success()
    }
    companion object {
        fun start(c: Context) = WorkManager.getInstance(c).enqueueUniquePeriodicWork("bale", ExistingPeriodicWorkPolicy.UPDATE, PeriodicWorkRequestBuilder<CheckWorker>(60, TimeUnit.MINUTES).setConstraints(Constraints(requiredNetworkType = NetworkType.CONNECTED)).setBackoffCriteria(BackoffPolicy.LINEAR, 5, TimeUnit.MINUTES).build())
    }
}

/** The app's own Bale window for signing in and choosing the bot chat. */
class BaleActivity : ComponentActivity() {
    override fun onCreate(b: Bundle?) {
        super.onCreate(b); enableEdgeToEdge(androidx.activity.SystemBarStyle.dark(0)); if (!BuildConfig.DEBUG) window.setFlags(android.view.WindowManager.LayoutParams.FLAG_SECURE, android.view.WindowManager.LayoutParams.FLAG_SECURE)
        val s = Store(this).load(); val web = Bale.view(this)
        onBackPressedDispatcher.addCallback(this, object : OnBackPressedCallback(true) { override fun handleOnBackPressed() { if (web.canGoBack()) web.goBack() else finish() } })
        setContent { Theme {
            var uid by remember { mutableStateOf("") }; var found by remember { mutableStateOf(emptyList<Outage>()) }; var other by remember { mutableStateOf(false) }
            LaunchedEffect(Unit) { web.loadUrl(Bale.address(s.uid)); while (true) { delay(1500); val r = Bale.read(web); found = r?.texts?.flatMap { Parser.parse(it, s.name) }.orEmpty(); uid = if (found.isNotEmpty()) r?.uid.orEmpty() else ""; other = r != null && r.texts.isNotEmpty() && found.isEmpty() } }
            Column(Modifier.fillMaxSize().backdrop(false).systemBarsPadding().imePadding()) {
                Column(Modifier.padding(20.dp, 12.dp)) {
                    T(if (uid.isNotEmpty()) "پیام خاموشی شما پیدا شد. اگر این گفت‌وگوی ‎@barghemanbot‎ است، دکمه را بزنید." else if (other) "در این گفت‌وگو نام مشترک به «${s.name}» ختم نمی‌شود." else "وارد بله شوید و گفت‌وگوی ‎@barghemanbot‎ را باز کنید.", 15.sp, Color.White)
                    if (uid.isNotEmpty()) { Spacer(Modifier.height(10.dp)); Main("همین گفت‌وگو را دنبال کن", Modifier.fillMaxWidth()) { val u = uid; val f = found; Store(this@BaleActivity).update { it.copy(uid = u) }; Alarms.accept(this@BaleActivity, f, "ok"); CheckWorker.start(this@BaleActivity); finish() } }
                }
                AndroidView({ web }, Modifier.fillMaxWidth().weight(1f))
            }
        } }
        web.addOnAttachStateChangeListener(object : android.view.View.OnAttachStateChangeListener { override fun onViewAttachedToWindow(v: android.view.View) {}; override fun onViewDetachedFromWindow(v: android.view.View) { if (isFinishing) web.destroy() } })
    }
}

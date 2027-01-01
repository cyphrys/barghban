package app.barghban

import android.content.Context
import org.json.JSONArray
import org.json.JSONObject
import java.time.Instant

data class Settings(val enabled: Boolean = true, val warn: Int = 15, val sound: Boolean = true, val name: String = "", val uid: String = "", val lastOk: Long = 0, val lastTry: Long = 0, val result: String = "none", val outages: List<Outage> = emptyList(), val fails: Int = 0) {
    /** Bale was read and understood, with or without a notice in the chat. */
    val good get() = result == "ok" || result == "empty"
    /** Another subscriber: coming outages of the old one go, and Bale has to be read again. */
    fun who(n: String) = if (n == name) this else copy(name = n, lastOk = 0, result = "none", fails = 0, outages = outages.filter { it.manual || it.start <= Instant.now() || Who.match(n, it.name, it.bill) })
}

/** Private app storage, excluded from every backup. Nothing leaves the phone. */
class Store(c: Context) {
    private val p = c.applicationContext.getSharedPreferences("state", Context.MODE_PRIVATE)
    fun load(): Settings = try {
        val a = JSONArray(p.getString("outages", "[]")); val uid = p.getString("uid", "").orEmpty()
        Settings(p.getBoolean("enabled", true), p.getInt("warn", 15).coerceIn(2, 60), p.getBoolean("sound", true), p.getString("name", "").orEmpty(), if (uid.all { it in '0'..'9' }) uid else "", p.getLong("ok", 0), p.getLong("try", 0), p.getString("result", "none") ?: "none",
            List(a.length()) { a.getJSONObject(it).run { Outage(Instant.ofEpochSecond(getLong("s")), Instant.ofEpochSecond(getLong("e")), getBoolean("m"), getString("r"), getBoolean("k"), getBoolean("q"), optString("n"), optString("b")) } }, p.getInt("fails", 0))
    } catch (_: org.json.JSONException) { Settings() }
    fun update(f: (Settings) -> Settings): Settings = synchronized(lock) {
        val s = f(load()); val cut = Instant.now().minusSeconds(120L * 86_400); val a = JSONArray()
        s.outages.filter { it.end > cut }.forEach { a.put(JSONObject().put("s", it.start.epochSecond).put("e", it.end.epochSecond).put("m", it.manual).put("r", it.reason).put("k", it.skipped).put("q", it.muted).put("n", it.name).put("b", it.bill)) }
        p.edit().putBoolean("enabled", s.enabled).putInt("warn", s.warn).putBoolean("sound", s.sound).putString("name", s.name).putString("uid", s.uid).putInt("fails", s.fails).putLong("ok", s.lastOk).putLong("try", s.lastTry).putString("result", s.result).putString("outages", a.toString()).commit(); s
    }
    fun listen(f: () -> Unit) = android.content.SharedPreferences.OnSharedPreferenceChangeListener { _, _ -> f() }.also { p.registerOnSharedPreferenceChangeListener(it) }
    fun unlisten(l: android.content.SharedPreferences.OnSharedPreferenceChangeListener) = p.unregisterOnSharedPreferenceChangeListener(l)
    private companion object { val lock = Any() }
}

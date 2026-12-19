package com.knownns.contactguard

import android.content.Context
import android.content.SharedPreferences
import org.json.JSONArray
import org.json.JSONObject

data class BlockedCall(val number: String?, val timeMillis: Long, val reason: BlockReason)

/** Persists settings and a bounded history of blocked calls in private SharedPreferences. */
class GuardStore(context: Context) {

    private val prefs: SharedPreferences =
        context.applicationContext.getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE)

    var settings: GuardSettings
        get() = GuardSettings(
            enabled = prefs.getBoolean(KEY_ENABLED, true),
            blockHidden = prefs.getBoolean(KEY_BLOCK_HIDDEN, true),
            allowRepeatCaller = prefs.getBoolean(KEY_ALLOW_REPEAT, false),
            keepInCallLog = prefs.getBoolean(KEY_KEEP_LOG, true),
        )
        set(value) {
            prefs.edit()
                .putBoolean(KEY_ENABLED, value.enabled)
                .putBoolean(KEY_BLOCK_HIDDEN, value.blockHidden)
                .putBoolean(KEY_ALLOW_REPEAT, value.allowRepeatCaller)
                .putBoolean(KEY_KEEP_LOG, value.keepInCallLog)
                .apply()
        }

    fun blockedCalls(): List<BlockedCall> = synchronized(LOCK) {
        val raw = prefs.getString(KEY_HISTORY, null) ?: return emptyList()
        return try {
            val array = JSONArray(raw)
            List(array.length()) { i ->
                val item = array.getJSONObject(i)
                BlockedCall(
                    number = item.optString("n").ifEmpty { null },
                    timeMillis = item.getLong("t"),
                    reason = runCatching { BlockReason.valueOf(item.getString("r")) }
                        .getOrDefault(BlockReason.UNKNOWN_NUMBER),
                )
            }
        } catch (_: Exception) {
            emptyList()
        }
    }

    fun lastBlockedAt(number: String?): Long? {
        if (number == null) return null
        return blockedCalls().firstOrNull { it.number == number }?.timeMillis
    }

    fun recordBlocked(call: BlockedCall) = synchronized(LOCK) {
        val updated = (listOf(call) + blockedCalls()).take(MAX_HISTORY)
        val array = JSONArray()
        updated.forEach {
            array.put(
                JSONObject()
                    .put("n", it.number ?: "")
                    .put("t", it.timeMillis)
                    .put("r", it.reason.name)
            )
        }
        prefs.edit().putString(KEY_HISTORY, array.toString()).apply()
    }

    fun clearHistory() = synchronized(LOCK) {
        prefs.edit().remove(KEY_HISTORY).apply()
    }

    private companion object {
        val LOCK = Any()
        const val PREFS_NAME = "guard"
        const val KEY_ENABLED = "enabled"
        const val KEY_BLOCK_HIDDEN = "block_hidden"
        const val KEY_ALLOW_REPEAT = "allow_repeat"
        const val KEY_KEEP_LOG = "keep_in_call_log"
        const val KEY_HISTORY = "history"
        const val MAX_HISTORY = 200
    }
}

package com.dakos.code

import android.content.Context
import android.content.SharedPreferences
import com.dakos.code.models.ChatSession
import org.json.JSONArray

/**
 * Local persistence for Dakos Code, using SharedPreferences:
 *  - all chat sessions (JSON list) under [SESSIONS_KEY]
 *  - the backend API base URL under [API_URL_KEY]
 *
 * No account, no cloud sync — like Claude's local history, but on-device.
 */
class ChatStorage(context: Context) {

    companion object {
        private const val PREFS_NAME = "dakos_code_prefs"
        private const val SESSIONS_KEY = "dakos_code_sessions_v1"
        private const val API_URL_KEY = "dakos_code_api_url"
    }

    private val prefs: SharedPreferences =
        context.getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE)

    /** Default backend: Kaggle GPU (temporary trycloudflare URL, refresh daily). */
    fun loadApiUrl(): String {
        val url = prefs.getString(API_URL_KEY, null)
        return if (url.isNullOrBlank()) ApiService.DEFAULT_API_URL else url.trim()
    }

    fun saveApiUrl(url: String) {
        prefs.edit().putString(API_URL_KEY, url.trim()).apply()
    }

    fun loadSessions(): List<ChatSession> {
        val raw = prefs.getString(SESSIONS_KEY, null) ?: return emptyList()
        if (raw.isBlank()) return emptyList()
        return try {
            val arr = JSONArray(raw)
            val sessions = mutableListOf<ChatSession>()
            for (i in 0 until arr.length()) {
                sessions.add(ChatSession.fromJson(arr.getJSONObject(i)))
            }
            sessions.sortByDescending { it.updatedAt }
            sessions
        } catch (_: Exception) {
            emptyList()
        }
    }

    fun saveSessions(sessions: List<ChatSession>) {
        val arr = JSONArray()
        for (s in sessions) arr.put(s.toJson())
        prefs.edit().putString(SESSIONS_KEY, arr.toString()).apply()
    }
}

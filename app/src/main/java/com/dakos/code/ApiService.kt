package com.dakos.code

import com.dakos.code.models.ChatMessage
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import okhttp3.MediaType.Companion.toMediaType
import okhttp3.OkHttpClient
import okhttp3.Request
import okhttp3.RequestBody.Companion.toRequestBody
import org.json.JSONArray
import org.json.JSONObject
import java.util.concurrent.TimeUnit

/**
 * HTTP client for the Dakos Code backend (backend/server.py on Kaggle).
 *
 * This is the key fix over the Flutter app: the Dart/Flutter HTTP client
 * is blocked by Cloudflare's bot protection (its TLS fingerprint looks
 * like a bot), while Chrome on the same phone reaches /health fine.
 * OkHttp is the standard native Android HTTP client and is not blocked;
 * we also send a Chrome User-Agent on every request, as the browser does.
 */
class ApiService(baseUrl: String) {

    companion object {
        const val DEFAULT_API_URL =
            "https://subject-sublime-mysterious-paintings.trycloudflare.com"

        const val SYSTEM_PROMPT =
            "أنت Dakos Code، مساعد ذكي ومفيد يعمل بنموذج MiniCPM-3-4B. " +
                "قاعدة صارمة: أجب باللغة العربية فقط دائماً، ولا تكتب أي كلمة " +
                "بالإنجليزية أو الصينية أبداً في أي رد. أجب باختصار شديد: جمل " +
                "قصيرة ومباشرة، بلا مقدمات وبلا إطالة. عندما يطلب المستخدم كوداً، " +
                "اكتب الكود مباشرة ولا تسأل أي سؤال؛ وإن لم يحدد لغة برمجة، " +
                "استخدم بايثون افتراضياً، مع شرح بالعربية فقط."

        private const val USER_AGENT =
            "Mozilla/5.0 (Linux; Android 13; CPH2211) AppleWebKit/537.36 " +
                "(KHTML, like Gecko) Chrome/120.0.0.0 Mobile Safari/537.36"

        private val JSON_MEDIA_TYPE = "application/json; charset=utf-8".toMediaType()
    }

    /** Normalised base URL: trimmed, no trailing slashes, https:// if no scheme. */
    val base: String

    init {
        var url = baseUrl.trim().trimEnd('/')
        // If the user pasted the host without a scheme, Uri parsing would
        // treat it as a relative path and fail with "No host specified".
        if (!url.contains("://")) url = "https://$url"
        base = url
    }

    private val client: OkHttpClient = OkHttpClient.Builder()
        .connectTimeout(30, TimeUnit.SECONDS)
        .readTimeout(5, TimeUnit.MINUTES)
        .writeTimeout(30, TimeUnit.SECONDS)
        .build()

    data class HealthResult(
        val reachable: Boolean,
        val modelLoaded: Boolean,
        val detail: String?
    )

    /** GET /health — true when the server is up and the model is loaded. */
    suspend fun checkHealth(): HealthResult = withContext(Dispatchers.IO) {
        try {
            val request = Request.Builder()
                .url("$base/health")
                .header("User-Agent", USER_AGENT)
                .get()
                .build()
            val call = client.newCall(request)
            // 10s total timeout for the health probe.
            call.timeout().timeout(10, TimeUnit.SECONDS)
            call.execute().use { res ->
                if (res.code != 200) {
                    return@withContext HealthResult(true, false, "HTTP ${res.code}")
                }
                val body = JSONObject(res.body?.string().orEmpty())
                HealthResult(
                    reachable = true,
                    modelLoaded = body.optBoolean("model_loaded", false),
                    detail = if (body.isNull("detail")) null else body.optString("detail")
                )
            }
        } catch (e: Exception) {
            HealthResult(false, false, e.toString())
        }
    }

    private fun buildChatBody(history: List<ChatMessage>, stream: Boolean): String {
        val messages = JSONArray()
        messages.put(
            JSONObject().put("role", "system").put("content", SYSTEM_PROMPT)
        )
        for (m in history) {
            messages.put(JSONObject().put("role", m.role).put("content", m.content))
        }
        return JSONObject()
            .put("messages", messages)
            .put("max_tokens", 256)
            .put("temperature", 0.7)
            .put("stream", stream)
            .toString()
    }

    private fun buildChatRequest(stream: Boolean, history: List<ChatMessage>): Request =
        Request.Builder()
            .url("$base/chat")
            .header("User-Agent", USER_AGENT)
            .post(buildChatBody(history, stream).toRequestBody(JSON_MEDIA_TYPE))
            .build()

    /** POST /chat without streaming. Returns the full reply text. */
    suspend fun sendChat(history: List<ChatMessage>): String = withContext(Dispatchers.IO) {
        client.newCall(buildChatRequest(stream = false, history = history))
            .execute().use { res ->
                if (res.code != 200) throw ApiException(errorDetail(res.code, res.body?.string()))
                val body = JSONObject(res.body?.string().orEmpty())
                body.optString("reply", "")
            }
    }

    /**
     * POST /chat with stream=true. Calls [onToken] for each streamed token
     * as it arrives (SSE lines `data: {"token": "..."}`), and returns the
     * full reply text when the server sends `data: [DONE]`.
     */
    suspend fun streamChat(
        history: List<ChatMessage>,
        onToken: (String) -> Unit
    ): String = withContext(Dispatchers.IO) {
        val reply = StringBuilder()
        client.newCall(buildChatRequest(stream = true, history = history))
            .execute().use { res ->
                if (res.code != 200) {
                    throw ApiException(errorDetail(res.code, res.body?.string()))
                }
                val source = res.body?.source()
                    ?: throw ApiException("Empty response from server")
                while (true) {
                    val line = source.readUtf8Line() ?: break
                    val trimmed = line.trim()
                    if (!trimmed.startsWith("data:")) continue
                    val data = trimmed.substring(5).trim()
                    if (data == "[DONE]") break
                    if (data.isEmpty()) continue
                    val token = JSONObject(data).optString("token", "")
                    if (token.isNotEmpty()) {
                        reply.append(token)
                        withContext(Dispatchers.Main) { onToken(token) }
                    }
                }
            }
        reply.toString()
    }

    private fun errorDetail(status: Int, body: String?): String {
        if (!body.isNullOrBlank()) {
            try {
                val decoded = JSONObject(body)
                val detail = decoded.optString("detail", "")
                if (detail.isNotEmpty()) return "Server error ($status): $detail"
            } catch (_: Exception) {
                // Body is not JSON — fall through to the generic message.
            }
            if (body.trim().isNotEmpty() && body.length < 300) {
                return "Server error ($status): $body"
            }
        }
        return "Server error: HTTP $status"
    }
}

class ApiException(message: String) : Exception(message)

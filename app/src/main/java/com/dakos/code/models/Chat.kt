package com.dakos.code.models

import org.json.JSONArray
import org.json.JSONObject
import java.util.UUID

/** A single chat message. Role is "user", "assistant" or "system". */
data class ChatMessage(
    val role: String,
    val content: String
) {
    fun toJson(): JSONObject = JSONObject()
        .put("role", role)
        .put("content", content)

    companion object {
        fun fromJson(obj: JSONObject): ChatMessage = ChatMessage(
            role = obj.optString("role", "user"),
            content = obj.optString("content", "")
        )
    }
}

/** One conversation in the history sidebar. */
data class ChatSession(
    val id: String = UUID.randomUUID().toString(),
    var title: String = "New chat",
    val messages: MutableList<ChatMessage> = mutableListOf(),
    val createdAt: Long = System.currentTimeMillis(),
    var updatedAt: Long = System.currentTimeMillis()
) {
    fun toJson(): JSONObject {
        val arr = JSONArray()
        for (m in messages) arr.put(m.toJson())
        return JSONObject()
            .put("id", id)
            .put("title", title)
            .put("messages", arr)
            .put("createdAt", createdAt)
            .put("updatedAt", updatedAt)
    }

    companion object {
        fun fromJson(obj: JSONObject): ChatSession {
            val messages = mutableListOf<ChatMessage>()
            val arr = obj.optJSONArray("messages")
            if (arr != null) {
                for (i in 0 until arr.length()) {
                    messages.add(ChatMessage.fromJson(arr.getJSONObject(i)))
                }
            }
            return ChatSession(
                id = obj.optString("id", UUID.randomUUID().toString()),
                title = obj.optString("title", "New chat"),
                messages = messages,
                createdAt = obj.optLong("createdAt", System.currentTimeMillis()),
                updatedAt = obj.optLong("updatedAt", System.currentTimeMillis())
            )
        }
    }
}

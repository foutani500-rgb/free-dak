package com.dakos.code.ui

import android.content.ClipData
import android.content.ClipboardManager
import android.content.Context
import android.view.Gravity
import android.view.LayoutInflater
import android.view.ViewGroup
import android.widget.LinearLayout
import android.widget.Toast
import androidx.recyclerview.widget.RecyclerView
import com.dakos.code.R
import com.dakos.code.databinding.ItemMessageBinding
import com.dakos.code.models.ChatMessage
import io.noties.markwon.Markwon

/**
 * Chat message list. User messages are right-aligned in a terracotta-tinted
 * bubble; assistant messages are left-aligned and rendered as Markdown.
 * While a reply is streaming, the in-progress message is shown as plain
 * text (cheap to update); Markdown is applied once streaming finishes.
 */
class ChatAdapter(
    private val context: Context,
    private val messages: List<ChatMessage>
) : RecyclerView.Adapter<ChatAdapter.MessageViewHolder>() {

    private val markwon: Markwon = Markwon.create(context)

    /** Position of the message currently streaming, or -1. */
    var streamingPosition: Int = -1

    inner class MessageViewHolder(val binding: ItemMessageBinding) :
        RecyclerView.ViewHolder(binding.root)

    override fun onCreateViewHolder(parent: ViewGroup, viewType: Int): MessageViewHolder {
        val binding = ItemMessageBinding.inflate(
            LayoutInflater.from(parent.context), parent, false
        )
        return MessageViewHolder(binding)
    }

    override fun getItemCount(): Int = messages.size

    override fun onBindViewHolder(holder: MessageViewHolder, position: Int) {
        val message = messages[position]
        val binding = holder.binding
        val isUser = message.role == "user"

        // Alignment + bubble style by role.
        val params = binding.messageBubble.layoutParams as LinearLayout.LayoutParams
        if (isUser) {
            params.gravity = Gravity.END
            binding.messageBubble.setBackgroundResource(R.drawable.message_bubble_user)
            binding.messageText.setTextColor(
                context.getColor(R.color.message_text_dark)
            )
        } else {
            params.gravity = Gravity.START
            binding.messageBubble.setBackgroundResource(R.drawable.message_bubble_assistant)
            binding.messageText.setTextColor(
                context.getColor(R.color.message_text_dark)
            )
        }
        binding.messageBubble.layoutParams = params

        // Text: plain while streaming, Markdown once the reply is complete.
        if (!isUser && position != streamingPosition) {
            markwon.setMarkdown(binding.messageText, message.content)
        } else {
            binding.messageText.text = message.content
        }

        binding.copyButton.setOnClickListener {
            val clipboard =
                context.getSystemService(Context.CLIPBOARD_SERVICE) as ClipboardManager
            clipboard.setPrimaryClip(
                ClipData.newPlainText("Dakos Code", message.content)
            )
            Toast.makeText(context, R.string.copied, Toast.LENGTH_SHORT).show()
        }
    }
}

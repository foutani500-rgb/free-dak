package com.dakos.code.ui

import android.view.LayoutInflater
import android.view.ViewGroup
import androidx.recyclerview.widget.RecyclerView
import com.dakos.code.databinding.ItemSessionBinding
import com.dakos.code.models.ChatSession

/**
 * Conversation history list shown in the navigation drawer.
 * Tap to open a conversation, long-press to rename, trash icon to delete.
 */
class SessionAdapter(
    private val sessions: List<ChatSession>,
    private val currentSessionId: String?,
    private val onOpen: (ChatSession) -> Unit,
    private val onDelete: (ChatSession) -> Unit,
    private val onRename: (ChatSession) -> Unit
) : RecyclerView.Adapter<SessionAdapter.SessionViewHolder>() {

    inner class SessionViewHolder(val binding: ItemSessionBinding) :
        RecyclerView.ViewHolder(binding.root)

    override fun onCreateViewHolder(parent: ViewGroup, viewType: Int): SessionViewHolder {
        val binding = ItemSessionBinding.inflate(
            LayoutInflater.from(parent.context), parent, false
        )
        return SessionViewHolder(binding)
    }

    override fun getItemCount(): Int = sessions.size

    override fun onBindViewHolder(holder: SessionViewHolder, position: Int) {
        val session = sessions[position]
        val binding = holder.binding
        binding.sessionTitle.text = session.title
        // Highlight the open conversation.
        binding.root.isSelected = session.id == currentSessionId
        binding.root.alpha = if (session.id == currentSessionId) 1.0f else 0.75f

        binding.root.setOnClickListener { onOpen(session) }
        binding.root.setOnLongClickListener {
            onRename(session)
            true
        }
        binding.sessionDeleteButton.setOnClickListener { onDelete(session) }
    }
}

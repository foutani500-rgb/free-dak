package com.dakos.code

import android.os.Bundle
import android.view.inputmethod.EditorInfo
import android.widget.EditText
import android.widget.Toast
import androidx.activity.OnBackPressedCallback
import androidx.appcompat.app.AlertDialog
import androidx.appcompat.app.AppCompatActivity
import androidx.core.view.GravityCompat
import androidx.lifecycle.lifecycleScope
import androidx.recyclerview.widget.LinearLayoutManager
import com.dakos.code.databinding.ActivityMainBinding
import com.dakos.code.databinding.DialogSettingsBinding
import com.dakos.code.models.ChatMessage
import com.dakos.code.models.ChatSession
import com.dakos.code.ui.ChatAdapter
import com.dakos.code.ui.SessionAdapter
import kotlinx.coroutines.launch

/**
 * Dakos Code — native Android chat client for the MiniCPM-3-4B backend.
 *
 * Claude-style UI: warm background, terracotta accent, message list,
 * input box, navigation drawer with conversation history and settings.
 * Networking goes through [ApiService] (OkHttp), which Cloudflare does
 * not block — unlike the Flutter/Dart HTTP client it replaces.
 */
class MainActivity : AppCompatActivity() {

    private lateinit var binding: ActivityMainBinding
    private lateinit var storage: ChatStorage
    private lateinit var apiService: ApiService

    private val sessions = mutableListOf<ChatSession>()
    private lateinit var currentSession: ChatSession
    private lateinit var chatAdapter: ChatAdapter
    private lateinit var sessionAdapter: SessionAdapter

    private var isSending = false

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        binding = ActivityMainBinding.inflate(layoutInflater)
        setContentView(binding.root)

        storage = ChatStorage(this)
        apiService = ApiService(storage.loadApiUrl())

        setSupportActionBar(binding.toolbar)
        supportActionBar?.title = getString(R.string.app_name)
        binding.toolbar.setNavigationOnClickListener {
            binding.drawerLayout.openDrawer(GravityCompat.START)
        }

        onBackPressedDispatcher.addCallback(this, object : OnBackPressedCallback(true) {
            override fun handleOnBackPressed() {
                if (binding.drawerLayout.isDrawerOpen(GravityCompat.START)) {
                    binding.drawerLayout.closeDrawer(GravityCompat.START)
                } else {
                    isEnabled = false
                    onBackPressedDispatcher.onBackPressed()
                }
            }
        })

        // Message list.
        binding.messagesRecyclerView.layoutManager = LinearLayoutManager(this)

        // History list in the drawer.
        binding.sessionsRecyclerView.layoutManager = LinearLayoutManager(this)
        sessionAdapter = SessionAdapter(
            sessions = sessions,
            currentSessionId = null,
            onOpen = { openSession(it) },
            onDelete = { showDeleteDialog(it) },
            onRename = { showRenameDialog(it) }
        )
        binding.sessionsRecyclerView.adapter = sessionAdapter

        binding.sendButton.setOnClickListener { sendMessage() }
        binding.messageInput.setOnEditorActionListener { _, actionId, _ ->
            if (actionId == EditorInfo.IME_ACTION_SEND) {
                sendMessage()
                true
            } else false
        }
        binding.newChatButton.setOnClickListener { newChat() }
        binding.settingsButton.setOnClickListener { showSettingsDialog() }

        // Load saved conversations, or start a fresh one.
        sessions.addAll(storage.loadSessions())
        if (sessions.isEmpty()) {
            val first = ChatSession()
            sessions.add(first)
            storage.saveSessions(sessions)
        }
        openSession(sessions.first())
    }

    // ------------------------------------------------------------------
    // Sessions
    // ------------------------------------------------------------------

    private fun openSession(session: ChatSession) {
        currentSession = session
        chatAdapter = ChatAdapter(this, currentSession.messages)
        binding.messagesRecyclerView.adapter = chatAdapter
        binding.messagesRecyclerView.scrollToPosition(
            (currentSession.messages.size - 1).coerceAtLeast(0)
        )
        refreshSessionList()
        updateEmptyState()
        binding.drawerLayout.closeDrawer(GravityCompat.START)
    }

    private fun newChat() {
        val session = ChatSession()
        sessions.add(0, session)
        storage.saveSessions(sessions)
        openSession(session)
    }

    private fun refreshSessionList() {
        sessionAdapter = SessionAdapter(
            sessions = sessions,
            currentSessionId = currentSession.id,
            onOpen = { openSession(it) },
            onDelete = { showDeleteDialog(it) },
            onRename = { showRenameDialog(it) }
        )
        binding.sessionsRecyclerView.adapter = sessionAdapter
    }

    private fun moveSessionToTop(session: ChatSession) {
        sessions.remove(session)
        sessions.add(0, session)
        session.updatedAt = System.currentTimeMillis()
        storage.saveSessions(sessions)
        refreshSessionList()
    }

    // ------------------------------------------------------------------
    // Sending
    // ------------------------------------------------------------------

    private fun sendMessage() {
        if (isSending) return
        val text = binding.messageInput.text.toString().trim()
        if (text.isEmpty()) return

        binding.messageInput.setText("")

        val userMessage = ChatMessage(role = "user", content = text)
        currentSession.messages.add(userMessage)
        if (currentSession.title == getString(R.string.new_chat)) {
            currentSession.title = text.take(40)
        }

        // Empty assistant message that the stream will fill in.
        val assistantMessage = ChatMessage(role = "assistant", content = "")
        currentSession.messages.add(assistantMessage)
        val assistantIndex = currentSession.messages.lastIndex

        chatAdapter.streamingPosition = assistantIndex
        chatAdapter.notifyItemRangeInserted(assistantIndex - 1, 2)
        scrollToBottom()
        updateEmptyState()
        storage.saveSessions(sessions)
        moveSessionToTop(currentSession)

        isSending = true
        binding.sendButton.isEnabled = false

        lifecycleScope.launch {
            try {
                // History sent to the server excludes the empty assistant
                // placeholder that the stream is about to fill in.
                val history = currentSession.messages.take(assistantIndex)
                val fullReply = apiService.streamChat(history) { token ->
                    // onToken already runs on the main thread (see ApiService).
                    val current = currentSession.messages[assistantIndex]
                    currentSession.messages[assistantIndex] =
                        current.copy(content = current.content + token)
                    chatAdapter.notifyItemChanged(assistantIndex)
                    scrollToBottom()
                }
                // Stream finished: re-render the reply as Markdown.
                currentSession.messages[assistantIndex] =
                    ChatMessage(role = "assistant", content = fullReply)
                chatAdapter.streamingPosition = -1
                chatAdapter.notifyItemChanged(assistantIndex)
                storage.saveSessions(sessions)
            } catch (e: Exception) {
                val errorText = "Sorry, I could not reach the Dakos Code server at " +
                    "${apiService.base}. ${e.message ?: e.toString()}\n\n" +
                    getString(R.string.backend_hint)
                currentSession.messages[assistantIndex] =
                    ChatMessage(role = "assistant", content = errorText)
                chatAdapter.streamingPosition = -1
                chatAdapter.notifyItemChanged(assistantIndex)
                storage.saveSessions(sessions)
            } finally {
                isSending = false
                binding.sendButton.isEnabled = true
            }
        }
    }

    private fun scrollToBottom() {
        val count = chatAdapter.itemCount
        if (count > 0) {
            binding.messagesRecyclerView.scrollToPosition(count - 1)
        }
    }

    private fun updateEmptyState() {
        binding.emptyStateText.visibility =
            if (currentSession.messages.isEmpty()) android.view.View.VISIBLE
            else android.view.View.GONE
    }

    // ------------------------------------------------------------------
    // Settings
    // ------------------------------------------------------------------

    private fun showSettingsDialog() {
        val dialogBinding = DialogSettingsBinding.inflate(layoutInflater)
        dialogBinding.apiUrlInput.setText(storage.loadApiUrl())

        val dialog = AlertDialog.Builder(this)
            .setView(dialogBinding.root)
            .setCancelable(true)
            .create()

        dialogBinding.testButton.setOnClickListener {
            val url = dialogBinding.apiUrlInput.text.toString().trim()
            if (url.isEmpty()) {
                dialogBinding.testResultText.text = getString(R.string.url_empty)
                return@setOnClickListener
            }
            dialogBinding.testResultText.text = getString(R.string.testing)
            dialogBinding.testButton.isEnabled = false
            lifecycleScope.launch {
                val probe = ApiService(url)
                val result = probe.checkHealth()
                dialogBinding.testButton.isEnabled = true
                dialogBinding.testResultText.text = when {
                    result.reachable && result.modelLoaded ->
                        getString(R.string.test_connected)
                    result.reachable ->
                        getString(R.string.test_reachable_no_model)
                    else -> getString(R.string.test_unreachable) +
                        (result.detail?.let { "\n$it" } ?: "")
                }
            }
        }

        dialogBinding.saveButton.setOnClickListener {
            val url = dialogBinding.apiUrlInput.text.toString().trim()
            if (url.isNotEmpty()) {
                storage.saveApiUrl(url)
                apiService = ApiService(url)
                Toast.makeText(this, R.string.saved, Toast.LENGTH_SHORT).show()
            }
            dialog.dismiss()
        }
        dialogBinding.cancelButton.setOnClickListener { dialog.dismiss() }

        dialog.show()
    }

    // ------------------------------------------------------------------
    // Rename / delete
    // ------------------------------------------------------------------

    private fun showRenameDialog(session: ChatSession) {
        val input = EditText(this)
        input.setText(session.title)
        input.selectAll()
        AlertDialog.Builder(this)
            .setTitle(R.string.rename_chat)
            .setView(input)
            .setPositiveButton(R.string.save) { _, _ ->
                val name = input.text.toString().trim()
                if (name.isNotEmpty()) {
                    session.title = name
                    session.updatedAt = System.currentTimeMillis()
                    storage.saveSessions(sessions)
                    refreshSessionList()
                }
            }
            .setNegativeButton(R.string.cancel, null)
            .show()
    }

    private fun showDeleteDialog(session: ChatSession) {
        AlertDialog.Builder(this)
            .setTitle(R.string.delete_chat)
            .setMessage(getString(R.string.delete_chat_confirm, session.title))
            .setPositiveButton(R.string.delete) { _, _ ->
                val wasCurrent = session.id == currentSession.id
                sessions.remove(session)
                if (sessions.isEmpty()) sessions.add(ChatSession())
                storage.saveSessions(sessions)
                if (wasCurrent) openSession(sessions.first()) else refreshSessionList()
            }
            .setNegativeButton(R.string.cancel, null)
            .show()
    }
}

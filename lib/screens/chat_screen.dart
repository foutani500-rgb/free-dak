import 'dart:async';
import 'dart:math';

import 'package:flutter/material.dart';

import '../models/chat.dart';
import '../services/api_service.dart';
import '../services/chat_storage.dart';
import '../widgets/app_sidebar.dart';
import '../widgets/message_bubble.dart';

/// The main Dakos Code screen — Claude-style.
///
/// Wide screens (>= 900 px): permanent sidebar on the left.
/// Narrow screens: the sidebar becomes a drawer.
/// The chat itself: message list, streaming replies, composer at the
/// bottom, and a settings dialog for the backend API URL.
class ChatScreen extends StatefulWidget {
  const ChatScreen({super.key});

  @override
  State<ChatScreen> createState() => _ChatScreenState();
}

class _ChatScreenState extends State<ChatScreen> {
  static const _systemPrompt =
      'You are Dakos Code, a helpful AI assistant powered by MiniCPM-3-4B. '
      'Answer clearly and concisely. When the user asks for code, provide '
      'clean, well-commented code.';

  static const _suggestions = [
    'Explain quantum computing in simple terms',
    'Write a Python function to find prime numbers',
    'Give me ideas for a healthy breakfast',
    'Write a short poem about the sea',
  ];

  final ChatStorage _storage = ChatStorage();
  final TextEditingController _inputController = TextEditingController();
  final ScrollController _scrollController = ScrollController();

  List<ChatSession> _sessions = [];
  String? _currentSessionId;
  String _apiUrl = ChatStorage.defaultApiUrl;
  bool _loading = true;
  bool _isStreaming = false;
  bool? _modelLoaded;
  StreamSubscription<String>? _streamSub;

  ApiService get _api => ApiService(baseUrl: _apiUrl);

  ChatSession? get _currentSession {
    for (final s in _sessions) {
      if (s.id == _currentSessionId) return s;
    }
    return null;
  }

  @override
  void initState() {
    super.initState();
    _init();
  }

  Future<void> _init() async {
    final sessions = await _storage.loadSessions();
    final apiUrl = await _storage.loadApiUrl();
    if (!mounted) return;
    setState(() {
      _sessions = sessions;
      _apiUrl = apiUrl;
      _currentSessionId = sessions.isEmpty ? null : sessions.first.id;
      _loading = false;
    });
    _checkHealth();
  }

  Future<void> _checkHealth() async {
    final health = await _api.checkHealth();
    if (!mounted) return;
    setState(() => _modelLoaded = health.reachable ? health.modelLoaded : null);
  }

  Future<void> _persist() async {
    await _storage.saveSessions(_sessions);
  }

  String _newId() =>
      '${DateTime.now().millisecondsSinceEpoch}${Random().nextInt(10000)}';

  void _newChat() {
    final session = ChatSession(id: _newId(), title: 'New chat');
    setState(() {
      _sessions.insert(0, session);
      _currentSessionId = session.id;
    });
    _persist();
  }

  void _selectSession(ChatSession session) {
    if (_isStreaming) return; // don't switch mid-reply
    setState(() => _currentSessionId = session.id);
    if (Scaffold.of(context).isDrawerOpen) Navigator.of(context).pop();
  }

  void _renameSession(ChatSession session, String newTitle) {
    setState(() {
      session.title = newTitle;
      session.updatedAt = DateTime.now();
    });
    _persist();
  }

  void _deleteSession(ChatSession session) {
    setState(() {
      _sessions.removeWhere((s) => s.id == session.id);
      if (_currentSessionId == session.id) {
        _currentSessionId = _sessions.isEmpty ? null : _sessions.first.id;
      }
    });
    _persist();
  }

  void _scrollToBottom() {
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!_scrollController.hasClients) return;
      _scrollController.animateTo(
        _scrollController.position.maxScrollExtent,
        duration: const Duration(milliseconds: 200),
        curve: Curves.easeOut,
      );
    });
  }

  Future<void> _send([String? presetText]) async {
    final text = (presetText ?? _inputController.text).trim();
    if (text.isEmpty || _isStreaming) return;

    var session = _currentSession;
    if (session == null) {
      final created = ChatSession(id: _newId(), title: 'New chat');
      _sessions.insert(0, created);
      _currentSessionId = created.id;
      session = created;
    }

    final userMessage = ChatMessage(role: ChatRole.user, content: text);
    final assistantMessage = ChatMessage(role: ChatRole.assistant, content: '');
    // Copy to a final local: promotion of `session` is lost inside the
    // setState closure, so the non-null session is captured explicitly.
    final current = session;
    setState(() {
      _inputController.clear();
      current.messages.add(userMessage);
      if (current.messages.where((m) => m.role == ChatRole.user).length == 1) {
        current.autoTitleFrom(text);
      }
      current.messages.add(assistantMessage);
      current.updatedAt = DateTime.now();
      _isStreaming = true;
    });
    _persist();
    _scrollToBottom();

    // History sent to the model: system prompt + full conversation.
    final history = <ChatMessage>[
      ChatMessage(role: ChatRole.system, content: _systemPrompt),
      ...current.messages.where((m) => m.content.isNotEmpty),
    ];

    var receivedAnything = false;
    try {
      _streamSub = _api.streamChat(history).listen(
        (token) {
          receivedAnything = true;
          setState(() => assistantMessage.content += token);
          _scrollToBottom();
        },
        onError: (Object error) async {
          // Streaming failed: fall back to a single non-streaming request.
          if (!receivedAnything) {
            try {
              final reply = await _api.sendChat(history);
              setState(() => assistantMessage.content = reply);
            } catch (_) {
              setState(() => assistantMessage.content = _errorText(error));
            }
          }
          _finishStreaming();
        },
        onDone: _finishStreaming,
        cancelOnError: true,
      );
    } catch (error) {
      if (!receivedAnything) {
        setState(() => assistantMessage.content = _errorText(error));
      }
      _finishStreaming();
    }
  }

  String _errorText(Object error) {
    final detail = error.toString();
    return 'Sorry, I could not reach the Dakos Code server at $_apiUrl.\n\n'
        '$detail\n\n'
        'Make sure the backend is running:\n'
        '  cd backend && python server.py\n'
        'and that the API URL in Settings matches the server address.';
  }

  void _finishStreaming() {
    if (!mounted) return;
    setState(() => _isStreaming = false);
    _persist();
    _scrollToBottom();
  }

  void _stopStreaming() {
    _streamSub?.cancel();
    _streamSub = null;
    _finishStreaming();
  }

  Future<void> _showSettings() async {
    final controller = TextEditingController(text: _apiUrl);
    var testing = false;
    String? testResult;
    final saved = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDialogState) => AlertDialog(
          title: const Text('Settings'),
          content: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              const Text('Backend API URL', style: TextStyle(fontWeight: FontWeight.w600)),
              const SizedBox(height: 6),
              TextField(
                controller: controller,
                decoration: const InputDecoration(
                  hintText: 'http://10.0.2.2:8000',
                  border: OutlineInputBorder(),
                ),
              ),
              const SizedBox(height: 8),
              const Text(
                'Android emulator: use http://10.0.2.2:8000\n'
                'Real phone on same Wi-Fi: use your computer\'s LAN IP,\n'
                'e.g. http://192.168.1.5:8000',
                style: TextStyle(fontSize: 12, color: Colors.grey),
              ),
              const SizedBox(height: 12),
              Row(
                children: [
                  OutlinedButton(
                    onPressed: testing
                        ? null
                        : () async {
                            setDialogState(() {
                              testing = true;
                              testResult = null;
                            });
                            final url = controller.text.trim();
                            final result = await ApiService(baseUrl: url).checkHealth();
                            setDialogState(() {
                              testing = false;
                              testResult = !result.reachable
                                  ? 'Cannot reach the server.'
                                  : result.modelLoaded
                                      ? 'Connected — model ready.'
                                      : 'Connected, but the model is not loaded yet.';
                            });
                          },
                    child: const Text('Test connection'),
                  ),
                  if (testResult != null) ...[
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(testResult!, style: const TextStyle(fontSize: 12)),
                    ),
                  ],
                ],
              ),
              const SizedBox(height: 8),
              const Text(
                'Model: MiniCPM-3-4B (text only — no image understanding)',
                style: TextStyle(fontSize: 12, color: Colors.grey),
              ),
            ],
          ),
          actions: [
            TextButton(
              onPressed: () => Navigator.of(ctx).pop(false),
              child: const Text('Cancel'),
            ),
            TextButton(
              onPressed: () => Navigator.of(ctx).pop(true),
              child: const Text('Save'),
            ),
          ],
        ),
      ),
    );
    if (saved == true) {
      final url = controller.text.trim();
      if (url.isNotEmpty && url != _apiUrl) {
        setState(() => _apiUrl = url);
        await _storage.saveApiUrl(url);
        _checkHealth();
      }
    }
  }

  @override
  void dispose() {
    _streamSub?.cancel();
    _inputController.dispose();
    _scrollController.dispose();
    super.dispose();
  }

  // -------------------------------------------------------------------------
  // Layout
  // -------------------------------------------------------------------------
  @override
  Widget build(BuildContext context) {
    if (_loading) {
      return const Scaffold(
        body: Center(child: CircularProgressIndicator()),
      );
    }
    final sidebar = AppSidebar(
      sessions: _sessions,
      currentSessionId: _currentSessionId,
      onNewChat: _newChat,
      onSelect: _selectSession,
      onRename: _renameSession,
      onDelete: _deleteSession,
      onOpenSettings: _showSettings,
      modelLoaded: _modelLoaded,
    );
    return LayoutBuilder(
      builder: (context, constraints) {
        final wide = constraints.maxWidth >= 900;
        final chatArea = _buildChatArea(wide: wide);
        if (wide) {
          return Scaffold(
            body: Row(
              children: [
                SizedBox(width: 280, child: sidebar),
                Expanded(child: chatArea),
              ],
            ),
          );
        }
        return Scaffold(
          appBar: AppBar(
            title: Text(_currentSession?.title ?? 'Dakos Code'),
            actions: [
              IconButton(
                tooltip: 'New chat',
                icon: const Icon(Icons.add),
                onPressed: _newChat,
              ),
              IconButton(
                tooltip: 'Settings',
                icon: const Icon(Icons.settings),
                onPressed: _showSettings,
              ),
            ],
          ),
          drawer: Drawer(child: sidebar),
          body: chatArea,
        );
      },
    );
  }

  Widget _buildChatArea({required bool wide}) {
    final session = _currentSession;
    final messages = session?.messages ?? [];
    return Column(
      children: [
        if (wide)
          Container(
            height: 56,
            padding: const EdgeInsets.symmetric(horizontal: 16),
            decoration: const BoxDecoration(
              border: Border(bottom: BorderSide(color: Color(0xFFE8E4DA))),
            ),
            child: Row(
              children: [
                Expanded(
                  child: Text(
                    session?.title ?? 'Dakos Code',
                    style: const TextStyle(fontSize: 16, fontWeight: FontWeight.w600),
                    overflow: TextOverflow.ellipsis,
                  ),
                ),
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                  decoration: BoxDecoration(
                    color: const Color(0xFFF0EEE6),
                    borderRadius: BorderRadius.circular(20),
                  ),
                  child: const Text('MiniCPM-3-4B', style: TextStyle(fontSize: 12)),
                ),
                const SizedBox(width: 8),
                IconButton(
                  tooltip: 'Settings',
                  icon: const Icon(Icons.settings),
                  onPressed: _showSettings,
                ),
              ],
            ),
          ),
        Expanded(
          child: messages.isEmpty
              ? _buildEmptyState()
              : ListView.builder(
                  controller: _scrollController,
                  padding:
                      const EdgeInsets.symmetric(horizontal: 20, vertical: 12),
                  itemCount: messages.length,
                  itemBuilder: (context, index) {
                    final message = messages[index];
                    final isLast = index == messages.length - 1;
                    return MessageBubble(
                      message: message,
                      isStreaming: _isStreaming &&
                          isLast &&
                          message.role == ChatRole.assistant,
                      onCopy: () {
                        ScaffoldMessenger.of(context).showSnackBar(
                          const SnackBar(
                            content: Text('Copied to clipboard'),
                            duration: Duration(seconds: 1),
                          ),
                        );
                      },
                    );
                  },
                ),
        ),
        _buildComposer(),
      ],
    );
  }

  Widget _buildEmptyState() {
    return SingleChildScrollView(
      padding: const EdgeInsets.all(24),
      child: Column(
        mainAxisAlignment: MainAxisAlignment.center,
        children: [
          const SizedBox(height: 48),
          Container(
            width: 56,
            height: 56,
            decoration: BoxDecoration(
              color: const Color(0xFFD97757),
              borderRadius: BorderRadius.circular(16),
            ),
            child: const Icon(Icons.auto_awesome, size: 28, color: Colors.white),
          ),
          const SizedBox(height: 20),
          const Text(
            'How can I help you today?',
            style: TextStyle(fontSize: 26, fontWeight: FontWeight.w600),
            textAlign: TextAlign.center,
          ),
          const SizedBox(height: 8),
          const Text(
            'Ask Dakos Code anything — powered by MiniCPM-3-4B.',
            style: TextStyle(fontSize: 15, color: Color(0xFF6B6966)),
            textAlign: TextAlign.center,
          ),
          const SizedBox(height: 28),
          Wrap(
            spacing: 10,
            runSpacing: 10,
            alignment: WrapAlignment.center,
            children: _suggestions
                .map(
                  (s) => ActionChip(
                    label: Text(s),
                    onPressed: () => _send(s),
                  ),
                )
                .toList(),
          ),
        ],
      ),
    );
  }

  Widget _buildComposer() {
    return Container(
      padding: const EdgeInsets.fromLTRB(16, 8, 16, 16),
      child: Column(
        children: [
          Container(
            decoration: BoxDecoration(
              color: Colors.white,
              border: Border.all(color: const Color(0xFFD9D4C7)),
              borderRadius: BorderRadius.circular(24),
              boxShadow: [
                BoxShadow(
                  color: Colors.black.withOpacity(0.05),
                  blurRadius: 12,
                  offset: const Offset(0, 4),
                ),
              ],
            ),
            padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 6),
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.end,
              children: [
                Expanded(
                  child: TextField(
                    controller: _inputController,
                    maxLines: 6,
                    minLines: 1,
                    textInputAction: TextInputAction.send,
                    onSubmitted: (_) => _send(),
                    decoration: const InputDecoration(
                      hintText: 'How can I help you today?',
                      border: InputBorder.none,
                      contentPadding:
                          EdgeInsets.symmetric(horizontal: 12, vertical: 10),
                    ),
                  ),
                ),
                const SizedBox(width: 4),
                _isStreaming
                    ? IconButton(
                        tooltip: 'Stop',
                        icon: const Icon(Icons.stop),
                        style: IconButton.styleFrom(
                          backgroundColor: const Color(0xFF1F1E1D),
                          foregroundColor: Colors.white,
                        ),
                        onPressed: _stopStreaming,
                      )
                    : IconButton(
                        tooltip: 'Send',
                        icon: const Icon(Icons.arrow_upward),
                        style: IconButton.styleFrom(
                          backgroundColor: const Color(0xFFD97757),
                          foregroundColor: Colors.white,
                        ),
                        onPressed: () => _send(),
                      ),
              ],
            ),
          ),
          const SizedBox(height: 8),
          Text(
            'MiniCPM-3-4B can make mistakes. Check important info. · Server: $_apiUrl',
            style: const TextStyle(fontSize: 11, color: Color(0xFF6B6966)),
            textAlign: TextAlign.center,
          ),
        ],
      ),
    );
  }
}

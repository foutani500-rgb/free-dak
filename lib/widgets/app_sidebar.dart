import 'package:flutter/material.dart';

import '../models/chat.dart';

/// Claude-style left sidebar: logo, "New chat" button, the list of
/// previous chats (with rename / delete), and a footer with the model
/// name and a Settings entry (API base URL).
class AppSidebar extends StatelessWidget {
  const AppSidebar({
    super.key,
    required this.sessions,
    required this.currentSessionId,
    required this.onNewChat,
    required this.onSelect,
    required this.onRename,
    required this.onDelete,
    required this.onOpenSettings,
    required this.modelLoaded,
  });

  final List<ChatSession> sessions;
  final String? currentSessionId;
  final VoidCallback onNewChat;
  final void Function(ChatSession session) onSelect;
  final void Function(ChatSession session, String newTitle) onRename;
  final void Function(ChatSession session) onDelete;
  final VoidCallback onOpenSettings;
  final bool? modelLoaded; // null = unknown / not checked yet

  static const _accentColor = Color(0xFFD97757);
  static const _textColor = Color(0xFF1F1E1D);
  static const _mutedColor = Color(0xFF6B6966);

  Future<void> _showRenameDialog(
      BuildContext context, ChatSession session) async {
    final controller = TextEditingController(text: session.title);
    final newTitle = await showDialog<String>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Rename chat'),
        content: TextField(
          controller: controller,
          autofocus: true,
          decoration: const InputDecoration(hintText: 'Chat title'),
          onSubmitted: (value) => Navigator.of(ctx).pop(value.trim()),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(ctx).pop(),
            child: const Text('Cancel'),
          ),
          TextButton(
            onPressed: () => Navigator.of(ctx).pop(controller.text.trim()),
            child: const Text('Save'),
          ),
        ],
      ),
    );
    if (newTitle != null && newTitle.isNotEmpty) {
      onRename(session, newTitle);
    }
  }

  Future<void> _showDeleteDialog(
      BuildContext context, ChatSession session) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Delete chat?'),
        content: Text('This will delete "${session.title}". This cannot be undone.'),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(ctx).pop(false),
            child: const Text('Cancel'),
          ),
          TextButton(
            onPressed: () => Navigator.of(ctx).pop(true),
            child: const Text('Delete', style: TextStyle(color: Colors.red)),
          ),
        ],
      ),
    );
    if (confirmed == true) onDelete(session);
  }

  @override
  Widget build(BuildContext context) {
    return Container(
      color: const Color(0xFFF0EEE6),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          // Logo.
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 20, 16, 8),
            child: Row(
              children: [
                Container(
                  width: 32,
                  height: 32,
                  decoration: BoxDecoration(
                    color: _accentColor,
                    borderRadius: BorderRadius.circular(9),
                  ),
                  child: const Icon(Icons.auto_awesome, size: 18, color: Colors.white),
                ),
                const SizedBox(width: 10),
                const Text(
                  'Dakos Code',
                  style: TextStyle(
                    fontSize: 18,
                    fontWeight: FontWeight.bold,
                    color: _textColor,
                  ),
                ),
              ],
            ),
          ),
          // New chat.
          Padding(
            padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
            child: OutlinedButton.icon(
              onPressed: onNewChat,
              icon: const Icon(Icons.add, size: 18),
              label: const Text('New chat'),
              style: OutlinedButton.styleFrom(
                foregroundColor: _textColor,
                side: const BorderSide(color: Color(0xFFD9D4C7)),
                padding: const EdgeInsets.symmetric(vertical: 12),
                shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(24),
                ),
              ),
            ),
          ),
          const Padding(
            padding: EdgeInsets.fromLTRB(16, 12, 16, 4),
            child: Text(
              'Recents',
              style: TextStyle(
                fontSize: 12,
                fontWeight: FontWeight.w600,
                color: _mutedColor,
              ),
            ),
          ),
          // Chat list.
          Expanded(
            child: sessions.isEmpty
                ? const Padding(
                    padding: EdgeInsets.all(16),
                    child: Text(
                      'No chats yet. Start a new chat to talk to MiniCPM-3-4B.',
                      style: TextStyle(color: _mutedColor, fontSize: 13),
                    ),
                  )
                : ListView.builder(
                    itemCount: sessions.length,
                    itemBuilder: (context, index) {
                      final session = sessions[index];
                      final selected = session.id == currentSessionId;
                      return ListTile(
                        dense: true,
                        selected: selected,
                        selectedTileColor: const Color(0xFFE6E2D6),
                        shape: RoundedRectangleBorder(
                          borderRadius: BorderRadius.circular(8),
                        ),
                        contentPadding:
                            const EdgeInsets.symmetric(horizontal: 12),
                        title: Text(
                          session.title,
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: const TextStyle(fontSize: 14, color: _textColor),
                        ),
                        onTap: () => onSelect(session),
                        trailing: PopupMenuButton<String>(
                          icon: const Icon(Icons.more_horiz,
                              size: 18, color: _mutedColor),
                          onSelected: (value) {
                            if (value == 'rename') {
                              _showRenameDialog(context, session);
                            } else if (value == 'delete') {
                              _showDeleteDialog(context, session);
                            }
                          },
                          itemBuilder: (ctx) => const [
                            PopupMenuItem(
                              value: 'rename',
                              child: Text('Rename'),
                            ),
                            PopupMenuItem(
                              value: 'delete',
                              child: Text('Delete'),
                            ),
                          ],
                        ),
                      );
                    },
                  ),
          ),
          const Divider(height: 1, color: Color(0xFFD9D4C7)),
          // Footer: model status + settings.
          Padding(
            padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 6),
            child: Column(
              children: [
                ListTile(
                  dense: true,
                  leading: Icon(
                    Icons.circle,
                    size: 10,
                    color: modelLoaded == null
                        ? Colors.grey
                        : modelLoaded!
                            ? Colors.green
                            : Colors.orange,
                  ),
                  title: const Text(
                    'MiniCPM-3-4B',
                    style: TextStyle(fontSize: 13, color: _textColor),
                  ),
                  subtitle: Text(
                    modelLoaded == null
                        ? 'Server status unknown'
                        : modelLoaded!
                            ? 'Model ready'
                            : 'Model not loaded',
                    style: const TextStyle(fontSize: 11, color: _mutedColor),
                  ),
                ),
                ListTile(
                  dense: true,
                  leading:
                      const Icon(Icons.settings, size: 18, color: _mutedColor),
                  title: const Text('Settings',
                      style: TextStyle(fontSize: 13, color: _textColor)),
                  onTap: onOpenSettings,
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

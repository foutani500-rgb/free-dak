// Data models for Dakos Code chats.
//
// A ChatSession is one conversation (like one Claude chat).
// A ChatMessage is a single user / assistant / system turn.
// Both serialise to JSON so sessions can be saved locally with
// SharedPreferences (see ChatStorage).

enum ChatRole { user, assistant, system }

extension ChatRoleJson on ChatRole {
  String get name => toString().split('.').last;

  static ChatRole fromName(String name) => ChatRole.values.firstWhere(
        (r) => r.name == name,
        orElse: () => ChatRole.user,
      );
}

class ChatMessage {
  ChatMessage({
    required this.role,
    required this.content,
    DateTime? createdAt,
  }) : createdAt = createdAt ?? DateTime.now();

  final ChatRole role;
  String content;
  final DateTime createdAt;

  Map<String, dynamic> toJson() => {
        'role': role.name,
        'content': content,
        'createdAt': createdAt.toIso8601String(),
      };

  factory ChatMessage.fromJson(Map<String, dynamic> json) => ChatMessage(
        role: ChatRoleJson.fromName(json['role'] as String? ?? 'user'),
        content: json['content'] as String? ?? '',
        createdAt: DateTime.tryParse(json['createdAt'] as String? ?? ''),
      );

  /// The shape the backend API expects: {"role": ..., "content": ...}.
  Map<String, String> toApiJson() => {'role': role.name, 'content': content};
}

class ChatSession {
  ChatSession({
    required this.id,
    required this.title,
    List<ChatMessage>? messages,
    DateTime? createdAt,
    DateTime? updatedAt,
  })  : messages = messages ?? [],
        createdAt = createdAt ?? DateTime.now(),
        updatedAt = updatedAt ?? DateTime.now();

  final String id;
  String title;
  final List<ChatMessage> messages;
  final DateTime createdAt;
  DateTime updatedAt;

  Map<String, dynamic> toJson() => {
        'id': id,
        'title': title,
        'messages': messages.map((m) => m.toJson()).toList(),
        'createdAt': createdAt.toIso8601String(),
        'updatedAt': updatedAt.toIso8601String(),
      };

  factory ChatSession.fromJson(Map<String, dynamic> json) => ChatSession(
        id: json['id'] as String? ?? '',
        title: json['title'] as String? ?? 'New chat',
        messages: (json['messages'] as List<dynamic>? ?? [])
            .map((e) => ChatMessage.fromJson(e as Map<String, dynamic>))
            .toList(),
        createdAt: DateTime.tryParse(json['createdAt'] as String? ?? ''),
        updatedAt: DateTime.tryParse(json['updatedAt'] as String? ?? ''),
      );

  /// Auto-title from the first user message, Claude-style.
  void autoTitleFrom(String firstUserText) {
    final clean = firstUserText.replaceAll(RegExp(r'\s+'), ' ').trim();
    if (clean.isEmpty) return;
    title = clean.length <= 42 ? clean : '${clean.substring(0, 42).trim()}…';
  }
}

/// Returns true when [text] starts with (mostly) Arabic script,
/// so the bubble can be laid out right-to-left.
bool isMostlyArabic(String text) {
  var arabic = 0;
  var latin = 0;
  for (final unit in text.codeUnits) {
    if (unit >= 0x0600 && unit <= 0x06FF || unit >= 0x0750 && unit <= 0x077F) {
      arabic++;
    } else if (unit >= 0x41 && unit <= 0x5A || unit >= 0x61 && unit <= 0x7A) {
      latin++;
    }
    if (arabic + latin > 60) break;
  }
  return arabic > latin;
}

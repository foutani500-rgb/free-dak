import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_markdown/flutter_markdown.dart';

import '../models/chat.dart';
import 'code_block.dart';

/// Claude-like message rendering.
///
/// * User messages: a soft beige bubble, right-aligned (left in RTL).
/// * Assistant messages: no bubble — plain Markdown on the page
///   background, with a small Dakos Code avatar and a Copy button below.
/// * While [isStreaming], a blinking cursor is appended to the text.
class MessageBubble extends StatelessWidget {
  const MessageBubble({
    super.key,
    required this.message,
    this.isStreaming = false,
    this.onCopy,
  });

  final ChatMessage message;
  final bool isStreaming;
  final VoidCallback? onCopy;

  static const _textColor = Color(0xFF1F1E1D);
  static const _mutedColor = Color(0xFF6B6966);
  static const _accentColor = Color(0xFFD97757);
  static const _userBubbleColor = Color(0xFFF0EEE6);

  MarkdownStyleSheet _styleSheet(BuildContext context) {
    final base = Theme.of(context).textTheme.bodyMedium;
    return MarkdownStyleSheet(
      p: base?.copyWith(fontSize: 16, height: 1.6, color: _textColor) ??
          const TextStyle(fontSize: 16, height: 1.6, color: _textColor),
      h1: const TextStyle(fontSize: 24, fontWeight: FontWeight.bold, color: _textColor),
      h2: const TextStyle(fontSize: 20, fontWeight: FontWeight.bold, color: _textColor),
      h3: const TextStyle(fontSize: 17, fontWeight: FontWeight.bold, color: _textColor),
      code: const TextStyle(
        fontSize: 14,
        color: Color(0xFFC0392B),
        backgroundColor: Color(0xFFF0EEE6),
      ),
      codeblockDecoration: BoxDecoration(
        color: const Color(0xFF1E1E1E),
        borderRadius: BorderRadius.circular(10),
      ),
      blockquote: const TextStyle(color: _mutedColor),
      blockquoteDecoration: const BoxDecoration(
        border: Border(left: BorderSide(color: Color(0xFFD9D4C7), width: 3)),
      ),
      a: const TextStyle(color: _accentColor),
      listBullet: const TextStyle(color: _textColor, fontSize: 16),
    );
  }

  @override
  Widget build(BuildContext context) {
    final rtl = isMostlyArabic(message.content);
    if (message.role == ChatRole.user) {
      return _UserBubble(message: message, rtl: rtl);
    }
    return _AssistantMessage(
      message: message,
      rtl: rtl,
      isStreaming: isStreaming,
      styleSheet: _styleSheet(context),
      onCopy: onCopy,
    );
  }
}

class _UserBubble extends StatelessWidget {
  const _UserBubble({required this.message, required this.rtl});

  final ChatMessage message;
  final bool rtl;

  @override
  Widget build(BuildContext context) {
    return Align(
      alignment: rtl ? Alignment.centerLeft : Alignment.centerRight,
      child: Container(
        constraints: BoxConstraints(
          maxWidth: MediaQuery.of(context).size.width * 0.8,
        ),
        margin: const EdgeInsets.symmetric(vertical: 6),
        padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
        decoration: BoxDecoration(
          color: MessageBubble._userBubbleColor,
          borderRadius: BorderRadius.circular(20),
        ),
        child: Directionality(
          textDirection: rtl ? TextDirection.rtl : TextDirection.ltr,
          child: SelectableText(
            message.content,
            style: const TextStyle(
              fontSize: 16,
              height: 1.5,
              color: MessageBubble._textColor,
            ),
          ),
        ),
      ),
    );
  }
}

class _AssistantMessage extends StatelessWidget {
  const _AssistantMessage({
    required this.message,
    required this.rtl,
    required this.isStreaming,
    required this.styleSheet,
    required this.onCopy,
  });

  final ChatMessage message;
  final bool rtl;
  final bool isStreaming;
  final MarkdownStyleSheet styleSheet;
  final VoidCallback? onCopy;

  @override
  Widget build(BuildContext context) {
    final displayText =
        isStreaming ? '${message.content}▍' : message.content;
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 10),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Container(
            width: 28,
            height: 28,
            decoration: BoxDecoration(
              color: MessageBubble._accentColor,
              borderRadius: BorderRadius.circular(8),
            ),
            child: const Icon(Icons.auto_awesome, size: 16, color: Colors.white),
          ),
          const SizedBox(width: 10),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Directionality(
                  textDirection: rtl ? TextDirection.rtl : TextDirection.ltr,
                  child: MarkdownBody(
                    data: displayText,
                    styleSheet: styleSheet,
                    builders: {'pre': CodeBlockBuilder()},
                    selectable: true,
                  ),
                ),
                if (!isStreaming && message.content.isNotEmpty)
                  Row(
                    children: [
                      IconButton(
                        tooltip: 'Copy',
                        icon: const Icon(Icons.copy, size: 16),
                        color: MessageBubble._mutedColor,
                        onPressed: () async {
                          await Clipboard.setData(
                            ClipboardData(text: message.content),
                          );
                          onCopy?.call();
                        },
                      ),
                    ],
                  ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

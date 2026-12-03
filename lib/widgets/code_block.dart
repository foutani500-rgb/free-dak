import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_highlight/flutter_highlight.dart';
import 'package:flutter_highlight/themes/atom-one-dark.dart';
import 'package:flutter_markdown/flutter_markdown.dart';
import 'package:markdown/markdown.dart' as md;

/// Renders fenced code blocks (```dart ... ```) as a dark card with a
/// header row showing the language and a Copy button — Claude-style.
class CodeBlockBuilder extends MarkdownElementBuilder {
  @override
  Widget? visitElementAfter(md.Element element, TextStyle? preferredStyle) {
    var language = '';
    var code = element.textContent;
    final children = element.children ?? const <md.Node>[];
    for (final child in children) {
      if (child is md.Element && child.tag == 'code') {
        code = child.textContent;
        final cls = child.attributes['class'] ?? '';
        if (cls.startsWith('language-')) {
          language = cls.substring('language-'.length);
        }
      }
    }
    return CodeBlockView(code: code, language: language);
  }
}

/// Languages the syntax highlighter knows. Anything else is rendered
/// as plain text so an unknown language never crashes the message.
const _knownLanguages = {
  'dart', 'python', 'javascript', 'js', 'typescript', 'ts', 'java',
  'kotlin', 'swift', 'go', 'rust', 'c', 'cpp', 'csharp', 'cs', 'php',
  'ruby', 'bash', 'shell', 'sh', 'json', 'yaml', 'yml', 'xml', 'html',
  'css', 'sql', 'lua', 'plaintext', 'text',
};

class CodeBlockView extends StatefulWidget {
  const CodeBlockView({super.key, required this.code, required this.language});

  final String code;
  final String language;

  @override
  State<CodeBlockView> createState() => _CodeBlockViewState();
}

class _CodeBlockViewState extends State<CodeBlockView> {
  bool _copied = false;

  @override
  Widget build(BuildContext context) {
    final language =
        _knownLanguages.contains(widget.language) ? widget.language : 'plaintext';
    final label = widget.language.isEmpty ? 'code' : widget.language;
    return Container(
      margin: const EdgeInsets.symmetric(vertical: 8),
      decoration: BoxDecoration(
        color: const Color(0xFF1E1E1E),
        borderRadius: BorderRadius.circular(10),
      ),
      clipBehavior: Clip.antiAlias,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Container(
            color: const Color(0xFF2D2D2D),
            padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
            child: Row(
              children: [
                Text(
                  label,
                  style: const TextStyle(
                    color: Color(0xFFB0B0B0),
                    fontSize: 12,
                    fontWeight: FontWeight.w600,
                  ),
                ),
                const Spacer(),
                InkWell(
                  onTap: () async {
                    await Clipboard.setData(ClipboardData(text: widget.code));
                    if (!mounted) return;
                    setState(() => _copied = true);
                    Future.delayed(const Duration(seconds: 2), () {
                      if (mounted) setState(() => _copied = false);
                    });
                  },
                  borderRadius: BorderRadius.circular(6),
                  child: Padding(
                    padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 4),
                    child: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Icon(
                          _copied ? Icons.check : Icons.copy,
                          size: 14,
                          color: _copied ? const Color(0xFF7BC47F) : const Color(0xFFB0B0B0),
                        ),
                        const SizedBox(width: 4),
                        Text(
                          _copied ? 'Copied' : 'Copy',
                          style: const TextStyle(color: Color(0xFFB0B0B0), fontSize: 12),
                        ),
                      ],
                    ),
                  ),
                ),
              ],
            ),
          ),
          SingleChildScrollView(
            scrollDirection: Axis.horizontal,
            padding: const EdgeInsets.all(12),
            child: HighlightView(
              widget.code,
              language: language,
              theme: atomOneDarkTheme,
              padding: EdgeInsets.zero,
              textStyle: const TextStyle(fontSize: 13, height: 1.5),
            ),
          ),
        ],
      ),
    );
  }
}

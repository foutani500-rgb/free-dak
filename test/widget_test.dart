// Unit tests for the Dakos Code chat models (no backend needed).
import 'package:dakos_code/models/chat.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('ChatMessage survives a JSON round-trip', () {
    final original = ChatMessage(
      role: ChatRole.user,
      content: 'Write a Python function',
    );
    final restored = ChatMessage.fromJson(original.toJson());
    expect(restored.role, ChatRole.user);
    expect(restored.content, 'Write a Python function');
    expect(restored.toApiJson(), {'role': 'user', 'content': 'Write a Python function'});
  });

  test('ChatSession auto-titles from the first user message', () {
    final session = ChatSession(id: '1', title: 'New chat');
    session.autoTitleFrom('Explain quantum computing in simple terms please');
    expect(session.title, 'Explain quantum computing in simple terms…');
  });

  test('ChatSession survives a JSON round-trip', () {
    final session = ChatSession(id: 'abc', title: 'Test chat');
    session.messages.add(
      ChatMessage(role: ChatRole.user, content: 'Hello'),
    );
    session.messages.add(
      ChatMessage(role: ChatRole.assistant, content: 'Hi there!'),
    );
    final restored = ChatSession.fromJson(session.toJson());
    expect(restored.id, 'abc');
    expect(restored.messages.length, 2);
    expect(restored.messages[1].role, ChatRole.assistant);
  });

  test('Arabic detection works for RTL layout', () {
    expect(isMostlyArabic('مرحبا كيف حالك'), isTrue);
    expect(isMostlyArabic('Hello, how are you?'), isFalse);
  });
}

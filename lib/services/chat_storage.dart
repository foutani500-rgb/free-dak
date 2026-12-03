import 'dart:convert';

import 'package:shared_preferences/shared_preferences.dart';

import '../models/chat.dart';

/// Local persistence for Dakos Code.
///
/// Everything is stored on the device with SharedPreferences:
///  * all chat sessions (JSON list) under [_sessionsKey]
///  * the backend API base URL under [_apiUrlKey]
///
/// No account, no cloud sync — like Claude's local history, but on-device.
class ChatStorage {
  static const _sessionsKey = 'dakos_code_sessions_v1';
  static const _apiUrlKey = 'dakos_code_api_url';

  /// Default backend: Kaggle GPU (temporary trycloudflare URL, refresh daily).
  static const defaultApiUrl =
      'https://competing-hanging-expression-important.trycloudflare.com';

  Future<List<ChatSession>> loadSessions() async {
    final prefs = await SharedPreferences.getInstance();
    final raw = prefs.getString(_sessionsKey);
    if (raw == null || raw.isEmpty) return [];
    try {
      final decoded = jsonDecode(raw) as List<dynamic>;
      final sessions = decoded
          .map((e) => ChatSession.fromJson(e as Map<String, dynamic>))
          .where((s) => s.id.isNotEmpty)
          .toList();
      sessions.sort((a, b) => b.updatedAt.compareTo(a.updatedAt));
      return sessions;
    } catch (_) {
      return [];
    }
  }

  Future<void> saveSessions(List<ChatSession> sessions) async {
    final prefs = await SharedPreferences.getInstance();
    final raw = jsonEncode(sessions.map((s) => s.toJson()).toList());
    await prefs.setString(_sessionsKey, raw);
  }

  Future<String> loadApiUrl() async {
    final prefs = await SharedPreferences.getInstance();
    final url = prefs.getString(_apiUrlKey);
    return (url == null || url.trim().isEmpty) ? defaultApiUrl : url.trim();
  }

  Future<void> saveApiUrl(String url) async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_apiUrlKey, url.trim());
  }
}

import 'dart:async';
import 'dart:convert';

import 'package:http/http.dart' as http;

import '../models/chat.dart';

/// HTTP client for the Dakos Code backend (backend/server.py).
///
/// The base URL is configurable in Settings and defaults to
/// http://10.0.2.2:8000 — the Android emulator's alias for the host
/// machine's localhost. On a real phone on the same Wi-Fi, use the
/// computer's LAN IP instead, e.g. http://192.168.1.5:8000.
class ApiService {
  ApiService({required this.baseUrl, http.Client? client})
      : _client = client ?? http.Client();

  final String baseUrl;
  final http.Client _client;

  // Browser-like User-Agent: Cloudflare's tunnel edge blocks the default
  // Dart/Flutter HTTP client (it looks like a bot), while Chrome on the
  // same phone reaches /health fine. Sending a Chrome UA makes the app's
  // requests look like the browser's.
  static const _userAgent =
      'Mozilla/5.0 (Linux; Android 13; CPH2211) AppleWebKit/537.36 '
      '(KHTML, like Gecko) Chrome/120.0.0.0 Mobile Safari/537.36';

  String get _base {
    var url = baseUrl.trim().replaceAll(RegExp(r'/+$'), '');
    // If the user pasted the host without a scheme (e.g. from the app's
    // "Server:" footer), Uri.parse would treat it as a relative path and
    // fail with "No host specified". Default to https:// in that case.
    if (!url.contains('://')) url = 'https://$url';
    return url;
  }

  /// GET /health — true when the server is up and the model is loaded.
  Future<({bool reachable, bool modelLoaded, String? detail})> checkHealth() async {
    try {
      final res = await _client
          .get(
            Uri.parse('$_base/health'),
            headers: {'User-Agent': _userAgent},
          )
          .timeout(const Duration(seconds: 10));
      if (res.statusCode != 200) {
        return (reachable: true, modelLoaded: false, detail: 'HTTP ${res.statusCode}');
      }
      final body = jsonDecode(res.body) as Map<String, dynamic>;
      return (
        reachable: true,
        modelLoaded: body['model_loaded'] == true,
        detail: body['detail'] as String?,
      );
    } catch (e) {
      return (reachable: false, modelLoaded: false, detail: e.toString());
    }
  }

  /// POST /chat without streaming. Returns the full reply text.
  Future<String> sendChat(
    List<ChatMessage> history, {
    int maxTokens = 1024,
    double temperature = 0.7,
  }) async {
    final res = await _client
        .post(
          Uri.parse('$_base/chat'),
          headers: {
            'Content-Type': 'application/json',
            'User-Agent': _userAgent,
          },
          body: jsonEncode({
            'messages': history.map((m) => m.toApiJson()).toList(),
            'max_tokens': maxTokens,
            'temperature': temperature,
            'stream': false,
          }),
        )
        .timeout(const Duration(minutes: 5));
    if (res.statusCode != 200) {
      throw ApiException(_errorDetail(res));
    }
    final body = jsonDecode(res.body) as Map<String, dynamic>;
    return body['reply'] as String? ?? '';
  }

  /// POST /chat with stream=true. Yields response tokens as they arrive
  /// (Server-Sent Events: `data: {"token": "..."}`), then closes.
  /// Throws [ApiException] when the server answers with an error.
  Stream<String> streamChat(
    List<ChatMessage> history, {
    int maxTokens = 1024,
    double temperature = 0.7,
  }) async* {
    final request = http.Request('POST', Uri.parse('$_base/chat'))
      ..headers['Content-Type'] = 'application/json'
      ..headers['User-Agent'] = _userAgent
      ..body = jsonEncode({
        'messages': history.map((m) => m.toApiJson()).toList(),
        'max_tokens': maxTokens,
        'temperature': temperature,
        'stream': true,
      });
    final streamed = await _client.send(request).timeout(const Duration(seconds: 30));
    if (streamed.statusCode != 200) {
      final body = await streamed.stream.bytesToString();
      throw ApiException(_errorDetailText(streamed.statusCode, body));
    }
    await for (final line in streamed.stream
        .transform(utf8.decoder)
        .transform(const LineSplitter())) {
      final trimmed = line.trim();
      if (!trimmed.startsWith('data:')) continue;
      final data = trimmed.substring(5).trim();
      if (data == '[DONE]') break;
      if (data.isEmpty) continue;
      final decoded = jsonDecode(data) as Map<String, dynamic>;
      final token = decoded['token'] as String?;
      if (token != null && token.isNotEmpty) yield token;
    }
  }

  String _errorDetail(http.Response res) =>
      _errorDetailText(res.statusCode, res.body);

  String _errorDetailText(int status, String body) {
    try {
      final decoded = jsonDecode(body) as Map<String, dynamic>;
      final detail = decoded['detail'];
      if (detail is String && detail.isNotEmpty) {
        return 'Server error ($status): $detail';
      }
    } catch (_) {
      // Body is not JSON — fall through to the generic message.
    }
    if (body.trim().isNotEmpty && body.length < 300) return 'Server error ($status): $body';
    return 'Server error: HTTP $status';
  }
}

class ApiException implements Exception {
  ApiException(this.message);
  final String message;

  @override
  String toString() => message;
}

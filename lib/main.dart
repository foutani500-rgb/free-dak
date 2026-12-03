import 'package:flutter/material.dart';

import 'screens/chat_screen.dart';

void main() {
  runApp(const DakosCodeApp());
}

/// Dakos Code — a Claude-like chat app powered by MiniCPM-3-4B.
///
/// Warm off-white theme like Claude, terracotta accent (#D97757),
/// English UI. Arabic text in messages is rendered right-to-left
/// automatically (see isMostlyArabic in models/chat.dart).
class DakosCodeApp extends StatelessWidget {
  const DakosCodeApp({super.key});

  static const _background = Color(0xFFFAF9F5);
  static const _textColor = Color(0xFF1F1E1D);
  static const _accentColor = Color(0xFFD97757);

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'Dakos Code',
      debugShowCheckedModeBanner: false,
      theme: ThemeData(
        colorScheme: ColorScheme.fromSeed(
          seedColor: _accentColor,
          surface: _background,
        ),
        scaffoldBackgroundColor: _background,
        appBarTheme: const AppBarTheme(
          backgroundColor: _background,
          foregroundColor: _textColor,
          elevation: 0,
          centerTitle: false,
        ),
        textTheme: Theme.of(context).textTheme.apply(
              bodyColor: _textColor,
              displayColor: _textColor,
            ),
        useMaterial3: true,
      ),
      home: const ChatScreen(),
    );
  }
}

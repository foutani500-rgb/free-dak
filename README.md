# Dakos Code — Native Android App

Native Kotlin Android client for the MiniCPM-3-4B backend running on Kaggle.
This replaces the Flutter app.

## Why native?

The Flutter/Dart HTTP client is blocked by Cloudflare's bot protection
(its TLS fingerprint looks like a bot), while Chrome on the same phone
reaches the backend fine. This app uses **OkHttp** — the standard native
Android HTTP client — which Cloudflare does not block, plus a Chrome
User-Agent on every request.

## Features

- Claude-style chat UI: warm theme (#FAF9F5), terracotta accent (#D97757)
- Streaming replies (SSE) with Markdown rendering (Markwon)
- Code blocks with a copy button on every message
- Conversation history in the navigation drawer (open / rename / delete)
- Settings dialog: backend API URL + Test connection
- Local storage only (SharedPreferences) — no account, no cloud sync
- System prompt: "You are Dakos Code, a helpful AI assistant powered by
  MiniCPM-3-4B. Answer clearly and concisely. When the user asks for code,
  provide clean, well-commented code."

## Build

```bash
./gradlew assembleRelease
# APK: app/build/outputs/apk/release/app-release.apk
```

GitHub Actions (`.github/workflows/build-apk.yml`) builds the release APK
on every push to `main` and uploads it as the `dakos-code-release-apk`
artifact. Requires JDK 17 (set up by the workflow).

## Configuration

- Package: `com.dakos.code` (installs over the old Flutter app)
- minSdk 24, targetSdk 34, versionCode 2
- Default backend URL: the current Kaggle trycloudflare URL (temporary —
  change it in Settings whenever Kaggle gives a new one).

## Project layout

```
app/src/main/
  AndroidManifest.xml
  java/com/dakos/code/
    MainActivity.kt      # chat UI, drawer, settings, history
    ApiService.kt        # OkHttp client: /health, /chat, streaming
    ChatStorage.kt       # SharedPreferences persistence
    models/Chat.kt       # ChatMessage / ChatSession + JSON
    ui/ChatAdapter.kt    # message list + Markdown
    ui/SessionAdapter.kt # history list
  res/
    layout/  activity_main, item_message, item_session, dialog_settings
    values/  strings, colors, themes
    values-night/  colors, themes
    drawable/  icons + bubble backgrounds
    mipmap-*/  launcher icon
```

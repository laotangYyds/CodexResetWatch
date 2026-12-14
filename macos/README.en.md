# Reset Watch for macOS

Native AppKit and SwiftUI app for Apple Silicon and Intel. Requires macOS 12 or later.

## Install

Download the macOS universal ZIP from GitHub Releases. Extract it, move Reset Watch.app to Applications and open it. Allow notifications when prompted.

Hover over the desktop widget to expand alerts. Drag it to the right or bottom edge to tuck it away. Right-click the widget or use the menu bar to select themes, language, time zone or edge docking.

This build is ad-hoc signed, without Apple Developer ID signing or notarization. If macOS blocks the first launch, verify the repository and published SHA-256, then use the system's Privacy & Security controls to approve this app. There is no need to disable system security.

## Build and data

With Xcode Command Line Tools installed, run bash macos/build.sh from the repository root. Output appears under .work/macos. The script builds arm64 and x86_64, combines them into a universal app and runs fixture tests.

Data is stored under ~/Library/Application Support/ResetWatch and preferences use macOS UserDefaults. The app supports three layouts, live Chinese/English switching, fixed UTC offsets, persistent unread alerts, offline cache and a 26-week event calendar.

Data: codex-reset.com. The app does not access OpenAI account credentials or personal Codex quota.

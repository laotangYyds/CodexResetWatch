#!/bin/bash
# 构建 Intel 与 Apple Silicon 通用应用。@author GloryScience
set -euo pipefail
cd "$(dirname "$0")/.."
output=".work/macos"
mkdir -p "$output/Reset Watch.app/Contents/MacOS" "$output/Reset Watch.app/Contents/Resources"
sdk="$(xcrun --sdk macosx --show-sdk-path)"
for architecture in arm64 x86_64; do
  xcrun swiftc -O -swift-version 5 -sdk "$sdk" -target "$architecture-apple-macos12.0" macos/Data.swift macos/UI.swift macos/main.swift -o "$output/ResetWatch-$architecture"
done
lipo -create "$output/ResetWatch-arm64" "$output/ResetWatch-x86_64" -output "$output/Reset Watch.app/Contents/MacOS/ResetWatch"
cp macos/Info.plist "$output/Reset Watch.app/Contents/Info.plist"
cp assets/logo.png "$output/Reset Watch.app/Contents/Resources/logo.png"
xcrun swift macos/Icon.swift "$output"
iconutil -c icns "$output/ResetWatch.iconset" -o "$output/Reset Watch.app/Contents/Resources/AppIcon.icns"
codesign --force --deep --sign - "$output/Reset Watch.app"
"$output/Reset Watch.app/Contents/MacOS/ResetWatch" --self-test tests/fixtures
ditto -c -k --sequesterRsrc --keepParent "$output/Reset Watch.app" "$output/ResetWatch-1.2.0-macos-universal.zip"
zip -j "$output/ResetWatch-1.2.0-macos-universal.zip" LICENSE macos/README.en.md
shasum -a 256 "$output/ResetWatch-1.2.0-macos-universal.zip" > "$output/SHA256SUMS-macOS.txt"
lipo -archs "$output/Reset Watch.app/Contents/MacOS/ResetWatch"
codesign --verify --deep --strict "$output/Reset Watch.app"

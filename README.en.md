# Reset Watch

A lightweight Windows and macOS desktop widget for Codex reset announcements. Hover to expand, move away to collapse, and get notified when a new reset is announced.

[Download for Windows](https://github.com/laotangYyds/CodexResetWatch/releases/latest) · [简体中文](README.md) · [User guide](docs/USER_GUIDE.en.md)

![Reset Watch](assets/preview.png)

## Get started

| Platform | Download |
| --- | --- |
| Windows 10 / 11 | [Windows portable](https://github.com/laotangYyds/CodexResetWatch/releases/download/v1.2.1/ResetWatch-1.2.1-windows-portable.zip) |
| macOS 12+, Intel / Apple Silicon | [Mac universal](https://github.com/laotangYyds/CodexResetWatch/releases/download/v1.2.2/ResetWatch-1.2.2-macos-universal.zip) · [Installation](macos/README.en.md) |

Download the Windows portable ZIP from Releases, extract it to a writable folder and run ResetWatch.exe. Requires Windows 10/11 and .NET Framework 4.8. Keep the data folder when upgrading.

No OpenAI account login is required. The first check establishes a baseline. Subsequent new announcements and confirmations trigger notifications.

Drag the widget to the right or bottom edge to tuck it away, or choose an edge under Settings → Widget appearance. Hover to restore it. Toolbar icons include hover labels, and the refresh icon spins during network requests.

## Features

- Hover-to-expand desktop widget with dragging and always-on-top support.
- Three themes with different layouts, Light, Night and Mint.
- Live English/Chinese switching and configurable fixed UTC offsets.
- Unread alerts, original post links and a 26-week event calendar.
- Offline caching and recovery when some endpoints are unavailable.
- Crisp icons, a minimal status bar and detailed source tooltips.

## Build

Run powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 -Stage -Test in Windows PowerShell.

The executable is written to .work/stage/ResetWatch.exe. The project uses the Windows .NET Framework compiler with no npm or extra NuGet dependencies. Tests use checked-in public-data fixtures.

## Themes

| Light | Night | Mint |
| --- | --- | --- |
| ![Light](assets/theme-0.png) | ![Night](assets/theme-1.png) | ![Mint](assets/theme-2.png) |

## Native macOS UI

| Light | Night | Mint |
| --- | --- | --- |
| ![Mac Light](assets/macos-theme-0.png) | ![Mac Night](assets/macos-theme-1.png) | ![Mac Mint](assets/macos-theme-2.png) |

## Contribute

Open an Issue with your Windows version, display scale, theme, UI language and reproduction steps, or send a Pull Request. Do not include personal settings, caches or account information.

If Reset Watch is useful, consider starring the repository or sharing it with others.

## Credits and license

Data: codex-reset.com. Announcements come from [Tibo Reset](https://tiboreset.com/). See its [developer documentation](https://tiboreset.com/developers).

Visual organization of the toolbar and layout was inspired by [Codex Minibar](https://github.com/vertopolkaLF/codex-minibar). This is an independent C# implementation and contains none of that project's downloaded binaries, source code or icons.

MIT applies to this repository's code and original app icons. Third-party content and data retain their own terms. This community tool is not affiliated with or endorsed by OpenAI. Forecasts and announcements do not guarantee quota on an individual account.

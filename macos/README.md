# Reset Watch for macOS

原生 AppKit + SwiftUI 版本，支持 Apple Silicon 与 Intel，要求 macOS 12 或更高版本。

## 安装和使用

从 GitHub Releases 下载 macOS universal 压缩包，解压后将 Reset Watch.app 拖入应用程序文件夹并打开。程序显示桌面浮标和菜单栏图标。首次运行可按系统提示允许通知。

鼠标移入浮标展开公告，移开收起。拖到屏幕右侧或底部会启用贴边隐藏。右键浮标或从菜单栏设置可取消贴边、切换主题、中英文和时区。

本版本采用本地 ad-hoc 签名，未使用 Apple Developer ID 签名或 Apple 公证。如果系统阻止首次打开，先核对仓库来源和发布的 SHA-256，再按系统设置中“隐私与安全”的提示选择打开。无需关闭系统安全检查。

## 功能

- 三主题三布局、Retina 原生图标和系统图标悬停说明。
- 默认北京时间，可选固定 UTC 偏移。公告正文保留来源原文。
- 公告提醒、持久化未读状态、来源链接和 26 周事件日历。
- 网络刷新指示、离线缓存与部分接口失败恢复。
- 偏好位于 macOS 用户默认设置，数据位于 ~/Library/Application Support/ResetWatch。

## 构建

安装 Xcode Command Line Tools 后，在仓库根目录执行 bash macos/build.sh。输出为 .work/macos/Reset Watch.app 与通用 ZIP 包。

脚本分别编译 arm64 和 x86_64，再合并为 universal 应用，并运行固定公开数据夹具测试。GitHub Actions 同时生成六张中英文主题截图，供渲染核验。

Data: codex-reset.com。本程序不读取 OpenAI 账号或个人 Codex 使用额度。

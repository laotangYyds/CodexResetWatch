# Reset Watch

轻量 Windows / macOS Codex 重置公告桌面浮标。悬停展开、移开收起，及时看到新的重置公告。

[下载便携版](https://github.com/laotangYyds/CodexResetWatch/releases/latest) · [English](README.en.md) · [使用说明](docs/USER_GUIDE.md)

![Reset Watch](assets/preview.png)

## 立即使用

| 平台 | 下载 |
| --- | --- |
| Windows 10 / 11 | [Windows 便携版](https://github.com/laotangYyds/CodexResetWatch/releases/download/v1.2.1/ResetWatch-1.2.1-windows-portable.zip) |
| macOS 12+，Intel / Apple Silicon | [Mac 通用版](https://github.com/laotangYyds/CodexResetWatch/releases/download/v1.2.0/ResetWatch-1.2.0-macos-universal.zip) · [安装说明](macos/README.md) |

从仓库 Releases 下载 Windows 便携包，解压到有写入权限的目录，双击 ResetWatch.exe。需要 Windows 10/11 与 .NET Framework 4.8。配置和缓存保存在程序旁的 data 文件夹，升级时保留该文件夹。

程序通过公开接口读取 Tibo Reset 公告，不需要 OpenAI 登录。首次运行建立历史基线，后续新增或确认的重置消息会触发提醒。

拖到屏幕右侧或底部即可吸附收起，也可在设置的浮标外观中选择贴边位置。悬停恢复，移开自动收起。底栏图标均有悬停说明，刷新请求期间图标旋转。

## 特性

- 悬停展开的桌面浮标，支持拖动和置顶。
- 三套主题与布局，云白、星夜、青岚。
- 中英文即时切换，默认北京时间，可选择其他固定 UTC 偏移。
- 新公告提醒、未读标记、公告来源链接与 26 周事件趋势。
- 自动检查、离线缓存和部分接口失败恢复。
- 高清图标和简洁状态栏，悬停查看完整同步时间与来源。

## 从源码构建

在 Windows PowerShell 运行 powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 -Stage -Test。

输出位于 .work/stage/ResetWatch.exe。构建使用 Windows .NET Framework 编译器，无需 npm 或额外 NuGet 依赖。测试读取仓库内固定夹具，不访问真实账户。

## 三套主题

| 云白 | 星夜 | 青岚 |
| --- | --- | --- |
| ![云白](assets/theme-0.png) | ![星夜](assets/theme-1.png) | ![青岚](assets/theme-2.png) |

## macOS 原生界面

| 云白 | 星夜 | 青岚 |
| --- | --- | --- |
| ![Mac 云白](assets/macos-theme-0.png) | ![Mac 星夜](assets/macos-theme-1.png) | ![Mac 青岚](assets/macos-theme-2.png) |

## 参与改进

欢迎通过 Issues 报告问题或提交 Pull Request。问题请附 Windows 版本、系统缩放、主题、界面语言和复现步骤。请勿提交个人配置、缓存和账号信息。

如果工具对你有帮助，可以 Star 收藏，或把项目分享给需要重置公告提醒的人。

## 来源与许可

Data: codex-reset.com。公告来自 [Tibo Reset](https://tiboreset.com/)，接口用法见 [开发者说明](https://tiboreset.com/developers)。

布局和图标导航的视觉组织参考了 [Codex Minibar](https://github.com/vertopolkaLF/codex-minibar)。本仓库的 C# 实现独立开发，不包含该项目下载的可执行文件、源码或图标。

MIT 许可适用于本仓库代码及原创应用图标。第三方公告和数据不因本仓库许可而获得再授权。本项目是社区工具，与 OpenAI 无隶属或背书关系。网站预测和公告不代表个人账户已获得额度。

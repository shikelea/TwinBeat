# 参与双响 · Contributing

欢迎提交中文或英文 [Issue](https://github.com/shikelea/TwinBeat/issues/new) 和 Pull Request。

## 报告问题

请给出 Windows 版本、双响版本、连接类型、音源、播放模式、最短复现步骤、预期和实际结果。遇到回声时请注明哪边先响、蓝牙是否重连过，以及「听节拍」能否复现。可以写设备类别，无需公开设备 ID、账户名、完整设置、录音或日志。

## 提交改动

1. 从 `main` 创建分支，围绕一个问题修改。使用 Windows x64、.NET 8 SDK 和 PowerShell 7。
2. 按[测试规范](docs/testing.md)补回归用例。运行 `pwsh -File ./scripts/build.ps1`。涉及硬件时分别写明实测和未测范围。
3. PR 中描述用户能感知的变化、复现方法和验证结果。界面变更可附脱敏截图。同步更新中英文文档，保留原有授权声明。
4. 贡献按仓库的 [AGPL-3.0-only](LICENSE) 条款提供。使用 AI 辅助时遵循 [AGENTS.md](AGENTS.md)。

## English

Issues and pull requests are welcome in English or Chinese. Include the app and Windows versions, connection types, source, preset, minimal reproduction steps, expected behavior and actual behavior. For echo reports, say which speaker leads and whether reconnecting changes the result. Omit device IDs, personal settings and recordings.

Branch from `main` and keep changes focused. Add a regression check, run `pwsh -File ./scripts/build.ps1` and distinguish hardware observations from simulated results. Update both languages and include a sanitized screenshot for UI changes. See [testing](docs/testing.md), [acceptance](docs/acceptance.md) and the [license](LICENSE).

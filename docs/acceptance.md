# 发布验收规范 · Release acceptance

[测试命令与判据](testing.md) · [使用指南](guide.md) · [English summary](#english)

这是一份可复用的检查表。每个版本记录实际结果，未执行的项目标为「未测」并附原因。清单本身不代表已验收。

## 一、准备

- 记录候选版本、提交 SHA、Windows 版本、输出类型、音源和中转类型。记录原默认输出和静音状态，仅保留设备类别。
- 先用低音量，关闭其他混音软件的重复监听。实机音频与麦克风测试须在获准的环境中进行。测完恢复原播放状态。
- 执行 [T1、T2](testing.md)，声音路径变更在实机补 T3。用当次构建目录的报告核对结果，避免误用旧文件。

## 二、功能验收

| 编号 | 操作 | 预期 |
| --- | --- | --- |
| A01 | 解压到含空格或中文的目录，双击 EXE | 无需另装 .NET。主窗口可操作，启动不自动转播或启用麦克风 |
| A02 | 用同一台设备填 A、B，再选择两台不同设备 | 重复选择时禁止启动。选本地音乐后，两台独立输出都能播放 |
| A03 | 暂停音乐，在听音位置点「自动校准」，先取消再确认 | 取消时无测试音。稳定时双箱约 8 秒播放六声，给出校准结果或明确的失败原因。失败时保留原设置 |
| A04 | 播放带中央人声和左右测试信号的音乐，在三种预设间切换 | 同播完整，立体声方向正确，低音模式主箱仍可听到低频。无旧滤波器残留音 |
| A05 | 调节总音量、调到零、再恢复到低档 | 两路一起变化，静音后无输出，单箱滑块与校准补偿保持不变 |
| A06 | 记录系统输出后开始虚拟中转，调节 Windows 音量并静音，再停止 | 中转初始值不高于原输出和中转原值。停止后恢复原输出。蓝牙硬件音量不变 |
| A07 | 转播中手动将 Windows 默认输出改到另一台设备，再停止 | 保留用户选择。原来选中的设备不可用时显示可执行的恢复提示 |
| A08 | 互换 A、B，重置，关闭再重开 | 互换后时差符号反转，音色和微调跟随设备。重置保留校准，重启后设置一致 |
| A09 | 在独立测试环境断开一台音箱，刷新，随后重连 | 空缺位置不会自动改选 HDMI 或内置音箱。重连并刷新后能选回原设备 |
| A10 | 用干净的测试配置模拟中转期间的异常退出，再启动 | 程序尝试恢复，失败时按指南手动选回扬声器。仅在隔离环境测试异常退出 |
| A11 | 无虚拟声卡时打开系统声音，再切到本地音乐 | 系统页显示「安装中转驱动」，本地页隐藏。取消确认或拒绝提权后仍可操作，无自动安装、自动重启或默认设备变更 |
| A12 | 在可还原的干净 Windows x64 环境安装随附标准驱动并重启 | 官方安装器显示 Install Driver。重启后能识别 CABLE Input，系统转播可用。验证卸载后本地文件仍能播放 |
| A13 | 已保存 VoiceMeeter 选择时升级。另用损坏包与缺失包测试 | 保留原选择，无重复安装提示。损坏或缺失的包无法通过校验或启动安装器 |
| A14 | 停止播放后在 2 台和 3 台之间切换，互换 A/B 和 B/C，再重启 | 分别保存数量、设备、音量、均衡和时差。无重复设备或自动替换失联音箱 |
| A15 | 三台听节拍、校准并试三种预设 | 先 A、B、C，再一起响。稳定时约 11 秒播放九声，校准后 B、C 分别对齐 A。中置与低音能区分，主音量同步，第三路失联有提示 |
| A16 | 打开校准页，换麦克风、刷新、拔出、取消检测，分别测试两台与三台 | 打开页面不采音。手选设备失联不替换。检测显示电平且 15 秒后关闭。单个音箱测试音缺失能指出对应位置。结果按台显示 |
| A17 | 系统转播连续切歌，含长静音、无缝和交叉淡化，播放中点「重新同步」 | 自动切歌保持各路输出运行。延迟较大的音箱不截断上一首尾音，新曲首拍保留校准关系。无缝播放无反复重置。手动同步不切换中转、不重启播放器、不改变各音量。记录真实听感和重连次数 |
| A18 | 双箱与三箱分别测试稳定、开局波动、持续漂移和补测中取消 | 稳定时只测两轮。有缺测、时差或音量波动时自动补到四轮，双箱共十声，三箱共十五声。各台低音只测一次。第四轮时差无法确认或用户取消时保留旧设置。仅响度不稳时保留原有平衡。结束后释放麦克风 |
| A19 | 分别模拟未安装、仅有 VB-CABLE、仅有 VoiceMeeter 和缺包。在独立可还原系统中单独安装 VoiceMeeter Standard | 系统页始终有入口，播放时禁用。已识别选项不可重复安装，缺包不影响另一选项。关闭和取消保持设备选择。安装后手动重启，刷新可选 VoiceMeeter Input，已保存的 VAIO3 优先生效 |

## 三、发布门槛

1. 所有必跑的自动检查通过。无法启动、错误路由、无意提高硬件音量、静音仍发声、上传私有数据或缺失许可时停止发布，补回归用例并复验。
2. 记录实机已测与未测项目，注明已知限制。听感、适配器兼容性、蓝牙延迟稳定性不能由静音写入推断。
3. 确认 `src/TwinBeat.csproj` 版本与 `vX.Y.Z` 标签一致。更新 `docs/release.md`、`NOTICE.md` 和中英文文档的版本链接。检查 `git diff --check`、锁文件和提交清单。
4. 解压最终 ZIP。核对 EXE、drivers 中未经改动的 VB-CABLE 与 VoiceMeeter Standard 两个原始 ZIP（按 NOTICE.md 比对 SHA-256）、两份指南、LICENSE、NOTICE.md、NAudio、.NET 与 Windows Desktop 许可及第三方声明。不得包含设置、录音、日志、调试符号或开发机目录。
5. 标签推送触发 Windows 工作流，只有发布任务可写入 Release。下载公开 ZIP 和同名 `.sha256`，核对以下结果。GitHub 上的 ZIP 由 CI 重新构建，使用同一批上传的哈希文件。

~~~powershell
$zip = 'TwinBeat-v1.3.0-win-x64.zip'
$expected = ((Get-Content "$zip.sha256" -Raw) -split '\s+')[0]
if ((Get-FileHash $zip -Algorithm SHA256).Hash -ne $expected) { throw 'Checksum mismatch' }
~~~

## 四、验收记录模板

~~~text
版本 / 提交 / 日期 / 验收人
系统 / 设备类别 / 中转方式
自动检查及退出码 / 工作流链接
实机用例编号 / 通过、失败或未测 / 现象或原因
打包文件 / SHA-256 / 许可检查
遗留问题 / 复验结论 / 是否发布
~~~

## English

Record the tag, commit, platform, output types and initial audio state. Run the [test suite](testing.md), then exercise startup, multi-speaker playback, calibration, shared volume, channel assignment, relay restoration, reconnect and crash recovery in an authorized test environment. Mark skipped scenarios explicitly. Block release on broken routing, unexpected volume changes, privacy leaks or missing notices. Verify the published ZIP against its own SHA-256 file.

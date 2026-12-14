## 双响 v1.3.0 · Windows 多音箱同步播放

**[下载 Windows x64 集成包](https://github.com/shikelea/TwinBeat/releases/download/v1.3.0/TwinBeat-v1.3.0-win-x64.zip)** · [更新对比](https://github.com/shikelea/TwinBeat/compare/v1.2.0...v1.3.0)

升级时请先停止转播，退出旧版，再把新版完整解压到新文件夹。已有双箱设置会保留，首次使用三箱建议重新校准。

### 新增 VoiceMeeter 离线安装

打开 **系统声音 → 安装中转驱动**。已有可用中转时无需安装，之前选择的 VAIO3 等设备会保留。首次使用只需选一种。

| 用途 | 随包提供的官方原包 | 重启后选择 |
| --- | --- | --- |
| 日常系统声音转播 | [VB-CABLE](https://www.vb-cable.com/) | CABLE Input |
| 额外混音与音源分配 | [VoiceMeeter Standard](https://www.voicemeeter.com/) | VoiceMeeter Input |

完整解压，保留 **drivers**，运行 **TwinBeat.exe**。本地音乐无需驱动。安装器需要管理员确认，完成后请手动重启电脑。双响会校验安装包，不会自动安装。两款软件均为 VB-Audio 的捐赠软件，欢迎[支持作者或购买许可](https://vb-audio.com/Services/licensing.htm)。

本版保留双箱、三箱、自动补测与切歌重新同步。Windows x64 免安装包内含 .NET 运行时，双响本身未签名。

[中文使用指南](https://github.com/shikelea/TwinBeat/blob/v1.3.0/docs/guide.md) · [源码与构建说明](https://github.com/shikelea/TwinBeat/tree/v1.3.0)

## TwinBeat v1.3.0 · Multi-speaker audio for Windows

**[Download the Windows x64 bundle](https://github.com/shikelea/TwinBeat/releases/download/v1.3.0/TwinBeat-v1.3.0-win-x64.zip)** · [Changes since v1.2.0](https://github.com/shikelea/TwinBeat/compare/v1.2.0...v1.3.0)

To upgrade, stop the relay, quit the previous version and extract the full archive to a new folder. Pair settings carry over. Recalibrate when adding a third speaker.

### Offline VoiceMeeter setup

In **系统声音** (System audio), open **安装中转驱动** (Install relay driver). Skip setup if your relay already works. Saved inputs such as VAIO3 are preserved. Otherwise choose one option.

- For simple playback, select [VB-CABLE](https://www.vb-cable.com/). Choose **CABLE Input** after restarting.
- For extra mixing and routing, select [VoiceMeeter Standard](https://www.voicemeeter.com/). Choose **VoiceMeeter Input** after restarting.

Extract the whole ZIP, keep **drivers** and run **TwinBeat.exe**. Local music requires no driver. TwinBeat checks the chosen original archive before opening the installer. Approve the administrator prompt and restart manually after installation. Both products are donationware from VB-Audio. [Contributions and license purchases are welcome](https://vb-audio.com/Services/licensing.htm).

Two and three speakers, adaptive calibration and track resync remain available. The unsigned Windows x64 app includes .NET and has a Simplified Chinese interface.

[English guide](https://github.com/shikelea/TwinBeat/blob/v1.3.0/docs/guide.en.md) · [Source and build instructions](https://github.com/shikelea/TwinBeat/blob/v1.3.0/README.en.md)

Verify the ZIP with PowerShell and compare the result to the matching .sha256 file.

~~~powershell
Get-FileHash .\TwinBeat-v1.3.0-win-x64.zip -Algorithm SHA256
~~~

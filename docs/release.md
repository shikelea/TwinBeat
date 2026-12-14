## 双响 v1.3.1 · 改善多音箱切歌同步

**[下载 Windows x64 集成包](https://github.com/shikelea/TwinBeat/releases/download/v1.3.1/TwinBeat-v1.3.1-win-x64.zip)** · [校验文件](https://github.com/shikelea/TwinBeat/releases/download/v1.3.1/TwinBeat-v1.3.1-win-x64.zip.sha256) · [与 v1.3.0 对比](https://github.com/shikelea/TwinBeat/compare/v1.3.0...v1.3.1)

修复系统声音转播时，切到下一首后部分音箱可能抢拍或落后的问题。双箱和三箱模式均适用。

- 切歌时保持各路输出运行，避免在长静音后重启蓝牙输出。
- 根据连续多次读数判断播放进度，减少单次缓冲波动造成的误调。
- 等每台音箱播到各自的静音段再调整，保留上一首尾音和原有延迟补偿。

**升级**时先停止转播并退出旧版。完整解压到新文件夹，保留 `drivers`，运行 `TwinBeat.exe`。已有音箱设置和校准结果会保留，无需重装可用的中转驱动。

无缝播放和交叉淡化可能没有明显的静音段。若仍听到回声，播放时点 **重新同步**，声音可能短暂中断。蓝牙重连后若同一台音箱持续抢拍或落后，请重新校准。

[中文使用指南](https://github.com/shikelea/TwinBeat/blob/v1.3.1/docs/guide.md) · [源码与构建说明](https://github.com/shikelea/TwinBeat/tree/v1.3.1)

## TwinBeat v1.3.1 · Multi-speaker sync across track changes

**[Download the Windows x64 bundle](https://github.com/shikelea/TwinBeat/releases/download/v1.3.1/TwinBeat-v1.3.1-win-x64.zip)** · [Checksum](https://github.com/shikelea/TwinBeat/releases/download/v1.3.1/TwinBeat-v1.3.1-win-x64.zip.sha256) · [Changes since v1.3.0](https://github.com/shikelea/TwinBeat/compare/v1.3.0...v1.3.1)

This update addresses a timing issue that could make individual speakers play early or late after a track change during system audio playback. It applies to both two and three speakers.

- Keep all outputs running through long pauses between tracks.
- Estimate playback position over multiple readings to reduce false corrections from brief buffer fluctuations.
- Adjust each output in its own silent gap, preserving the previous track’s tail and calibrated delays.

**To upgrade**, stop the relay, quit the old version and extract the entire ZIP to a fresh folder. Keep `drivers` next to `TwinBeat.exe`. Existing speaker settings and calibration carry over. Keep your current relay driver if it works.

Crossfades and gapless playback may leave no clear silence. If you still hear echoes, click **重新同步** (Resync) during playback. Audio may pause briefly. Recalibrate if the same speaker consistently leads or lags after reconnecting.

[English guide](https://github.com/shikelea/TwinBeat/blob/v1.3.1/docs/guide.en.md) · [Source and build instructions](https://github.com/shikelea/TwinBeat/blob/v1.3.1/README.en.md)

### 发行包说明 · Bundle notes

Windows x64 免安装包内含 .NET，双响本身未签名。本地音乐无需驱动。随包附带 VB-Audio 的 [VB-CABLE](https://www.vb-cable.com/) 和 [VoiceMeeter Standard](https://www.voicemeeter.com/) 官方原包，两款均为捐赠软件，欢迎[支持作者或购买许可](https://vb-audio.com/Services/licensing.htm)。

The unsigned Windows x64 app includes .NET and uses a Simplified Chinese interface. Local playback requires no relay driver. The original VB-CABLE and VoiceMeeter Standard archives are optional donationware from VB-Audio. [Contributions and license purchases are welcome](https://vb-audio.com/Services/licensing.htm).

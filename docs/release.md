## 双响 v1.2.0 · Windows 多音箱同步播放

**[下载 Windows x64 集成包](https://github.com/shikelea/TwinBeat/releases/download/v1.2.0/TwinBeat-v1.2.0-win-x64.zip)** · [更新对比](https://github.com/shikelea/TwinBeat/compare/v1.1.0...v1.2.0)

升级时请先停止转播，退出旧版，再把新版完整解压到新文件夹。已有双箱设置会保留，首次使用三箱建议重新校准。

现在可选两台或三台音箱，分别保存设置。三台支持同播、左右加中置、左右加低音。点「听节拍」按 A、B、C 确认位置，点「自动校准」默认测两轮时差和音量。缺测或结果不稳定时自动补到四轮，最后测一次低音。B、C 可分别微调。蓝牙稳定性取决于适配器与设备。

新增可记忆的麦克风选择、输入电平检测和逐台校准结果。系统转播会在歌曲间隙后自动对齐，播放时也能点「重新同步」。

**下载文件名以 `win-x64.zip` 结尾的压缩包**，解压后运行 `TwinBeat.exe`。Windows x64 免安装版内含 .NET 运行时，未做代码签名。完整解压时请保留 **drivers** 文件夹。

- 本地音乐可以直接播放。双响会保留已有的 VoiceMeeter 或 CABLE Input 中转设置。
- 首次转播系统声音且没有虚拟输出时，点「安装中转驱动」，确认管理员提示，在官方安装器选择 **Install Driver**，然后手动重启电脑。重新打开双响，确认中转选中 **CABLE Input**。无需另行下载。
- 随包独立附上 [VB-Audio VB-CABLE](https://www.vb-cable.com/) 标准版原始 ZIP。它是捐赠软件，欢迎[支持作者或购买许可](https://vb-audio.com/Services/licensing.htm)。双响会在启动安装程序前校验原包。

[中文使用指南](https://github.com/shikelea/TwinBeat/blob/v1.2.0/docs/guide.md) · [源码与构建说明](https://github.com/shikelea/TwinBeat/tree/v1.2.0)

## TwinBeat v1.2.0 · Multi-speaker audio for Windows

**[Download the Windows x64 bundle](https://github.com/shikelea/TwinBeat/releases/download/v1.2.0/TwinBeat-v1.2.0-win-x64.zip)** · [Changes since v1.1.0](https://github.com/shikelea/TwinBeat/compare/v1.1.0...v1.2.0)

To upgrade, stop the relay, quit the previous version and extract the full archive to a new folder. Pair settings carry over. Recalibrate when adding a third speaker.

Choose two or three speakers with separate saved settings. A trio supports full stereo, center fill or bass reinforcement. Test each speaker in order and calibrate B and C relative to A. Calibration automatically extends from two rounds to four for missing or inconsistent readings, then checks bass once. Bluetooth capacity depends on the adapter.

Choose a microphone, test its input level and review per-speaker corrections. System playback realigns after gaps and includes a manual resync button.

Download the **win-x64.zip** asset, extract it and launch **TwinBeat.exe**. This unsigned Windows x64 build includes the .NET runtime. The UI is in Simplified Chinese. Keep the **drivers** folder next to the EXE. Local music works immediately. Existing VoiceMeeter or CABLE Input settings are preserved.

For system audio without a virtual output, select **安装中转驱动** (Install relay driver), approve the administrator prompt, choose **Install Driver** and restart Windows manually. Check that **CABLE Input** is selected. The optional original [VB-Audio VB-CABLE](https://www.vb-cable.com/) standard package is included for offline setup. VB-CABLE is donationware. [Contributions are welcome](https://vb-audio.com/Services/licensing.htm).

[English guide](https://github.com/shikelea/TwinBeat/blob/v1.2.0/docs/guide.en.md) · [Source and build instructions](https://github.com/shikelea/TwinBeat/blob/v1.2.0/README.en.md)

Verify the ZIP with PowerShell and compare the result to the matching .sha256 file.

~~~powershell
Get-FileHash .\TwinBeat-v1.2.0-win-x64.zip -Algorithm SHA256
~~~

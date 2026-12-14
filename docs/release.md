## 双响 · TwinBeat

把手边的两台音箱接到 Windows，一起听歌。可选双箱同播、左右立体声或主箱加低音，支持麦克风校准和统一音量。

**下载文件名以 `win-x64.zip` 结尾的压缩包**，解压后运行 `TwinBeat.exe`。Windows x64 免安装版内含 .NET 运行时，未做代码签名。完整解压时请保留 **drivers** 文件夹。

- 本地音乐可以直接播放。双响会保留已有的 VoiceMeeter 或 CABLE Input 中转设置。
- 首次转播系统声音且没有虚拟输出时，点「安装中转驱动」，确认管理员提示，在官方安装器选择 **Install Driver**，然后手动重启电脑。重新打开双响，确认中转选中 **CABLE Input**。无需另行下载。
- 随包独立附上 [VB-Audio VB-CABLE](https://www.vb-cable.com/) 标准版原始 ZIP。它是捐赠软件，欢迎[支持作者或购买许可](https://vb-audio.com/Services/licensing.htm)。双响会在启动安装程序前校验原包。

[中文使用指南](https://github.com/shikelea/TwinBeat/blob/v1.1.0/docs/guide.md) · [源码与构建说明](https://github.com/shikelea/TwinBeat/tree/v1.1.0)

## English

Download the **win-x64.zip** asset, extract it and launch **TwinBeat.exe**. This unsigned Windows x64 build includes the .NET runtime. The UI is in Simplified Chinese. Keep the **drivers** folder next to the EXE. Local music works immediately. Existing VoiceMeeter or CABLE Input settings are preserved.

For system audio without a virtual output, select **安装中转驱动** (Install relay driver), approve the administrator prompt, choose **Install Driver** and restart Windows manually. Check that **CABLE Input** is selected. The optional original [VB-Audio VB-CABLE](https://www.vb-cable.com/) standard package is included for offline setup. VB-CABLE is donationware. [Contributions are welcome](https://vb-audio.com/Services/licensing.htm).

[English guide](https://github.com/shikelea/TwinBeat/blob/v1.1.0/docs/guide.en.md) · [Source and build instructions](https://github.com/shikelea/TwinBeat/blob/v1.1.0/README.en.md)

Verify the ZIP with PowerShell and compare the result to the matching .sha256 file.

~~~powershell
Get-FileHash .\TwinBeat-v1.1.0-win-x64.zip -Algorithm SHA256
~~~

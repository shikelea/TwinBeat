## 双响 v1.4.0 · 关闭窗口，音乐继续

**[下载 Windows x64 集成包](https://github.com/shikelea/TwinBeat/releases/download/v1.4.0/TwinBeat-v1.4.0-win-x64.zip)** · [SHA-256 校验文件](https://github.com/shikelea/TwinBeat/releases/download/v1.4.0/TwinBeat-v1.4.0-win-x64.zip.sha256) · [与 v1.3.1 对比](https://github.com/shikelea/TwinBeat/compare/v1.3.1...v1.4.0)

右上角新增 **设置**。两个开关相互独立，默认关闭，双箱和三箱共用。

- **开机自启动**。登录 Windows 后，双响在系统托盘待命。首次打开窗口时才查找音箱。登录时不会自动播放、切换声音输出或启用麦克风。
- **关闭窗口时最小化到托盘**。点 × 或按 Alt+F4 后，系统转播和本地音乐继续播放。麦克风检测、校准和测试节拍会停止。

单击托盘图标，或再次运行 `TwinBeat.exe`，即可恢复窗口。要完全退出，右键托盘图标或打开 **设置**，选择 **退出双响**。

![双响的启动与关闭设置，示例中已开启关闭到托盘](https://raw.githubusercontent.com/shikelea/TwinBeat/v1.4.0/docs/settings.png)

**升级时**，先停止转播并退出旧版。将整个压缩包解压到固定目录，保留 `drivers` 文件夹，运行 `TwinBeat.exe`。音箱设置和校准结果会保留，可继续使用已安装的中转驱动。自启动绑定程序路径，移动目录前请先关闭自启动，在新位置重新开启。

[中文使用指南](https://github.com/shikelea/TwinBeat/blob/v1.4.0/docs/guide.md) · [源码与构建说明](https://github.com/shikelea/TwinBeat/tree/v1.4.0)

## TwinBeat v1.4.0 · Keep listening with the window closed

**[Download the Windows x64 bundle](https://github.com/shikelea/TwinBeat/releases/download/v1.4.0/TwinBeat-v1.4.0-win-x64.zip)** · [SHA-256 checksum](https://github.com/shikelea/TwinBeat/releases/download/v1.4.0/TwinBeat-v1.4.0-win-x64.zip.sha256) · [Changes since v1.3.1](https://github.com/shikelea/TwinBeat/compare/v1.3.1...v1.4.0)

Open **设置** (Settings) in the upper right. Both options are off by default and work independently across both speaker layouts.

- **开机自启动** (Start at sign-in) opens TwinBeat in the system tray. Speaker discovery waits until you first open the window. Signing in does not start playback, change audio outputs or activate the microphone.
- **关闭窗口时最小化到托盘** (Close to tray) keeps system audio and local music playing when you click × or press Alt+F4. Microphone checks, calibration and test beats stop.

Click the tray icon or run `TwinBeat.exe` again to restore the window. To quit, right-click the icon or open Settings and choose **退出双响** (Quit).

**To upgrade**, stop the relay, quit the old version and extract the entire ZIP to a permanent folder. Keep `drivers` next to `TwinBeat.exe`. Your speaker settings, calibration and installed drivers carry over. Before moving the folder, turn off startup and enable it again from the new location.

[English guide](https://github.com/shikelea/TwinBeat/blob/v1.4.0/docs/guide.en.md) · [Source and build instructions](https://github.com/shikelea/TwinBeat/blob/v1.4.0/README.en.md)

### 发行包说明 · Bundle notes

Windows x64 免安装包内含 .NET，双响本身未签名。本地音乐无需驱动。随包附带 VB-Audio 的 [VB-CABLE](https://www.vb-cable.com/) 和 [VoiceMeeter Standard](https://www.voicemeeter.com/) 官方原包，两款均为捐赠软件，欢迎[支持作者或购买许可](https://vb-audio.com/Services/licensing.htm)。

The unsigned Windows x64 app includes .NET and uses a Simplified Chinese interface. Local playback requires no relay driver. The original VB-CABLE and VoiceMeeter Standard archives are optional donationware from VB-Audio. [Contributions and license purchases are welcome](https://vb-audio.com/Services/licensing.htm).

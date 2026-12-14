## 双响 · TwinBeat

把手边的两台音箱接到 Windows，一起听歌。可选双箱同播、左右立体声或主箱加低音，支持麦克风校准和统一音量。

**下载文件名以 `win-x64.zip` 结尾的压缩包**，解压后运行 `TwinBeat.exe`。Windows x64 免安装版内含 .NET 运行时，未做代码签名。首次建议先用「本地音乐」。转播浏览器和播放器声音需要另一个中转输出，虚拟声卡需自行安装。

[中文使用指南](https://github.com/shikelea/TwinBeat/blob/v1.0.0/docs/guide.md) · [源码与构建说明](https://github.com/shikelea/TwinBeat/tree/v1.0.0)

## English

Download the **win-x64.zip** asset, extract it and launch **TwinBeat.exe**. This unsigned Windows x64 build includes the .NET runtime. The UI is in Simplified Chinese. Start with a local song, or use a separate relay device for system audio. Virtual audio drivers are not bundled.

[English guide](https://github.com/shikelea/TwinBeat/blob/v1.0.0/docs/guide.en.md) · [Source and build instructions](https://github.com/shikelea/TwinBeat/blob/v1.0.0/README.en.md)

Verify the ZIP with PowerShell and compare the result to the matching .sha256 file.

~~~powershell
Get-FileHash .\TwinBeat-v1.0.0-win-x64.zip -Algorithm SHA256
~~~

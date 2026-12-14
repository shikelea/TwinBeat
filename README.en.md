<div align="center">

# TwinBeat · 双响

**Two speakers. One volume slider.**

Play music through two Windows audio outputs, measure the delay between them and balance their levels.

[**Download for Windows x64**](https://github.com/shikelea/TwinBeat/releases/latest)　·　[Listening guide](docs/guide.en.md)　·　[简体中文](README.md)

[![Windows build](https://github.com/shikelea/TwinBeat/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/shikelea/TwinBeat/actions/workflows/windows.yml)
[![Release](https://img.shields.io/github/v/release/shikelea/TwinBeat?color=2455E6)](https://github.com/shikelea/TwinBeat/releases)
[![AGPL-3.0-only](https://img.shields.io/badge/license-AGPL--3.0--only-146B50)](LICENSE)

<img src="docs/twinbeat.png" width="730" alt="TwinBeat with two Bluetooth speakers set to left and right, a shared volume slider and timing controls">

</div>

Have a small speaker on your desk and another on the shelf? Pair both with your PC. TwinBeat can play the same song through both, even if they come from different brands. Bluetooth, wired and USB outputs can be mixed if Windows can drive them concurrently.

## First run

Download **win-x64.zip** from [Releases](https://github.com/shikelea/TwinBeat/releases/latest). Extract the whole folder, including **drivers**, and run **TwinBeat.exe**. The unsigned app includes .NET and has a Simplified Chinese interface. Connect both speakers at low volume, click **刷新设备** (Refresh) and select different outputs for A and B.

| Source | How to start |
| --- | --- |
| Local file | Choose **本地音乐** (Local music), open a track and click **开始双响** (Start). No relay driver is required. |
| Music app, browser or game | Choose **系统声音** (System audio). If CABLE Input or VoiceMeeter is already selected, click **开始双响** and play audio in the original app. |
| First time without a virtual output | Click **安装中转驱动** (Install relay driver), approve the administrator prompt, then choose **Install Driver** in the vendor installer. Restart Windows, reopen TwinBeat and check that **CABLE Input** is selected. |

Keep your player on the Windows default output. TwinBeat temporarily changes that output and tries to restore it on stop. If the sound doubles, stop playback, place a microphone where you listen, click **自动校准** (Calibrate) and keep quiet for about seven seconds.

The release includes the original standard [VB-CABLE](https://www.vb-cable.com/) archive from VB-Audio for offline setup. VB-CABLE is donationware. [Contributions and license purchases](https://vb-audio.com/Services/licensing.htm) are welcome. TwinBeat never installs a driver or restarts Windows automatically.

## Pick a listening mode

| Where you listen | Mode | What you hear |
| --- | --- | --- |
| Around the room | 双箱同播 · Dual playback | Both speakers receive the full mix. |
| Between the speakers | 左右立体声 · Stereo pair | A favors the left and B the right. Select 仅左声道 and 仅右声道 for strict separation. |
| One speaker has better bass | 主箱 + 低音 · Bass reinforcement | The main speaker keeps some bass. The other reinforces sound below about 175 Hz. Calibration helps select the bass speaker. |

**自动平衡** (Auto balance) compensates for the level difference between the speakers. Use **总音量** (Master volume) to adjust both together. **歌曲均衡** (Track leveling) gently reduces differences between songs. It defaults to off.

## Limits and privacy

- Two Bluetooth streams depend on the adapter, drivers and speakers. Reconnecting may change latency. Even a synchronized pair can lag behind video.
- Calibration uses the microphone briefly after confirmation. Audio stays in memory and is never saved or uploaded. Device identifiers, settings and recovery state are stored under `%LOCALAPPDATA%\TwinBeat`.
- If audio is missing after an unexpected exit, restart TwinBeat or select your speakers in **Windows Settings → System → Sound → Output**. See the [listening guide](docs/guide.en.md) for troubleshooting.

## Build from source

On Windows x64 with the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and PowerShell 7, run the following commands.

~~~powershell
git clone https://github.com/shikelea/TwinBeat.git
cd TwinBeat
pwsh -File ./scripts/build.ps1
~~~

Packaging fetches the standard archive from VB-Audio and verifies its SHA-256. To use a local copy, place it at **artifacts/VBCABLE_Driver_Pack46.zip**. The script restores locked packages, runs synthetic audio and UI checks and writes the ZIP and SHA-256 file to `artifacts/`. For development use `dotnet run --project src/TwinBeat.csproj`.

[Contributing](CONTRIBUTING.md) · [Testing](docs/testing.md) · [Release acceptance](docs/acceptance.md) · [AI contributor rules](AGENTS.md) · [Report an issue](https://github.com/shikelea/TwinBeat/issues/new)

## License

TwinBeat is licensed under the [GNU Affero General Public License v3.0 only](LICENSE) (`AGPL-3.0-only`). Third-party components retain their own licenses. See [NOTICE.md](NOTICE.md).

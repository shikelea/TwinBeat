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

## Play your first song

1. Download the **win-x64.zip** asset from [Releases](https://github.com/shikelea/TwinBeat/releases/latest). Extract it and run `TwinBeat.exe`. This unsigned build includes the .NET runtime. The interface is in Simplified Chinese.
2. Connect both speakers in Windows at a low volume. Click **刷新设备** (Refresh), choose A and B, then **听节拍** (Test beat).
3. Select **本地音乐** (Local music), choose a song and press **开始双响** (Start). If the beat sounds doubled, stop playback and select **自动校准** (Calibrate). Place the microphone where you listen and keep the room quiet for about seven seconds.

> **Playing from a browser or streaming app?** Choose **系统声音** (System audio) and select a separate relay output, such as an installed [VB-CABLE](https://vb-audio.com/Cable/) or [VoiceMeeter](https://vb-audio.com/Voicemeeter/) virtual input. Drivers are not included. TwinBeat temporarily switches the Windows default output and attempts to restore it when stopped. Local files need no relay.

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

The script restores locked packages, runs synthetic audio and UI checks and writes the ZIP and SHA-256 file to `artifacts/`. For development use `dotnet run --project src/TwinBeat.csproj`.

[Contributing](CONTRIBUTING.md) · [Testing](docs/testing.md) · [Release acceptance](docs/acceptance.md) · [AI contributor rules](AGENTS.md) · [Report an issue](https://github.com/shikelea/TwinBeat/issues/new)

## License

TwinBeat is licensed under the [GNU Affero General Public License v3.0 only](LICENSE) (`AGPL-3.0-only`). Third-party components retain their own licenses. See [NOTICE.md](NOTICE.md).

<div align="center">

# TwinBeat · 双响

**Multi-speaker audio for Windows**

Play music on two or three speakers. Automatically match timing and levels, then adjust all speakers with one volume slider.

[**Download for Windows x64**](https://github.com/shikelea/TwinBeat/releases/latest)　·　[Listening guide](docs/guide.en.md)　·　[简体中文](README.md)

[![Windows build](https://github.com/shikelea/TwinBeat/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/shikelea/TwinBeat/actions/workflows/windows.yml)
[![Release](https://img.shields.io/github/v/release/shikelea/TwinBeat?color=2455E6)](https://github.com/shikelea/TwinBeat/releases)
[![AGPL-3.0-only](https://img.shields.io/badge/license-AGPL--3.0--only-146B50)](LICENSE)

<img src="docs/trio.png" width="950" alt="TwinBeat with left and right speakers, a third bass speaker and separate timing controls">

</div>

Place a speaker on each side of your desk. Add a third for center vocals or bass. Mix Bluetooth, wired and USB speakers from different brands as long as Windows can play through them at the same time.

## First run

These instructions cover the development build for Windows 10 version 1809 and later on x64. For published builds, check the corresponding release notes.

Download the archive ending in `win-x64.zip` from [Releases](https://github.com/shikelea/TwinBeat/releases/latest). Extract the whole folder, including **drivers**, and run **TwinBeat.exe**. The unsigned app includes .NET and has a Simplified Chinese interface. Connect the speakers at low volume, choose **2 台** or **3 台**, click **刷新设备** (Refresh) and pick a distinct output for each slot.

| Source | How to start |
| --- | --- |
| Local file | Choose **本地音乐** (Local music), open a track and click **开始双响** (Start). No relay driver is required. |
| Music app, browser or game | Choose **系统声音** (System audio). If CABLE Input or VoiceMeeter is already selected, click **开始双响** and play audio in the original app. |
| First time without a virtual output | Click **安装中转驱动** (Install relay driver) and choose one option below. Restart Windows after installation, refresh devices and choose the matching input. |

For system audio, keep your player on the Windows default output. TwinBeat temporarily changes that output and tries to restore it on stop.

Open **设置** (Settings) in the upper right to [start in the tray at sign-in or keep playing when you close the window](docs/guide.en.md#startup-and-closing). Both options are off by default. Click the tray icon to reopen TwinBeat or right-click to quit.

**Upgrading?** Stop playback, quit the previous version and extract the new ZIP to a fresh folder. Your pair settings carry over. Recalibrate when adding a third speaker.

### Which relay should I use?

| Goal | Package | Input after restart |
| --- | --- | --- |
| Send system audio to multiple speakers | [VB-CABLE](https://www.vb-cable.com/) · Recommended | CABLE Input |
| Mix or route other sources using a virtual mixer | [VoiceMeeter Standard](https://www.voicemeeter.com/) | VoiceMeeter Input |

Both are donationware from VB-Audio. [Contributions and license purchases](https://vb-audio.com/Services/licensing.htm) are welcome. The download includes both original ZIP files for offline setup. TwinBeat verifies the chosen archive and opens the official installer only after confirmation. Skip installation if you already have a working relay.

<details>
<summary>View the relay selection panel</summary>

![Choose VB-CABLE or VoiceMeeter Standard](docs/setup.png)

</details>

## Calibrate your speakers

Stop the relay, pause your music and place the microphone where you listen. Open **自动校准** (Calibrate), choose a microphone and use **检测输入** (Test input) to check the meter. Start the pair or trio calibration and keep the room quiet.

| Speakers | Default two rounds | Extended to four rounds |
| --- | --- | --- |
| 2 | About 8 seconds | About 12 seconds |
| 3 | About 11 seconds | About 17 seconds |

Missing sweeps or unstable timing or levels trigger two extra rounds automatically. Each speaker plays one bass sweep at the end. If timing still cannot be confirmed, TwinBeat keeps your settings. If only levels remain unstable, it keeps the previous balance.

<details>
<summary>View the microphone and calibration panel</summary>

![Microphone selection, input meter and per-speaker corrections](docs/calibration.png)

</details>

## Three speakers

Select **3 台** and click **听节拍** (Test beat). A, B and C play in order, then together. Swap devices with **A / B** or **B / C**. Pair and trio settings are saved separately.

| Mode | A and B | C |
| --- | --- | --- |
| 三箱同播 · All speakers | Full stereo | Full stereo |
| 左 + 右 + 中置 · Center fill | Left and right | A quieter mono mix in the middle |
| 2.1 左右 + 低音 · Bass fill | Left and right | Reinforces bass below about 175 Hz |

The 2.1 preset uses phase-matched filters on the mains and bass speaker. Auto balance also uses measured bass levels to reduce excessive reinforcement. Existing profiles work. Recalibrate to measure low-frequency timing. Adjust the role, volume, bass and treble per speaker. Fine-tune B and C independently relative to A. Bluetooth capacity varies by adapter. If playback stutters, try two speakers.

## Two speakers

| Where you listen | Mode | What you hear |
| --- | --- | --- |
| Around the room | 双箱同播 · Dual playback | Both speakers receive the full mix. |
| Between the speakers | 左右立体声 · Stereo pair | A favors the left and B the right. Select 仅左声道 and 仅右声道 for strict separation. |
| One speaker has better bass | 主箱 + 低音 · Bass reinforcement | The main speaker keeps some bass. The other reinforces sound below about 175 Hz. Calibration helps select the bass speaker. |

**自动平衡** (Auto balance) compensates for the level difference between the speakers. Use **总音量** (Master volume) to adjust all outputs together. **歌曲均衡** (Track leveling) gently reduces differences between songs. It defaults to off.

## Limits and privacy

- Multiple Bluetooth streams depend on the adapter, drivers and speakers. Reconnecting may change latency. Even a synchronized group can lag behind video.
- TwinBeat compares output clocks and queues during system playback. Windows media session updates trigger a timing check even over game audio. TwinBeat does not read song titles. **软件时差** (Software skew) excludes latency inside the speakers. If echoes persist, click **重新同步** (Resync) or recalibrate.
- Only starting an input check or calibration activates the microphone. Audio stays in memory and is never saved or uploaded. Device identifiers, settings and recovery state are stored under `%LOCALAPPDATA%\TwinBeat`.
- If audio is missing after an unexpected exit, restart TwinBeat or select your speakers in **Windows Settings → System → Sound → Output**. See the [listening guide](docs/guide.en.md) for troubleshooting.

## Build from source

On Windows x64 with the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and PowerShell 7, run the following commands.

~~~powershell
git clone https://github.com/shikelea/TwinBeat.git
cd TwinBeat
pwsh -File ./scripts/build.ps1
~~~

Packaging fetches both standard archives from VB-Audio and verifies their SHA-256 hashes. To use cached copies, place `VBCABLE_Driver_Pack46.zip` and `VoicemeeterSetup_v1130.zip` in `artifacts/`. The script restores locked packages, runs synthetic audio and UI checks and writes the ZIP and SHA-256 file to `artifacts/`. For development use `dotnet run --project src/TwinBeat.csproj`.

[Contributing](CONTRIBUTING.md) · [Testing](docs/testing.md) · [Release acceptance](docs/acceptance.md) · [AI contributor rules](AGENTS.md) · [Report an issue](https://github.com/shikelea/TwinBeat/issues/new)

## License

TwinBeat is licensed under the [GNU Affero General Public License v3.0 only](LICENSE) (`AGPL-3.0-only`). Third-party components retain their own licenses. See [NOTICE.md](NOTICE.md).

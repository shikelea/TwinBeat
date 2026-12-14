# TwinBeat listening guide

[简体中文](guide.md) · [Project home](https://github.com/shikelea/TwinBeat)

The interface is in Simplified Chinese. The labels below match the controls in the app.

## First listen

1. Connect two speakers in Windows. Set both to a comfortable low level. Extract the release ZIP, run **TwinBeat.exe** and click **刷新设备** (Refresh). Pick different outputs for A and B.
2. Click **听节拍** (Test beat) for a ten-second check. If you hear two beats per click, stop the test, pause other audio and choose **自动校准** (Calibrate). The confirmation names the microphone. Keep it near your listening position and keep the room quiet for about seven seconds. The app plays six short sweeps. It discards the recording after analysis.
3. Choose a source and click **开始双响** (Start). For the first run, **本地音乐** (Local music) is the simplest way to try a song. Click **停止** (Stop) before switching devices or sources.

## Play audio from a browser or another app

Choose **系统声音** (System audio). The output at the top right is the relay. It must differ from both speakers. TwinBeat restores your last selection and otherwise prefers standard CABLE Input. If CABLE Input or VoiceMeeter is available, skip setup.

1. If no virtual output is available, keep the **drivers** folder next to the EXE. Click **安装中转驱动** (Install relay driver), approve the administrator prompt, review the terms and click **Install Driver** in VB-Audio’s installer. If you see **Remove Driver**, cancel and check whether the existing device is disabled.
2. Save your work and restart Windows manually. Reopen TwinBeat, click **刷新设备** and confirm **CABLE Input** appears at the top right. Use physical speakers for A and B and a real microphone for calibration. If Windows changed the default output during installation, select your normal speaker before starting TwinBeat.
3. You can cancel setup and play local files without administrator rights. To uninstall, stop playback, extract the original ZIP under **drivers**, run VBCABLE_Setup_x64.exe as administrator, choose **Remove Driver** and restart Windows.

The original standard [VB-CABLE](https://www.vb-cable.com/) package is provided separately by VB-Audio. See its readme.txt for terms. VB-CABLE is donationware. [Contributions are welcome](https://vb-audio.com/Services/licensing.htm).

If you choose a physical output, it may play audibly as a third speaker. Turn off any duplicate monitoring in your mixer. Set the player to follow the Windows default output.

TwinBeat temporarily changes the default media output. For a virtual relay it starts at the lower of the original and relay levels. The Windows volume indicator now belongs to the relay. Neither speaker's hardware volume is changed. Stop or close the app to restore the former output. If you chose a different output manually, TwinBeat leaves your choice in place.

## Choose the sound

| Control | What to expect |
| --- | --- |
| 双箱同播 | Full stereo on each speaker. Useful when people sit in different parts of a room. |
| 左右立体声 | A favors left and B favors right. Each includes 12% of the opposite channel. Choose 仅左声道 and 仅右声道 for strict separation. |
| 互换音箱 | Exchange speaker assignments while keeping each physical device's EQ, level and timing correction. |
| 主箱 + 低音 | The main speaker keeps some bass. The second reinforces frequencies below roughly 175 Hz. B handles bass unless calibration finds A noticeably stronger in that band. |
| 自动平衡 | On by default. Reduces the louder side by up to 6 dB using the measured midrange difference. Before calibration, the device-level estimate is capped at 3 dB. |
| 总音量 | Changes both outputs together. Use the individual volume and tone controls only for fine tuning. |
| 歌曲均衡 | Off by default. Estimates loudness from at least six seconds of active audio and a rolling average of roughly 30 seconds. Both speakers share the same adjustment, from −4 to +2.5 dB. A quiet gap of about 1.25 seconds resets the estimate. Track boundaries are approximate. |
| 同步微调 | Delay the earlier speaker. Move left for A, right for B. Arrow keys step by 1 ms. Double-click to reset the offset. |
| 重置 | Restores playback mode and tone and volume defaults. Keeps calibration. |

## Troubleshooting and privacy

- **No meters** — Confirm that the player uses the default output, then restart playback. Exclusive-mode, protected or explicitly routed audio may not be available to loopback capture.
- **Missing speaker** — Reconnect it in Windows and refresh. A previously saved slot stays empty until you reconnect or select a replacement. Recalibrate after changes to placement, hardware volume or Bluetooth latency.
- **Weak bass** — Small drivers may have limited low-frequency output. Try dual playback with a mild bass boost. The crossover cannot extend the speaker's physical range.
- **Echo or dropouts** — Check duplicate monitoring first. Try manual timing and move the speakers closer to the PC. Two Bluetooth streams depend on the adapter and drivers. Video may still lag even when the two speakers are aligned.
- **No sound after a crash** — Reopen TwinBeat to attempt recovery, or choose your speaker in Windows Settings → System → Sound → Output.

The app saves device identifiers, tuning and temporary recovery data under `%LOCALAPPDATA%\TwinBeat`. Do not share those files in public issues. Microphone capture runs only during confirmed calibration. No recording is written to disk or uploaded.

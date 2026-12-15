# TwinBeat · Multi-speaker audio on Windows

[简体中文](guide.md) · [Project home](https://github.com/shikelea/TwinBeat)

The interface is in Simplified Chinese. The labels below match the controls in the app.

## First listen

1. Connect two or three speakers in Windows. Set all speakers to a comfortable low level. Extract the release ZIP, run **TwinBeat.exe** and click **刷新设备** (Refresh). Choose **2 台** or **3 台** and assign a different output to each slot.
2. Click **听节拍** (Test beat) for a ten-second check. If you hear two beats per click, stop the test, pause other audio and choose **自动校准** (Calibrate). Choose a microphone and start the pair or trio calibration. Keep it near your listening position and keep the room quiet for about 8 seconds for a pair or 11 seconds for a trio. If extra rounds are needed, allow about 12 or 17 seconds in total, respectively. It discards the recording after analysis.
3. Choose a source and click **开始双响** (Start). For the first run, **本地音乐** (Local music) is the simplest way to try a song. Click **停止** (Stop) before switching devices or sources.

## Three speakers

Stop playback before changing the count. On first launch three active Bluetooth devices bring up the trio layout. The app remembers the last valid layout and stores pair and trio settings separately. A new trio inherits A/B timing and starts at no more than 35% master volume. C starts at 35% or 18% when its device level is at least 80%. Calibrate again with all three connected.

**听节拍** plays A, B and C in sequence, then all together. Swap A/B or B/C to move devices between roles. Volume and EQ follow the device. **三箱同播** sends stereo to all three. **左 + 右 + 中置** adds a center speaker playing the mono average at half amplitude. **2.1 左右 + 低音** sends natural left and right to A/B and bass below about 175 Hz to C. Both mixes use a stereo source. Select each role manually for other arrangements.

B and C have separate timing sliders relative to A. Move right if that speaker is early. Switch to two speakers if the adapter cannot sustain three streams.

## Play audio from a browser or another app

Choose **系统声音** (System audio). The output at the top right is the relay. It must differ from all speakers. TwinBeat restores your last selection and otherwise prefers standard CABLE Input. If CABLE Input or VoiceMeeter is available, skip setup.

1. Extract the full ZIP and keep **drivers** next to the EXE. Stop the relay and click **安装中转驱动** (Install relay driver). Choose just one package. **已识别** means the device is already available. If an installed device is missing, check Windows for disabled outputs first.
2. For simple playback choose **VB-CABLE**. Click **打开安装器** (Open installer), approve the administrator prompt, review the terms and click **Install Driver**. Cancel if you see **Remove Driver**. For extra mixing or routing, choose **VoiceMeeter Standard** instead and follow its installer. Keep any existing VoiceMeeter edition.
3. Save your work and restart Windows manually. Open TwinBeat, click **刷新设备** and select **CABLE Input** or **VoiceMeeter Input** to match your choice. Saved inputs such as VAIO3 can stay selected. Disable duplicate monitoring in your mixer.
4. If other apps are silent, restore your usual Windows output. You can play local files without administrator rights. To uninstall, stop playback, follow the vendor’s instructions and restart Windows.

VB-Audio’s [VB-CABLE](https://www.vb-cable.com/) and [VoiceMeeter Standard](https://www.voicemeeter.com/) are included as separate, original ZIP files. Both are donationware. [Contributions and license purchases are welcome](https://vb-audio.com/Services/licensing.htm).

If you choose a physical output, it may play audibly as an additional speaker. Set the player to follow the Windows default output.

TwinBeat temporarily changes the default media output. For a virtual relay it starts at the lower of the original and relay levels. The Windows volume indicator now belongs to the relay. Hardware volume stays unchanged. Stop playback or quit TwinBeat to restore the former output. If you chose a different output manually, TwinBeat leaves your choice in place.

## Startup and closing

Open **设置** (Settings) in the upper right. Both options start off and apply immediately to both speaker layouts.

- **开机自启动** (Start at sign-in) starts TwinBeat in the current user's notification area. It waits until you open the window to look for speakers and does not start playback, change outputs or use the microphone at sign-in.
- **关闭窗口时最小化到托盘** (Close to tray) keeps the relay or local music playing when you click × or press Alt+F4. Microphone checks, calibration and test beats stop. With this option off, closing the window quits TwinBeat.

Click the tray icon or run TwinBeat.exe again to restore the window. Check the hidden icons if needed. Right-click the tray icon or open Settings and choose **退出双响** (Quit) to stop playback and exit.

Startup uses the current executable path. Turn it off before moving, upgrading or deleting the app. Enable it again from the new folder. If TwinBeat does not start at sign-in, check **Windows Settings → Apps → Startup**.

## Check the microphone and calibrate

With playback stopped, open **自动校准** and select an input. Manual selections are remembered. A disconnected selection stays empty until you reconnect and refresh or pick another input. Bluetooth microphones can put a headset into call mode.

Click **检测输入** (Test input) and speak softly. The peak meter displays dBFS. Red means near full scale. This check plays no sound and stops after 15 seconds. Check Windows microphone permissions and mute if there is no signal.

Pause other audio, then click **开始双箱校准** or **开始三箱校准**. Speakers take turns for two rounds of timing and level checks. Missing sweeps or unstable readings trigger two more rounds without restarting playback. The last round must agree on timing with an earlier complete round. Each speaker plays a bass sweep just once at the end. The table shows added delay, balance attenuation and bass relative to A. Missing readings show **未测**. If a sweep is missing the app identifies the speaker when possible. Stopping or a failed run retains prior settings. If only levels remain unstable, timing and bass readings update while the previous balance is retained.

## Track changes

TwinBeat tracks output clocks and render queues continuously. A Windows media session update or a clear silent gap triggers two seconds of closer tracking. A notification alone never restarts a speaker. No track titles, artist names, artwork or background microphone input are required. Clock tracking continues without media notifications.

**软件时差** (Software skew) estimates the largest difference between Windows playback positions after removing intentional delays. It excludes internal speaker latency. TwinBeat adjusts playback rates gradually and uses silent gaps or short crossfades for larger corrections. The relay reserves about 20 ms more headroom, which may increase video latency. If echoes remain, click **重新同步** (Resync) to reset the queues together. Audio may pause briefly. Recalibrate if physical latency changed.

## Choose the sound

The 2.1 preset uses a phase-matched fourth-order crossover at 175 Hz. The mains retain some bass and return to full range when you set the bass speaker volume to zero. With auto balance on, measured bass and midrange levels can lower the bass output by up to an additional 6 dB.

Recalibrate in a quiet room to measure low-frequency timing. The existing bass sweep supplies the measurement. Consistent readings across multiple frequencies allow up to ±2 ms of extra correction on the bass speaker, leaving manual delay sliders unchanged. Hover over its bass reading in the calibration table for the extra corrections. Disabling auto balance removes these corrections and keeps the crossover.

| Control | What to expect |
| --- | --- |
| 双箱同播 | Full stereo on each speaker. Useful when people sit in different parts of a room. |
| 左右立体声 | A favors left and B favors right. Each includes 12% of the opposite channel. Choose 仅左声道 and 仅右声道 for strict separation. |
| 互换音箱 | Exchange speaker assignments while keeping each physical device's EQ, level and timing correction. |
| 主箱 + 低音 | The main speaker keeps some bass. The second reinforces frequencies below roughly 175 Hz. B handles bass unless calibration finds A noticeably stronger in that band. |
| 自动平衡 | On by default. Reduces the louder side by up to 6 dB using the measured midrange difference. Before calibration, the device-level estimate is capped at 3 dB. |
| 总音量 | Changes all outputs together. Use the individual volume and tone controls only for fine tuning. |
| 歌曲均衡 | Off by default. Estimates loudness from at least six seconds of active audio and a rolling average of roughly 30 seconds. All speakers share the same adjustment, from −4 to +2.5 dB. A quiet gap of about 1.25 seconds resets the estimate. Track boundaries are approximate. |
| 同步微调 | Delay the earlier speaker. Move left for A, right for B. Arrow keys step by 1 ms. Double-click to reset the offset. |
| 重置 | Restores playback mode and tone and volume defaults. Keeps calibration. |

## Troubleshooting and privacy

- **No meters** — Confirm that the player uses the default output, then restart playback. Exclusive-mode, protected or explicitly routed audio may not be available to loopback capture.
- **Missing speaker** — Reconnect it in Windows and refresh. A previously saved slot stays empty until you reconnect or select a replacement. Recalibrate after changes to placement, hardware volume or Bluetooth latency.
- **Weak bass** — Small drivers may have limited low-frequency output. Try dual playback with a mild bass boost. The crossover cannot extend the speaker's physical range.
- **Echo or dropouts** — Check duplicate monitoring first. Try manual timing and move the speakers closer to the PC. Multiple Bluetooth streams depend on the adapter and drivers. Audio may still lag behind video even when the speakers are aligned.
- **No sound after a crash** — Reopen TwinBeat to attempt recovery, or choose your speaker in Windows Settings → System → Sound → Output.

The app saves device identifiers, tuning and temporary recovery data under `%LOCALAPPDATA%\TwinBeat`. Do not share those files in public issues. Only an explicit input check or calibration starts microphone capture. No recording is written to disk or uploaded.

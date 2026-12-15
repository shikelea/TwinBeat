<div align="center">

# 双响 · TwinBeat

**Windows 多音箱同步播放工具**

用两台或三台音箱播放同一首歌。自动校准时差和音量，用一个滑块控制全部音箱。

[**下载 Windows x64 版**](https://github.com/shikelea/TwinBeat/releases/latest)　·　[使用指南](docs/guide.md)　·　[English](README.en.md)

[![Windows 构建](https://github.com/shikelea/TwinBeat/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/shikelea/TwinBeat/actions/workflows/windows.yml)
[![最新版本](https://img.shields.io/github/v/release/shikelea/TwinBeat?color=2455E6)](https://github.com/shikelea/TwinBeat/releases)
[![AGPL-3.0-only](https://img.shields.io/badge/license-AGPL--3.0--only-146B50)](LICENSE)

<img src="docs/trio.png" width="950" alt="双响三箱模式，A 和 B 分置左右，C 补低音，下方分别调节 B 和 C 的延迟">

</div>

把两台音箱放在桌面左右，第三台放在中间补人声，或用它加强低音。双响支持混用不同品牌的蓝牙、有线和 USB 音箱，前提是 Windows 能同时向它们输出声音。

## 第一次使用

以下说明对应开发版，支持 Windows 10 1809 及以上版本的 x64 系统。已发布版本的功能以对应的发布说明为准。

从 [Releases](https://github.com/shikelea/TwinBeat/releases/latest) 下载文件名以 `win-x64.zip` 结尾的压缩包，完整解压，保留 `drivers` 文件夹。双击 `TwinBeat.exe`，连接音箱并调低音量。选 **2 台** 或 **3 台**，点 **刷新设备**，逐一确认每台音箱。免安装版包含 .NET 运行时，双响本身尚未签名。

| 想听什么 | 怎么开始 |
| --- | --- |
| 电脑里的音乐文件 | 选 **本地音乐**，打开歌曲，点 **开始双响**。无需中转驱动。 |
| 汽水音乐、浏览器或游戏 | 选 **系统声音**。右上角已有 CABLE Input 或 VoiceMeeter 时，点 **开始双响**，然后在原软件里播放。 |
| 第一次用系统声音，电脑没有虚拟声卡 | 点 **安装中转驱动**，选择下方任意一种。完成安装后手动重启电脑，刷新设备并选中对应输入。 |

转播系统声音时，请让播放器跟随系统默认输出。双响会临时切换默认输出，停止时尝试还原。

在右上角 **设置** 中，可分别开启 **开机自启动** 和 **关闭窗口时最小化到托盘**。两项默认关闭。登录后双响只在托盘待命。开启关闭到托盘后，点 × 音乐继续播放，单击托盘图标恢复窗口，右键可退出。详见[启动与关闭](docs/guide.md#启动与关闭)。

**从旧版升级**时，先停止转播并退出旧版，再把新版解压到新文件夹运行。已有双箱设置会保留。首次加入第三台时，建议重新校准。

### 中转驱动选哪个？

| 需求 | 选择 | 重启后选用 |
| --- | --- | --- |
| 只想把系统声音送到多台音箱 | [VB-CABLE](https://www.vb-cable.com/) · 推荐 | CABLE Input |
| 还需要虚拟调音台来混音、分配音源 | [VoiceMeeter Standard](https://www.voicemeeter.com/) | VoiceMeeter Input |

两款都是 VB-Audio 的捐赠软件，欢迎[支持作者或购买许可](https://vb-audio.com/Services/licensing.htm)。集成包保留两款软件的原始 ZIP，可离线安装。双响会校验所选安装包，确认后才打开官方安装器。已有可用中转时无需重复安装。

<details>
<summary>查看中转驱动选择界面</summary>

![选择 VB-CABLE 或 VoiceMeeter 标准版](docs/setup.png)

</details>

## 校准多台音箱

停止转播并暂停音乐，把麦克风放在听音位置。打开 **自动校准**，选择麦克风，点 **检测输入** 确认电平会动。点击 **开始双箱校准** 或 **开始三箱校准**，保持安静直到测量完成。

| 音箱数量 | 默认两轮 | 自动补到四轮 |
| --- | --- | --- |
| 2 台 | 约 8 秒 | 约 12 秒 |
| 3 台 | 约 11 秒 | 约 17 秒 |

测试音缺失、时差或音量不稳定时，双响会自动补测。每台音箱最后只测一次低音。四轮后时差仍无法确认时，保留原设置。若只有音量不稳定，保留原有音量平衡。

<details>
<summary>查看麦克风选择与校准界面</summary>

![多音箱校准面板，显示麦克风、输入电平和每台音箱的补偿](docs/calibration.png)

</details>

## 三台音箱怎么摆？

选 **3 台** 后点 **听节拍**。先按 A、B、C 顺序各响一声，随后一起响。按 **A / B** 或 **B / C** 可以交换设备，双箱和三箱设置分别保存。

| 预设 | A 和 B | C |
| --- | --- | --- |
| 三箱同播 | 各自播放完整音乐 | 同样播放完整音乐 |
| 左 + 右 + 中置 | 左、右各一台 | 放中间，以较低音量补充共同声像 |
| 2.1 左右 + 低音 | 左、右各一台 | 放低音表现好的音箱，补强约 175 Hz 以下的低频 |

2.1 模式下，左右箱和低音箱使用相位匹配的分频器。开启自动平衡后，双响还会参考低频实测结果控制低音箱增益。旧校准仍可用，重新校准可测低频时差。每台可单独改声道、音量和音色。以 A 为基准，B 和 C 各有一条延迟滑块。部分蓝牙适配器难以维持三路连接，出现断续时可以切回双箱。

## 两台音箱怎么听？

| 听音场景 | 选择 | 实际效果 |
| --- | --- | --- |
| 朋友在房间里走动 | 双箱同播 | 两边都播放完整的音乐 |
| 坐在两台音箱中间 | 左右立体声 | A 偏左、B 偏右。想要完全分离，可分别选「仅左声道」和「仅右声道」 |
| 一台人声清楚，另一台鼓点更有力 | 主箱 + 低音 | 主箱保留部分低频，另一台补强约 175 Hz 以下的声音。校准结果可帮助选择低音箱 |

**自动平衡**处理各台音箱之间的响度差。校准后，日常调 **总音量** 就能保留各台的相对音量。**歌曲均衡**处理曲目之间的响度差，默认关闭，适合音量忽大忽小的歌单。

## 使用边界与隐私

- 多路蓝牙的稳定性取决于适配器、驱动和音箱。重新连接后时差可能改变。看视频时，即使各台音箱同步，也可能存在画面与声音的延迟。
- 系统转播持续比较播放时钟和缓冲队列。支持 Windows 媒体会话的播放器更新曲目信息时会触发复查，游戏背景声不会阻止复查。双响不读取歌曲名称。底部的 **软件时差** 不含音箱内部延迟。仍听到回声时，点 **重新同步** 或重新校准。
- 仅在点击检测输入或开始校准后短暂使用麦克风。录音在内存中分析，不写入磁盘或上传。设备标识、调音设置和临时恢复信息保存在 `%LOCALAPPDATA%\TwinBeat`。
- 若意外退出后没有声音，重新打开双响，或在 **Windows 设置 → 系统 → 声音 → 输出** 选回扬声器。更多问题见[使用指南](docs/guide.md)。

## 从源码构建

在 Windows x64 上安装 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) 和 PowerShell 7，在仓库根目录执行以下命令。

~~~powershell
git clone https://github.com/shikelea/TwinBeat.git
cd TwinBeat
pwsh -File ./scripts/build.ps1
~~~

打包时从 VB-Audio 官网获取两款标准版原包并校验 SHA-256。也可提前将 `VBCABLE_Driver_Pack46.zip` 和 `VoicemeeterSetup_v1130.zip` 放进 `artifacts/`。构建脚本锁定 NuGet 依赖，运行合成音频测试和界面检查，最后在 `artifacts/` 生成免安装 ZIP 与 SHA-256 文件。日常开发可直接运行 `dotnet run --project src/TwinBeat.csproj`。

[贡献指南](CONTRIBUTING.md) · [测试规范](docs/testing.md) · [验收清单](docs/acceptance.md) · [AI 协作规范](AGENTS.md) · [反馈问题](https://github.com/shikelea/TwinBeat/issues/new)

## 许可证

双响采用 [GNU Affero General Public License v3.0 only](LICENSE)（`AGPL-3.0-only`）。第三方组件保留各自的许可证，详见 [NOTICE.md](NOTICE.md)。

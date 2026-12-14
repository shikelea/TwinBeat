<div align="center">

# 双响 · TwinBeat

**两台音箱，一起听歌。**

让 Windows 同时向两台音箱播放音乐，校准时间差和音量后，用一个滑块控制两台。

[**下载 Windows x64 版**](https://github.com/shikelea/TwinBeat/releases/latest)　·　[使用指南](docs/guide.md)　·　[English](README.en.md)

[![Windows 构建](https://github.com/shikelea/TwinBeat/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/shikelea/TwinBeat/actions/workflows/windows.yml)
[![最新版本](https://img.shields.io/github/v/release/shikelea/TwinBeat?color=2455E6)](https://github.com/shikelea/TwinBeat/releases)
[![AGPL-3.0-only](https://img.shields.io/badge/license-AGPL--3.0--only-146B50)](LICENSE)

<img src="docs/twinbeat.png" width="730" alt="双响主窗口，两台蓝牙音箱分置左右声道，下方可调总音量与延迟">

</div>

书桌上有一台小音箱，书架上还有另一台。把它们分别连上电脑，双响就能把同一首歌送到两边。两台音箱可以来自不同品牌，也可以混用蓝牙、有线或 USB 输出。只要 Windows 能同时驱动它们，就可以试试。

## 第一次使用

从 [Releases](https://github.com/shikelea/TwinBeat/releases/latest) 下载 **win-x64.zip**，完整解压，保留 `drivers` 文件夹。双击 `TwinBeat.exe`，连接两台音箱，调低音量，点 **刷新设备**，确认 A 和 B 各选了一台。免安装版包含 .NET 运行时，双响本身尚未签名。

| 想听什么 | 怎么开始 |
| --- | --- |
| 电脑里的音乐文件 | 选 **本地音乐**，打开歌曲，点 **开始双响**。无需中转驱动。 |
| 汽水音乐、浏览器或游戏 | 选 **系统声音**。右上角已有 CABLE Input 或 VoiceMeeter 时，点 **开始双响**，然后在原软件里播放。 |
| 第一次用系统声音，电脑没有虚拟声卡 | 点 **安装中转驱动**，确认管理员提示，在官方安装器中选择 **Install Driver**。重启电脑后再打开双响，确认右上角选中 **CABLE Input**。 |

播放器请保持「系统默认输出」。双响会临时更改 Windows 默认输出，停止时尝试还原。若听到回声，停止播放，把麦克风放在听音位置，点 **自动校准**，保持安静约 7 秒。

随包附上 VB-Audio 的 [VB-CABLE](https://www.vb-cable.com/) 标准版原始压缩包，可离线安装。它是独立的捐赠软件，欢迎[支持作者或购买许可](https://vb-audio.com/Services/licensing.htm)。双响不会自动安装驱动或重启电脑。

## 你想怎么听？

| 听音场景 | 选择 | 实际效果 |
| --- | --- | --- |
| 朋友在房间里走动 | 双箱同播 | 两边都播放完整的音乐 |
| 坐在两台音箱中间 | 左右立体声 | A 偏左、B 偏右。想要完全分离，可分别选「仅左声道」和「仅右声道」 |
| 一台人声清楚，另一台鼓点更有力 | 主箱 + 低音 | 主箱保留部分低频，另一台补强约 175 Hz 以下的声音。校准结果可帮助选择低音箱 |

**自动平衡**处理两台音箱之间的响度差。校准后，日常调 **总音量** 就能保留两边的相对音量。**歌曲均衡**处理曲目之间的响度差，默认关闭，适合音量忽大忽小的歌单。

## 使用边界与隐私

- 两路蓝牙的稳定性取决于适配器、驱动和音箱。重新连接后时差可能改变。看视频时，即使两台音箱同步，也可能存在画面与声音的延迟。
- 自动校准只在确认后短暂使用麦克风。录音在内存中分析，不写入磁盘或上传。设备标识、调音设置和临时恢复信息保存在 `%LOCALAPPDATA%\TwinBeat`。
- 若意外退出后没有声音，重新打开双响，或在 **Windows 设置 → 系统 → 声音 → 输出** 选回扬声器。更多问题见[使用指南](docs/guide.md)。

## 从源码构建

在 Windows x64 上安装 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) 和 PowerShell 7，在仓库根目录执行以下命令。

~~~powershell
git clone https://github.com/shikelea/TwinBeat.git
cd TwinBeat
pwsh -File ./scripts/build.ps1
~~~

打包时从 VB-Audio 官网获取标准版驱动包并校验 SHA-256，可提前放入 `artifacts/VBCABLE_Driver_Pack46.zip`。构建脚本锁定 NuGet 依赖，运行合成音频测试和界面检查，最后在 `artifacts/` 生成免安装 ZIP 与 SHA-256 文件。日常开发可直接运行 `dotnet run --project src/TwinBeat.csproj`。

[贡献指南](CONTRIBUTING.md) · [测试规范](docs/testing.md) · [验收清单](docs/acceptance.md) · [AI 协作规范](AGENTS.md) · [反馈问题](https://github.com/shikelea/TwinBeat/issues/new)

## 许可证

双响采用 [GNU Affero General Public License v3.0 only](LICENSE)（`AGPL-3.0-only`）。第三方组件保留各自的许可证，详见 [NOTICE.md](NOTICE.md)。

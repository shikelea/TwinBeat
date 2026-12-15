# 测试规范 · Testing

[验收规范](acceptance.md) · [开发入口](../README.md) · [English summary](#english)

## 测试环境与分层

使用 Windows x64、PowerShell 7 和兼容 `global.json` 的 .NET 8 SDK。所有命令从仓库根目录运行。默认检查不读取音箱配置、不启用麦克风，也不切换系统输出。

| 层级 | 入口 | 适用范围 | 通过条件 |
| --- | --- | --- | --- |
| T1 信号与状态 | `--verify` | 混音、分频、时序、音量、设备选择 | 程序退出码为 0，`checks.txt` 每个用例均为 PASS |
| T2 界面 | `--preview` | 预设、互换、重置、禁用状态、重复选择 | 退出码为 0，生成可读的 `preview.png`，控件断言通过 |
| T3 硬件静音 | `--silent-test` | 两台已连接的蓝牙音箱与已识别的虚拟中转 | T1 通过，采集和两路写入均超过 48,000 帧，输出电平为零，本地单声道文件能解码，默认输出不变 |
| T4 实际听音 | [验收表](acceptance.md) | 发声、测量、重连、恢复 | 在获得授权的环境下记录现象，列出设备类别和限制 |

### 三箱回归

- T1 覆盖三路相对延迟、中心声道幅度、补偿上限、两轮校准与自动补到四轮、C 缺测拒绝和逐台节拍。
- T2 同时生成 preview.png 和 preview3.png。验证数量切换、重复设备、预设、互换后基准换算、双箱与三箱配置隔离和播放中禁用设备选择。
- T3 如检测到第三台蓝牙音箱，额外验证三路同时静音写入，各路和中转超过 144,000 帧。只有两台时标明三箱实机未测。

### 麦克风与切歌

- T1 验证输入选择、失联、dBFS 边界、缓冲清除、缺测位置和 12 次切歌。区分短休止、低电平段、较长静音。用三个不同排队深度和已知延迟的输出检查新曲首拍相对位置。以平滑后达到 6 ms 且持续 350 ms 的进度差触发时钟纠偏，避免单次调度抖动反复纠偏。模拟 200 ms 间隙及 0、290、195 ms 三路延迟，某一路在新曲起音时队列已满，下一次补写 20 ms。旧曲尾音应完整，扣除校准延迟后，模拟首拍偏差应小于 48 帧（1 ms）。另测长间隙无自动重启及手动重置。
- T2 生成 preview-mic.png，用示例设备验证输入切换、结果表和播放时的重新同步入口。T3 对三路静音流触发一次缓冲重置。T4 按 A16、A17 实测，合成数据不能代替真实自动切歌。
- T1 补测 90 ms 间隙、持续混入游戏声音、无间隙媒体通知和驱动时间戳异常。媒体更新只触发 2 秒复查，期间持续偏差确认时间缩短到 180 ms。播放时钟阶跃须经至少三次读数、至少 25 ms 以及队列方向确认。注入 5、15、35 ms 偏差，1 秒内须回到 1 ms 内，持续信号不得被静音。系统转播按最长输出缓冲加 35 ms 留余量。
- 2.1 预设在等增益、无额外时差下测 63、100、140、165、175、200、250 Hz。主箱与低音箱输出的内积应为正，三路相加与原双箱同相参考的幅度差不超过 1 dB。单独验证低音额外衰减上限 6 dB、迟到 1 ms 的低音测试信号、反相拒绝和关闭自动平衡。实机听感另按 A22 验收。

### 启动与托盘

T1 检查含中文、空格的自启动路径和默认关闭行为。T2 生成 preview-settings.png，覆盖设置开关、后台转播、显式退出和停止麦克风。预览不得创建托盘、访问用户配置或写入 Windows 启动项。按 A20、A21 在隔离环境测试登录、唤回和退出，注明是否实际注销重登。

### 驱动包校验

打包脚本从 VB-Audio 官方获取标准包，或使用 artifacts 中的同名缓存。对发行 EXE 分别运行 **--verify-cable** 和 **--verify-voicemeeter**，校验各自的 ZIP 长度和固定 SHA-256，在独立临时目录解压并确认对应安装器存在。VB-CABLE 还检查 readme.txt。T2 的 preview-setup.png 展示两个安装选项。退出码 0 为通过。将包复制到临时测试目录，更改一个字节或移走 ZIP 后必须返回非零。此检查不请求提权、不安装、不访问音频设备。安装、取消和重启按 A11–A13 和 A19 单独实测。更新版本时复核来源、许可、安装器和驱动目录签名，同步更新 RelaySetup.cs、打包脚本和 NOTICE.md。

### 本地快速检查

~~~powershell
dotnet restore src/TwinBeat.csproj --locked-mode
dotnet build src/TwinBeat.csproj -c Release --no-restore
$dll = 'src/bin/Release/net8.0-windows10.0.26100.0/win-x64/TwinBeat.dll'
dotnet $dll --verify
if ($LASTEXITCODE) { throw 'Signal checks failed' }
Get-Content checks.txt
dotnet $dll --preview
if ($LASTEXITCODE) { throw 'UI checks failed' }
~~~

### 用最终 EXE 验证

~~~powershell
pwsh -File ./scripts/build.ps1
# 仅在具备两台蓝牙音箱及虚拟输出的 Windows 实机运行下一行
pwsh -File ./scripts/build.ps1 -Hardware
~~~

脚本对同一份 EXE 执行 T1 和 T2。`-Hardware` 额外执行 T3，其中重复执行 T1。不要把同一用例重复计数。报告和预览在 `artifacts/`，失败时查看本次运行子目录中的 `checks.txt` 或 `preview-error.txt`。检查失败时不发布旧 ZIP。

## 回归用例设计

- **音量与声像**。用同相居中信号跑多档总音量及零音量。测试左右不对称的 ±6 dB 补偿，正常段与峰值限幅后都检查比例。纯左输入要验证严格分离和自然声道 88∶12 的差别。
- **滤波与切换**。分别输入 40、140、300、1000 Hz 测信号能量。覆盖低音增强、主箱低频保留、频带外衰减。离开低音模式后再用静音切回，确认没有残留脉冲。
- **时序与校准**。用固定随机种子叠加噪声，覆盖正、负、零时差、环形缓存回绕、左右频响不同。纯静音、无关噪声或重复测量偏差过大时应拒绝无效校准。新增边界用例应记录输入帧数、单位和容差依据。
- **自动补测**。用两轮录音的有效片段判定是否补测。模拟三箱启动时 C 延迟从 574 ms 降至 554 ms，随后稳定在 537 和 539 ms。验证双箱和三箱在后台判断稍慢时保持静音，低音只播放一遍。最后一轮须有另一轮完整数据印证，单箱延迟变化不超过 12 ms，相对 A 的时差变化不超过 6 ms，补偿范围为 ±500 ms。相对音量变化超过 4 dB 时保留已有平衡。
- **状态与恢复**。覆盖设备掉线、顺序反转、中转初始音量较低、用户静音以及保留校准。真实 COM 默认输出切换单独执行 T4。
- **长时间运行**。改动缓冲或时钟时额外做至少 30 分钟连续播放，记录开始、结束时的偏移及断流情况。记录蓝牙重连次数。此项不包含在自动测试中。

## 变更与证据

代码改动跑 T1、T2。设备、线程、时钟或声音路径变更补 T3 和相关 T4。仅文档改动检查链接、示例命令、两种语言的一致性与截图隐私。失败先保留脱敏的断言与重现步骤，修复后重跑受影响用例。修改判据须解释原因，禁止用放宽阈值掩盖回归。

## English

Run `pwsh -File ./scripts/build.ps1` on Windows x64 for deterministic signal and UI checks. Use `-Hardware` only with two Bluetooth outputs and a virtual relay. This second run repeats synthetic tests and adds silent I/O. Keep hardware results distinct from measurements made with a microphone. The [acceptance checklist](acceptance.md) covers listening tests, device recovery and packaging.

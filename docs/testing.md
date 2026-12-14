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

### 驱动包校验

打包脚本从 VB-Audio 官方获取标准包，或使用 artifacts 中的同名缓存。对发行 EXE 运行 **--verify-cable**，校验 ZIP 长度和固定 SHA-256，在独立临时目录解压并确认 x64 安装器和原始许可存在。退出码 0 为通过。将包复制到临时测试目录，更改一个字节或移走 ZIP 后必须返回非零。此检查不请求提权、不安装、不访问音频设备。安装、取消和重启按 A11–A13 单独实测。更新版本时复核来源、许可、安装器和驱动目录签名，同步更新 CableSetup.cs、打包脚本和 NOTICE.md。

### 本地快速检查

~~~powershell
dotnet restore src/TwinBeat.csproj --locked-mode
dotnet build src/TwinBeat.csproj -c Release --no-restore
$dll = 'src/bin/Release/net8.0-windows/win-x64/TwinBeat.dll'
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
- **状态与恢复**。覆盖设备掉线、顺序反转、中转初始音量较低、用户静音以及保留校准。真实 COM 默认输出切换单独执行 T4。
- **长时间运行**。改动缓冲或时钟时额外做至少 30 分钟连续播放，记录开始、结束时的偏移及断流情况。记录蓝牙重连次数。此项不包含在自动测试中。

## 变更与证据

代码改动跑 T1、T2。设备、线程、时钟或声音路径变更补 T3 和相关 T4。仅文档改动检查链接、示例命令、两种语言的一致性与截图隐私。失败先保留脱敏的断言与重现步骤，修复后重跑受影响用例。修改判据须解释原因，禁止用放宽阈值掩盖回归。

## English

Run `pwsh -File ./scripts/build.ps1` on Windows x64 for deterministic signal and UI checks. Use `-Hardware` only with two Bluetooth outputs and a virtual relay. This second run repeats synthetic tests and adds silent I/O. Keep hardware results distinct from measurements made with a microphone. The [acceptance checklist](acceptance.md) covers listening tests, device recovery and packaging.

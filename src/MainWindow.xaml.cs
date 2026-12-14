// SPDX-License-Identifier: AGPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using NAudio.CoreAudioApi;
using static TwinBeat.Speaker;

namespace TwinBeat;

record Preferences(string? A, string? B, string? Bridge, Mix First, Mix Second, int Offset, bool Auto = true, double? MeasuredDb = null, int Version = 0, int Group = 55, double? BassDb = null, bool Normalize = false);

public partial class MainWindow : Window
{
    readonly Speaker a, b;
    readonly DispatcherTimer meter = new() { Interval = TimeSpan.FromMilliseconds(55) };
    readonly DispatcherTimer saveTimer = new() { Interval = TimeSpan.FromMilliseconds(650) };
    bool checking;
    Engine? active;
    bool changing = true, local, closing;
    bool auto = true;
    double? measuredDb, bassDb;
    bool normalize;
    string file = "";
    Device[] devices = [];
    Device? Relay => Bridge.SelectedItem as Device;
    internal void ResumeSystem()
    {
        if (Start.IsEnabled && Relay is { Virtual: true } && a.Selected is { Bluetooth: true } && b.Selected is { Bluetooth: true })
            Play(Source.System, Relay.Id);
    }
    internal void CheckControls()
    {
        checking = true;
        saveTimer.Stop();
        if (a.Selected == null || b.Selected == null || Relay == null || InstallCable.Visibility != Visibility.Collapsed) throw new Exception("Preview devices");
        var before = Current;
        void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Click(Stereo);
        if (Current.First.Mode != Channel.SoftLeft || Current.Second.Mode != Channel.SoftRight) throw new Exception("Stereo");
        Click(AutoLevel);
        if (Current.Auto == before.Auto) throw new Exception("Auto level");
        Click(Low);
        if (!IsLow) throw new Exception("Bass");
        var values = Current; GroupVolume.Value = 35; Click(Songs);
        if (Current.First != values.First || Current.Second != values.Second || Current.Normalize == values.Normalize) throw new Exception("Group volume");
        a.Volume.Value = 43; b.Volume.Value = 62; a.Bass.Value = 3;
        Offset.Value = -67; Click(Swap);
        if (Current.Offset != 67 || Current.A != before.B || Current.B != before.A || Current.First.Volume != 62 || Current.Second.Bass != 3 || Current.Second.Volume != 43) throw new Exception("Swap");
        Click(ResetButton);
        if (Current.First != new Mix() || Current.Second != new Mix() || Current.Offset != 67 || Current.MeasuredDb != -before.MeasuredDb) throw new Exception("Reset must preserve calibration");
        Busy(true);
        if (a.Endpoint.IsEnabled || Test.IsEnabled || !Start.IsEnabled) throw new Exception("Busy");
        Busy(false);
        b.Endpoint.SelectedItem = a.Selected;
        if (Start.IsEnabled) throw new Exception("Duplicate");
        b.Endpoint.SelectedItem = devices.First(d => d.Bluetooth && d != a.Selected);
        devices = devices.Where(d => d.Bluetooth).ToArray();
        UpdateBridge(null); Change();
        if (InstallCable.Visibility != Visibility.Visible || Start.IsEnabled || !Test.IsEnabled) throw new Exception("Relay setup");
        local = true; Change();
        if (InstallCable.Visibility != Visibility.Collapsed || Browse.Visibility != Visibility.Visible) throw new Exception("Local mode");
    }
    Preferences Current => new(a.Selected?.Id ?? oldA, b.Selected?.Id ?? oldB, Relay?.Id, a.Settings(), b.Settings(), (int)Offset.Value, auto, measuredDb, 2, (int)GroupVolume.Value, bassDb, normalize);
    void SaveSettings()
    {
        saveTimer.Stop();
        var prefs = Current;
        if (checking || prefs.A == prefs.B || prefs.A == null || prefs.B == null || a.Selected == null || b.Selected == null) return;
        try { Storage.Save("settings.json", prefs); }
        catch (Exception ex) { ShowStatus("设置保存失败", ex.Message); }
    }
    bool IsLow => (a.Mode.SelectedIndex, b.Mode.SelectedIndex) is (5, 4) or (4, 5);

    public MainWindow(bool preview = false)
    {
        checking = preview;
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height - 12);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width - 12);
        a = new Speaker(CardA, "A", "#3062E8", "#E6EDFF", Change);
        b = new Speaker(CardB, "B", "#EA7732", "#FFF0E4", Change);
        Offset.MouseDoubleClick += (_, _) => Offset.Value = 0;
        meter.Tick += (_, _) =>
        {
            a.Level(active?.LevelA ?? 0); b.Level(active?.LevelB ?? 0);
            if (active is { Master: >= 0 } p)
            {
                string level = auto ? $"{(measuredDb == null ? "估算" : "实测")}平衡  {(p.Correction > 0 ? "B" : "A")} −{Math.Abs(p.Correction):0.0} dB" : "手动平衡";
                Detail.Text = $"中转音量 {p.Master:P0}   ·   {level}   ·   可用键盘音量键调节";
                Detail.ToolTip = "Windows 音量键调节中转设备。两台音箱的硬件音量保持不变。";
            }
        };
        // The documentation preview must never disclose the machine's devices or preferences.
        var saved = preview ? new Preferences("a", "b", "relay",
            new Mix(Channel.SoftLeft), new Mix(Channel.SoftRight), 24, MeasuredDb: 2.5, Version: 2)
            : Storage.Load<Preferences>("settings.json");
        if (saved?.First != null && saved.Second != null)
        {
            a.Apply(saved.First); b.Apply(saved.Second); Offset.Value = saved.Offset;
            auto = saved.Version == 0 || saved.Auto;
            measuredDb = saved.MeasuredDb;
            bassDb = saved.BassDb; normalize = saved.Normalize;
            GroupVolume.Value = saved.Version < 2 ? 55 : saved.Group;
            if (saved.Version == 0 && saved.First.Mode == Channel.Left && saved.Second.Mode == Channel.Right)
            { a.Mode.SelectedIndex = 6; b.Mode.SelectedIndex = 7; }
        }
        saveTimer.Tick += (_, _) => SaveSettings();
        Scan(saved);
        Closing += (_, e) =>
        {
            if (active != null) { closing = true; e.Cancel = true; Stop(); return; }
            SaveSettings();
        };
    }

    void Scan(Preferences? saved)
    {
        changing = true;
        try
        {
            devices = checking ? [new("a", "书桌音箱", true, false), new("b", "书架音箱", true, false),
                new("relay", "CABLE Input (VB-Audio Virtual Cable)", false, true)] : Device.List();
            a.Endpoint.ItemsSource = devices; b.Endpoint.ItemsSource = devices;
            var (first, second) = Device.ResolvePair(devices, saved?.A, saved?.B);
            a.Endpoint.SelectedItem = first; b.Endpoint.SelectedItem = second;
            oldA = first?.Id ?? saved?.A;
            oldB = second?.Id ?? saved?.B;
            UpdateBridge(saved?.Bridge);
        }
        catch (Exception e) { Start.IsEnabled = Test.IsEnabled = Align.IsEnabled = false; ShowStatus("读取设备失败", e.Message); return; }
        finally { changing = false; }
        Change();
    }
    void UpdateBridge(string? desired)
    {
        var options = devices.Where(d => d != a.Selected && d != b.Selected).ToArray();
        Bridge.ItemsSource = options;
        Bridge.SelectedItem = Device.Relay(options, desired);
        Bridge.ToolTip = Relay?.Name ?? "选择一台闲置的音频输出设备作为中转";
        if (Relay == null && options.Length > 0) Bridge.Text = "选择中转设备";
    }
    void Rescan(object s, RoutedEventArgs e) => Scan(Current);
    async void SetupCable(object sender, RoutedEventArgs args)
    {
        if (checking || active != null) return;
        Scan(Current);
        if (devices.Any(d => d.Virtual)) return;
        if (!File.Exists(CableSetup.Package))
        {
            ShowStatus("未找到随包驱动", "请完整解压 GitHub 发布的 win-x64.zip，保留 drivers 文件夹。");
            return;
        }
        if (MessageBox.Show(this, "打开 VB-Audio 的 VB-CABLE 安装程序？\n\n请确认管理员提示，阅读许可后点 Install Driver。安装后需手动重启电脑。若已安装，请取消并在 Windows 启用 CABLE Input。\n\nVB-CABLE 是捐赠软件，欢迎支持原作者。\nwww.vb-cable.com  ·  许可见驱动包 readme.txt", "安装系统声音中转驱动", MessageBoxButton.OKCancel, MessageBoxImage.Information, MessageBoxResult.Cancel) != MessageBoxResult.OK) return;
        IsEnabled = false;
        try
        {
            ShowStatus("正在打开 VB-CABLE 安装程序", "安装完成前请保持此窗口打开。");
            await CableSetup.Launch();
            Scan(Current);
            ShowStatus("安装程序已关闭", "若已安装，请重启电脑，重新打开双响并确认中转为 CABLE Input。");
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
        { ShowStatus("已取消安装", "可切换至「本地音乐」直接播放。"); }
        catch (Exception ex) { ShowStatus("无法打开安装程序", ex.Message); }
        finally { IsEnabled = true; }
    }
    void OpenBluetooth(object s, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo("ms-settings:bluetooth") { UseShellExecute = true }); }
        catch { ShowStatus("打开 Windows 设置", "请在「蓝牙和设备」中连接两台音箱。"); }
    }
    void BridgeChanged(object s, SelectionChangedEventArgs e)
    {
        if (changing) return;
        Bridge.ToolTip = Relay?.Name; Change();
    }
    void Timing(object s, RoutedPropertyChangedEventArgs<double> e) => Change();
    void ChooseSystem(object s, RoutedEventArgs e) { local = false; Change(); }
    void ChooseFile(object s, RoutedEventArgs e) { local = true; Change(); if (file == "") OpenMusic(s, e); }
    void OpenMusic(object s, RoutedEventArgs e)
    {
        OpenFileDialog dialog = new() { Title = "选择音乐", Filter = "音乐文件|*.mp3;*.wav;*.m4a;*.flac;*.aac;*.wma|所有文件|*.*" };
        if (dialog.ShowDialog(this) == true) { file = dialog.FileName; FileLabel.Text = Path.GetFileName(file); Change(); }
    }
    void Preset(object s, RoutedEventArgs e)
    {
        changing = true;
        a.Mode.SelectedIndex = s == Both ? 0 : s == Stereo ? 6 : bassDb < -2 ? 4 : 5;
        b.Mode.SelectedIndex = s == Both ? 0 : s == Stereo ? 7 : bassDb < -2 ? 5 : 4;
        changing = false; Change();
    }
    void ToggleAuto(object s, RoutedEventArgs e) { auto = !auto; Change(); }
    void ToggleSongs(object s, RoutedEventArgs e) { normalize = !normalize; Change(); }
    void Reset(object s, RoutedEventArgs e)
    {
        changing = true;
        a.Apply(new Mix()); b.Apply(new Mix()); auto = true; normalize = false; GroupVolume.Value = 55;
        changing = false; Change();
    }
    void SwapDevices(object s, RoutedEventArgs e)
    {
        changing = true;
        var first = a.Settings(); var second = b.Settings();
        (a.Endpoint.SelectedItem, b.Endpoint.SelectedItem) = (b.Endpoint.SelectedItem, a.Endpoint.SelectedItem);
        a.Apply(second with { Mode = first.Mode }); b.Apply(first with { Mode = second.Mode });
        changing = false; Change();
    }
    static void Select(Button button, bool selected, bool dark = false)
    {
        button.Background = Paint(selected ? (dark ? "#AEF5CB" : "#192331") : (dark ? "#192331" : "#FFFFFF"));
        button.Foreground = Paint(selected ? (dark ? "#192331" : "#FFFFFF") : (dark ? "#CAD3E0" : "#47556A"));
    }
    void ShowStatus(string status, string detail)
    {
        Status.Text = status; Detail.Text = detail;
        Status.ToolTip = status; Detail.ToolTip = detail;
    }
    string? oldA, oldB;
    void Change()
    {
        if (changing) return;
        if (!checking) { saveTimer.Stop(); saveTimer.Start(); }
        if (a.Selected != null && b.Selected != null && a.Selected != b.Selected && (oldA != a.Selected.Id || oldB != b.Selected.Id))
        {
            changing = true;
            if (oldA == b.Selected.Id && oldB == a.Selected.Id)
            {
                Offset.Value = -Offset.Value;
                measuredDb = -measuredDb;
                bassDb = -bassDb;
            }
            else if (oldA != null && oldB != null) { Offset.Value = 0; measuredDb = bassDb = null; }
            oldA = a.Selected?.Id; oldB = b.Selected?.Id;
            UpdateBridge(Relay?.Id);
            changing = false;
        }
        int delay = (int)Offset.Value;
        OffsetLabel.Text = delay == 0 ? "无额外延迟" : $"{(delay < 0 ? "A" : "B")} 晚 {Math.Abs(delay)} ms";
        int x = a.Mode.SelectedIndex, y = b.Mode.SelectedIndex;
        Select(Both, x == 0 && y == 0); Select(Stereo, x == 6 && y == 7); Select(Low, IsLow);
        Select(Songs, normalize); Songs.Content = normalize ? "歌曲均衡 · 开" : "歌曲均衡 · 关";
        GroupLabel.Text = $"{GroupVolume.Value:0}%";
        AutoLevel.Content = auto ? "自动平衡 · 开" : "自动平衡 · 关";
        AutoLevel.Foreground = Paint(auto ? "#12684D" : "#566376");
        AutoLevel.Background = Paint(auto ? "#DDF3EA" : "#FFFFFF");
        Select(FileTab, local, true); Select(SystemTab, !local, true);
        bool offerSetup = !local && !devices.Any(d => d.Virtual);
        InstallCable.Visibility = offerSetup ? Visibility.Visible : Visibility.Collapsed;
        Bridge.Width = offerSetup ? 288 : 440;
        Bridge.Margin = new Thickness(0, 0, offerSetup ? 152 : 0, 0);
        Bridge.Visibility = local || Bridge.Items.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        Browse.Visibility = local ? Visibility.Visible : Visibility.Collapsed;
        Hint.Text = local ? "直接把音乐送到两台音箱，保留 Windows 默认输出。" :
            offerSetup && Relay == null ? "首次转播可安装随包的 VB-CABLE，完成后重启电脑。本地音乐可直接播放。" :
            Relay == null ? "请把虚拟设备留作中转，音箱 A 和 B 选择实际音箱。" :
            Relay.Virtual ? "开始时临时把 Windows 输出切到上方设备，停止后还原。请让播放器跟随系统默认。" :
            "临时切换 Windows 默认输出，停止后还原。中转设备也会发声，请选闲置输出。";
        if (active != null)
        {
            active.A = a.Settings(Math.Max(0, -delay)); active.B = b.Settings(Math.Max(0, delay));
            active.Auto = auto;
            active.Normalize = normalize;
            active.Group = (float)(GroupVolume.Value / 55);
            return;
        }
        bool valid = a.Selected != null && b.Selected != null && a.Selected != b.Selected;
        Swap.IsEnabled = valid;
        Start.IsEnabled = valid && (local ? file != "" : Relay != null);
        Test.IsEnabled = Align.IsEnabled = valid;
        if (!valid) ShowStatus("请选择两台不同的音箱", "连接蓝牙后，点右上角「刷新设备」。");
        else if (!local && Relay == null) ShowStatus("需要一个中转输出", offerSetup ? "点右上角「安装中转驱动」，或手动选择闲置输出。" : "请检查两台音箱和中转设备的选择。");
        else if (local && file == "") ShowStatus("选择一首音乐", "支持 MP3、WAV、FLAC 等系统可解码的格式。");
        else ShowStatus("两台音箱已就绪", IsLow ? $"{(x == 4 ? "A" : "B")} 补强 175 Hz 以下的鼓点，主箱也保留部分低频。" :
            x == 6 && y == 7 ? "A 放左侧，B 放右侧。人声偏向一边时请先自动校准。" : "自动校准可测量音量差和时差。");
    }
    void Busy(bool busy)
    {
        foreach (var control in new Control[] { a.Endpoint, b.Endpoint, Swap, Refresh, Bridge, InstallCable, Browse, FileTab, SystemTab, Test, Align })
            control.IsEnabled = !busy;
        Start.Content = busy ? "■   停止" : "▶   开始双响";
        Start.Background = Paint(busy ? "#B93943" : "#2455E6");
        Start.IsEnabled = true;
        if (busy) meter.Start();
        else { meter.Stop(); a.Level(0); b.Level(0); }
    }
    void Stop()
    {
        if (active != null) active.Stopping = true;
        Start.IsEnabled = false;
    }
    void StartClick(object s, RoutedEventArgs e)
    {
        if (active != null) { Stop(); return; }
        Play(local ? Source.File : Source.System, local ? file : Relay!.Id);
    }
    void TestClick(object s, RoutedEventArgs e) => Play(Source.Click, "");
    void Calibrate(object s, RoutedEventArgs e)
    {
        try
        {
            if (GroupVolume.Value == 0 || a.Volume.Value == 0 || b.Volume.Value == 0)
            {
                ShowStatus("音量为零，无法校准", "请先调高总音量和两个单箱音量。");
                return;
            }
            var microphones = Device.List(DataFlow.Capture).Where(d => !d.Bluetooth && !d.Virtual).ToArray();
            var mic = microphones.FirstOrDefault(d => d.Name.Contains("阵列") || d.Name.Contains("Array")) ?? microphones.FirstOrDefault();
            if (mic == null) { ShowStatus("没有可用的麦克风", "请使用「听节拍」手动调节。"); return; }
            if (MessageBox.Show(this, $"请暂停音乐，把麦克风放在听音位置。两台音箱会依次发出六声短音。\n\n将使用 {mic.Name} 测量约 7 秒，录音不会保存或上传。\n\n现在开始校准吗？", "自动校准", MessageBoxButton.OKCancel, MessageBoxImage.Information) == MessageBoxResult.OK)
                Play(Source.Calibrate, mic.Id);
        }
        catch (Exception ex) { ShowStatus("无法读取麦克风", ex.Message); }
    }
    async void Play(Source mode, string input)
    {
        if (active != null || a.Selected == null || b.Selected == null) return;
        var engine = new Engine(a.Selected.Id, b.Selected.Id, mode, input) { MeasuredDb = measuredDb };
        string? message = null, error = null;
        bool switched = false;
        try
        {
            active = engine; Busy(true); Change();
            if (mode == Source.System)
            {
                engine.Reference = Route.Begin(Relay!); switched = true;
                ShowStatus("正在转播系统声音", "用音乐软件正常播放即可。若电平不动，请检查播放器的输出设备。");
            }
            if (mode == Source.File) ShowStatus("正在播放", Path.GetFileName(input));
            if (mode == Source.Click) ShowStatus("正在播放节拍 · 10 秒", "哪台先响就让它晚一点。向左调 A，向右调 B，双击归零。");
            if (mode == Source.Calibrate) ShowStatus("正在测量时差、音量和低音", "请保持安静，约 7 秒后自动结束。");
            await engine.Run();
            if (!engine.Stopping && engine.Result is Measurement result)
            {
                Offset.Value = -Math.Round(result.DifferenceMs);
                bassDb = result.BassDifferenceDb ?? bassDb;
                if (IsLow && bassDb != null) Preset(Low, new RoutedEventArgs());
                if (double.IsFinite(result.DifferenceDb))
                {
                    measuredDb = result.DifferenceDb; auto = true;
                    a.Volume.Value = b.Volume.Value = Math.Min(a.Volume.Value, b.Volume.Value);
                }
                message = double.IsFinite(result.DifferenceDb) ? "时差和音量已校准" : "时差已校准，音量测量不稳定，沿用原设置";
            }
            else if (mode == Source.File && !engine.Stopping) message = "播放完毕";
        }
        catch (Exception ex) { error = ex.GetBaseException().Message; }
        finally
        {
            bool restored = !switched || Route.Restore();
            active = null; Busy(false); Change();
            if (!restored) ShowStatus("请手动恢复 Windows 音频输出", "原设备可能已断开，在 Windows 声音设置中选择可用的扬声器。");
            else if (error != null) ShowStatus(mode == Source.Calibrate ? "校准未完成，已保留原设置" : "未能播放，请检查设备或刷新", error);
            else if (message != null) ShowStatus(message, mode == Source.Calibrate ? OffsetLabel.Text +
                (engine.Result?.BassDifferenceDb is double bass && Math.Abs(bass) > 2 ? $"   ·   {(bass > 0 ? "B" : "A")} 的低音更强，建议用它补低音。" : "") : "可以再次播放或选择其他音乐。");
            if (closing) Close();
        }
    }
}

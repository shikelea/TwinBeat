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

record Preferences(string? A, string? B, string? Bridge, Mix First, Mix Second, int Offset, bool Auto = true, double? MeasuredDb = null, int Version = 0, int Group = 55, double? BassDb = null, bool Normalize = false,
    string? C = null, Mix? Third = null, int OffsetC = 0, double? MeasuredC = null, double? BassC = null,
    int? FineB = null, int? FineC = null);
record LayoutChoice(int Count);

public partial class MainWindow : Window
{
    readonly Speaker a, b, c;
    bool triple;
    Preferences? pairProfile, trioProfile;
    double? measuredC, bassC;
    int? fineB, fineC;
    string? oldC;
    bool Valid => a.Selected != null && b.Selected != null && a.Selected != b.Selected &&
        (!triple || (c.Selected != null && c.Selected != a.Selected && c.Selected != b.Selected));
    readonly DispatcherTimer meter = new() { Interval = TimeSpan.FromMilliseconds(55) };
    readonly DispatcherTimer saveTimer = new() { Interval = TimeSpan.FromMilliseconds(650) };
    bool checking;
    Engine? active;
    int lastSync;
    bool changing = true, local, closing;
    bool auto = true;
    double? measuredDb, bassDb;
    bool normalize;
    string file = "";
    Device[] devices = [];
    Device? Relay => Bridge.SelectedItem as Device;
    internal void ResumeSystem()
    {
        if (Start.IsEnabled && Relay is { Virtual: true } && a.Selected is { Bluetooth: true } && b.Selected is { Bluetooth: true } && (!triple || c.Selected is { Bluetooth: true }))
            Play(Source.System, Relay.Id);
    }
    internal void PreviewTrio()
    {
        if (!checking) return;
        LoadLayout(true);
        Preset(Low, new RoutedEventArgs());
    }
    internal void PreviewMic()
    {
        if (!checking) return;
        Calibrate(this, new RoutedEventArgs());
    }
    internal void PreviewSettings()
    {
        if (!checking) return;
        OpenSettings(this, new RoutedEventArgs());
        if (closeToTray || LoginSwitch.IsChecked == true || MainView.IsEnabled) throw new Exception("Settings defaults");
        TraySwitch.IsChecked = true;
        TraySwitch.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    internal void CheckControls()
    {
        checking = true;
        saveTimer.Stop();
        if (a.Selected == null || b.Selected == null || Relay == null || InstallCable.Visibility != Visibility.Visible) throw new Exception("Preview devices");
        var before = Current;
        void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Click(SettingsDone);
        Click(SettingsButton);
        if (TraySwitch.IsChecked != true || !closeToTray || LoginSwitch.IsChecked == true || Current != before)
            throw new Exception("Independent tray preference");
        Click(SettingsDone);
        if (!MainView.IsEnabled || SettingsPanel.Visibility != Visibility.Collapsed) throw new Exception("Settings dismissed");
        Click(InstallCable);
        if (SetupPanel.Visibility != Visibility.Visible || MainView.IsEnabled || CableChoice.IsEnabled || !VoiceChoice.IsEnabled)
            throw new Exception("Offer VoiceMeeter alongside an existing cable");
        Click(CloseSetup);
        if (!MainView.IsEnabled || SetupPanel.Visibility != Visibility.Collapsed || Current != before)
            throw new Exception("Closing setup must preserve the relay and settings");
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
        if (a.Endpoint.IsEnabled || Test.IsEnabled || InstallCable.IsEnabled || !Start.IsEnabled) throw new Exception("Busy");
        Busy(false);
        var pair = Current;
        Click(Three);
        if (!Valid || !triple || Current.C != "c" || Current.Offset != pair.Offset || Current.Group > 35 ||
            CardC.Visibility != Visibility.Visible || Bridge.Items.Contains(c.Selected)) throw new Exception("Add C");
        Click(Stereo);
        if (c.Settings().Mode != Channel.Center || a.Settings().Mode != Channel.SoftLeft || b.Settings().Mode != Channel.SoftRight) throw new Exception("Center");
        Click(Low);
        if (!IsLow) throw new Exception("2.1");
        Click(Both);
        if (c.Settings().Mode != Channel.Stereo || a.Settings().Mode != Channel.Stereo || b.Settings().Mode != Channel.Stereo) throw new Exception("All speakers");
        Click(Low);
        Busy(true);
        if (c.Endpoint.IsEnabled || Two.IsEnabled || SwapBC.IsEnabled) throw new Exception("Busy trio");
        Busy(false);
        c.Endpoint.SelectedItem = b.Selected;
        if (Start.IsEnabled || Align.IsEnabled) throw new Exception("Duplicate C");
        c.Endpoint.SelectedItem = devices.First(d => d.Id == "c");
        c.Bass.Value = 4; OffsetC.Value = -12; measuredC = 2; measuredDb = -1;
        Click(SwapBC);
        if (Current.B != "c" || Current.Offset != -12 || Current.OffsetC != 67 || Current.Second.Bass != 4 || !IsLow) throw new Exception("Swap B/C");
        Click(Swap);
        if (Current.Offset != 12 || Current.OffsetC != 79 || measuredC != -3 || measuredDb != -2) throw new Exception("Rebase A");
        Click(Align);
        if (MicPanel.Visibility != Visibility.Visible || MainView.IsEnabled || SelectedMic?.Id != "array" || active != null)
            throw new Exception("Microphone panel must open idle");
        MicChoice.SelectedIndex = 1; Click(RefreshMic);
        if (SelectedMic?.Id != "usb" || MicRowC.Height.Value == 0 || DelayC.Text != "79 ms" || GainC.Text == "未测")
            throw new Exception("Trio calibration results");
        SetMicState(Source.MicCheck); UpdateMeter(.1f);
        if (InputLabel.Text != "-20 dBFS" || MicChoice.IsEnabled || !RunMic.IsEnabled) throw new Exception("Meter");
        SetMicState(Source.Calibrate);
        if (!MicStatus.Text.Contains("1 / 2") || !ProgressText(3).Contains("3 / 4") ||
            !ProgressText(4).Contains("补测") || !ProgressText(0).Contains("低音") || ListenMic.IsEnabled)
            throw new Exception("Adaptive calibration progress");
        SetMicState(null); Click(CloseMic);
        if (!MainView.IsEnabled || MicPanel.Visibility != Visibility.Collapsed) throw new Exception("Close mic");
        active = new Engine("a", "b", Source.System, "relay", "c");
        Busy(true);
        var cancel = new System.ComponentModel.CancelEventArgs();
        SendToTray = () => true;
        HandleClosing(this, cancel);
        if (!cancel.Cancel || active.Stopping || closing || !SettingsButton.IsEnabled) throw new Exception("Background playback");
        closing = true;
        HandleClosing(this, new System.ComponentModel.CancelEventArgs());
        if (!active.Stopping) throw new Exception("Explicit quit must stop audio");
        closing = false;
        active = new Engine("a", "b", Source.MicCheck, "array", "c");
        MicPanel.Visibility = Visibility.Visible;
        HandleClosing(this, new System.ComponentModel.CancelEventArgs());
        if (!active.Stopping || !dismissMic) throw new Exception("Never continue recording in the tray");
        HideMic();
        active = new Engine("a", "b", Source.System, "relay", "c");
        SendToTray = null;
        if (Test.Visibility != Visibility.Collapsed || SyncNow.Visibility != Visibility.Visible || !SyncNow.IsEnabled)
            throw new Exception("Sync action");
        Click(SyncNow);
        active = null; Busy(false); Change();
        if (SyncNow.Visibility != Visibility.Collapsed || !Test.IsEnabled) throw new Exception("Restore beat");
        var trio = Current;
        Click(Two);
        Click(Align);
        if (MicRowC.Height.Value != 0 || SelectedMic?.Id != "usb") throw new Exception("Pair calibration results");
        Click(CloseMic);
        if (Current != pair || CardC.Visibility != Visibility.Collapsed) throw new Exception("Restore pair");
        Click(Three);
        if (Current != trio) throw new Exception("Restore trio");
        Click(Two);
        b.Endpoint.SelectedItem = a.Selected;
        if (Start.IsEnabled) throw new Exception("Duplicate");
        b.Endpoint.SelectedItem = devices.First(d => d.Bluetooth && d != a.Selected);
        devices = devices.Where(d => d.Bluetooth).ToArray();
        UpdateBridge(null); Change();
        if (InstallCable.Visibility != Visibility.Visible || Start.IsEnabled || !Test.IsEnabled) throw new Exception("Relay setup");
        Click(InstallCable);
        if (!CableChoice.IsEnabled || !VoiceChoice.IsEnabled) throw new Exception("Both installers available");
        Click(CloseSetup);
        devices = [.. devices, new Device("vm", "VoiceMeeter VAIO3 Input", false, true)];
        Click(InstallCable);
        if (!CableChoice.IsEnabled || VoiceChoice.IsEnabled) throw new Exception("Existing VoiceMeeter");
        Click(CloseSetup);
        local = true; Change();
        if (InstallCable.Visibility != Visibility.Collapsed || Browse.Visibility != Visibility.Visible) throw new Exception("Local mode");
    }
    Preferences Current => new(a.Selected?.Id ?? oldA, b.Selected?.Id ?? oldB, Relay?.Id, a.Settings(), b.Settings(),
        (int)Offset.Value, auto, measuredDb, 3, (int)GroupVolume.Value, bassDb, normalize,
        triple ? c.Selected?.Id ?? oldC : null, triple ? c.Settings() : null, (int)OffsetC.Value, measuredC, bassC, fineB, fineC);
    void SaveSettings()
    {
        saveTimer.Stop();
        if (!Valid) return;
        var prefs = Current;
        if (triple) trioProfile = prefs; else pairProfile = prefs;
        if (checking) return;
        try
        {
            Storage.Save(triple ? "settings3.json" : "settings.json", prefs);
            Storage.Save("layout.json", new LayoutChoice(triple ? 3 : 2));
        }
        catch (Exception ex) { ShowStatus("设置保存失败", ex.Message); }
    }
    bool IsLow => triple ? a.Settings().Mode == Channel.SoftLeft && b.Settings().Mode == Channel.SoftRight && c.Settings().Mode == Channel.Bass
        : (a.Mode.SelectedIndex, b.Mode.SelectedIndex) is (5, 4) or (4, 5);

    public MainWindow(bool preview = false)
    {
        checking = preview;
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height - 12);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width - 12);
        a = new Speaker(CardA, "A", "#3062E8", "#E6EDFF", Change);
        b = new Speaker(CardB, "B", "#EA7732", "#FFF0E4", Change);
        c = new Speaker(CardC, "C", "#16866C", "#DCF5EC", Change);
        OffsetC.MouseDoubleClick += (_, _) => OffsetC.Value = 0;
        Offset.MouseDoubleClick += (_, _) => Offset.Value = 0;
        meter.Tick += (_, _) =>
        {
            if (active is { Mode: Source.MicCheck or Source.Calibrate } probe) UpdateMeter(probe.InputPeak);
            if (active is { Mode: Source.Calibrate, Stopping: false } measurement)
                MicStatus.Text = ProgressText(measurement.ProbeStage);
            a.Level(active?.LevelA ?? 0); b.Level(active?.LevelB ?? 0); c.Level(active?.LevelC ?? 0);
            if (active is { Mode: Source.System } system && system.SyncCount != lastSync)
            {
                lastSync = system.SyncCount;
                ShowStatus("正在转播系统声音", "已重置播放缓冲，保留当前校准。");
            }
            if (active is { Master: >= 0 } p)
            {
                string level = auto ? $"{(measuredDb == null ? "估算" : "实测")}平衡  {(p.Correction > 0 ? "B" : "A")} −{Math.Abs(p.Correction):0.0} dB" : "手动平衡";
                if (triple) level = auto ? (measuredC.HasValue && measuredDb.HasValue ? "三箱实测平衡" : "三箱估算平衡") : "手动平衡";
                Detail.Text = $"中转音量 {p.Master:P0}   ·   {level}";
                Detail.ToolTip = "可用键盘音量键调节中转设备。音箱的硬件音量保持不变。";
            }
            if (active is { Mode: Source.System } live && live.SpreadMs >= 0)
            {
                string state = live.CheckingTrack ? "复查中" : live.SpreadMs >= 3 ? "纠偏中" : "跟踪中";
                string estimate = $"{state} · 软件时差约 {live.SpreadMs:F1} ms";
                Detail.Text = live.Master >= 0 ? $"{Detail.Text}   ·   {estimate}" : estimate;
                Detail.ToolTip = "已扣除校准补偿。软件时差仅反映 Windows 各路播放进度，不含音箱内部延迟。";
            }
        };
        // The documentation preview must never disclose the machine's devices or preferences.
        pairProfile = preview ? new Preferences("a", "b", "relay",
            new Mix(Channel.SoftLeft), new Mix(Channel.SoftRight), 24, MeasuredDb: 2.5, Version: 2)
            : Storage.Load<Preferences>("settings.json");
        trioProfile = preview ? null : Storage.Load<Preferences>("settings3.json");
        saveTimer.Tick += (_, _) => SaveSettings();
        int? count = preview ? 2 : Storage.Load<LayoutChoice>("layout.json")?.Count;
        try { LoadLayout(count == 3 || (count == null && Device.List().Count(d => d.Bluetooth) >= 3)); }
        catch (Exception ex) { ShowStatus("读取设备失败", ex.Message); }
        closeToTray = !preview && Storage.Load<DesktopSettings>(DesktopFile)?.CloseToTray == true;
        Closing += HandleClosing;
    }

    void ChooseCount(object sender, RoutedEventArgs e)
    {
        if (active != null || triple == (sender == Three)) return;
        SaveSettings();
        LoadLayout(sender == Three);
    }

    void LoadLayout(bool three)
    {
        changing = true;
        triple = three;
        var saved = three ? trioProfile : pairProfile;
        // Retain the old pair and A/B timing on first use. Start a new speaker quietly.
        if (saved == null)
        {
            var source = three ? pairProfile : trioProfile;
            bool low = three && (source?.First?.Mode, source?.Second?.Mode) is (Channel.Bass, Channel.Main) or (Channel.Main, Channel.Bass);
            bool stereo = low || (source?.First?.Mode == Channel.SoftLeft && source.Second?.Mode == Channel.SoftRight);
            var first = (source?.First ?? new Mix()) with { Mode = stereo ? Channel.SoftLeft : Channel.Stereo };
            var second = (source?.Second ?? new Mix()) with { Mode = stereo ? Channel.SoftRight : Channel.Stereo };
            saved = new Preferences(source?.A, source?.B, source?.Bridge, first, second, source?.Offset ?? 0,
                Auto: source?.Auto ?? true, Version: 3, Group: Math.Min(three ? 35 : 55, source?.Group ?? 55),
                Normalize: source?.Normalize ?? false, FineB: source?.FineB, Third: new Mix(low ? Channel.Bass : stereo ? Channel.Center : Channel.Stereo, 18));
        }
        var visible = three ? Visibility.Visible : Visibility.Collapsed;
        CardC.Visibility = TimingC.Visibility = SwapBC.Visibility = visible;
        SpaceC.Width = new GridLength(three ? 14 : 0);
        ColumnC.Width = three ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        PanelBody.Width = three ? 1000 : 730;
        if (WindowState == WindowState.Normal)
        {
            var area = SystemParameters.WorkArea;
            Width = Math.Min(three ? 1056 : 786, area.Width - 12);
            Height = Math.Min(three ? 822 : 758, area.Height - 12);
            if (IsLoaded) { Left = Math.Clamp(Left, area.Left, Math.Max(area.Left, area.Right - Width)); Top = Math.Clamp(Top, area.Top, Math.Max(area.Top, area.Bottom - Height)); }
        }
        Select(Two, !three); Select(Three, three);
        Both.Content = three ? "三箱同播" : "双箱同播";
        Stereo.Content = three ? "左 + 右 + 中置" : "左右立体声";
        Low.Content = three ? "2.1  左右 + 低音" : "主箱 + 低音";
        Swap.Content = three ? "⇄  A / B" : "⇄  互换音箱";
        TimingTitle.Text = three ? "同步微调 · B" : "同步微调";
        Test.ToolTip = three ? "先逐台播放 A、B、C，再一起播放，方便确认位置和时差。" : "两台同步播放节拍，方便确认时差。";
        Offset.ToolTip = three ? "以 A 为基准，左移让 B 提前，右移让 B 晚响。双击归零。" : "左移让 A 晚响，右移让 B 晚响。双击归零。";
        a.Apply(saved.First ?? new Mix()); b.Apply(saved.Second ?? new Mix());
        c.Apply(saved.Third ?? new Mix(Volume: 18));
        Offset.Value = saved.Offset; OffsetC.Value = saved.OffsetC;
        auto = saved.Version == 0 || saved.Auto;
        measuredDb = saved.MeasuredDb; measuredC = saved.MeasuredC;
        fineB = saved.FineB; fineC = saved.FineC;
        bassDb = saved.BassDb; bassC = saved.BassC; normalize = saved.Normalize;
        GroupVolume.Value = saved.Version < 2 ? 55 : saved.Group;
        if (saved.Version == 0 && saved.First?.Mode == Channel.Left && saved.Second?.Mode == Channel.Right)
        { a.Mode.SelectedIndex = 6; b.Mode.SelectedIndex = 7; }
        Scan(saved);
        if (three && trioProfile == null && c.Selected != null && !checking)
        {
            try
            {
                using var devices = new MMDeviceEnumerator();
                using var endpoint = devices.GetDevice(c.Selected.Id);
                c.Volume.Value = Device.InitialVolume(endpoint.AudioEndpointVolume.MasterVolumeLevelScalar);
            }
            catch (System.Runtime.InteropServices.COMException) { /* Keep the conservative starting level. */ }
        }
    }

    void Scan(Preferences? saved)
    {
        changing = true;
        try
        {
            devices = checking ? [new("a", "书桌音箱", true, false), new("b", "书架音箱", true, false),
                new("c", "客厅音箱", true, false), new("relay", "CABLE Input (VB-Audio Virtual Cable)", false, true)] : Device.List();
            a.Endpoint.ItemsSource = devices; b.Endpoint.ItemsSource = devices; c.Endpoint.ItemsSource = devices;
            var (first, second) = Device.ResolvePair(devices, saved?.A, saved?.B);
            a.Endpoint.SelectedItem = first; b.Endpoint.SelectedItem = second;
            c.Endpoint.SelectedItem = triple ? Device.Third(devices, first, second, saved?.C) : null;
            oldC = c.Selected?.Id ?? saved?.C;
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
        var options = devices.Where(d => d != a.Selected && d != b.Selected && d != c.Selected).ToArray();
        Bridge.ItemsSource = options;
        Bridge.SelectedItem = Device.Relay(options, desired);
        Bridge.ToolTip = Relay?.Name ?? "选择一台闲置的音频输出设备作为中转";
        if (Relay == null && options.Length > 0) Bridge.Text = "选择中转设备";
    }
    void Rescan(object s, RoutedEventArgs e) => Scan(Current);
    internal void PreviewSetup()
    {
        if (!checking) return;
        devices = devices.Where(d => !d.Virtual).ToArray();
        UpdateBridge(null);
        Change();
        OpenSetup(this, new RoutedEventArgs());
    }

    void OpenSetup(object sender, RoutedEventArgs args)
    {
        if (local || active != null) return;
        Device[] available = devices;
        if (!checking)
        {
            try { available = Device.List(); }
            catch (Exception ex) { ShowStatus("读取设备失败", ex.Message); return; }
        }
        MainView.IsEnabled = false;
        SetupPanel.Visibility = Visibility.Visible;
        bool missing = false;
        void Option(Button button, RelaySetup package, bool detected)
        {
            bool present = checking || File.Exists(package.Package);
            missing |= !present && !detected;
            button.IsEnabled = present && !detected;
            button.Content = detected ? "已识别" : present ? "打开安装器" : "缺少安装包";
            button.Background = Paint(detected ? "#DDF3EA" : present ? "#2455E6" : "#E4E9F1");
            button.Foreground = Paint(detected ? "#12684D" : present ? "#FFFFFF" : "#47556A");
        }
        Option(CableChoice, RelaySetup.Cable, available.Any(d => d.IsCable));
        Option(VoiceChoice, RelaySetup.Voice, available.Any(d => d.IsVoiceMeeter));
        SetupHint.Text = missing ? "缺少安装包时，请完整解压发行包并保留 drivers 文件夹。" :
            "安装需管理员确认。完成后请手动重启电脑，打开双响并刷新设备。";
        CloseSetup.Focus();
    }

    void HideSetup(object sender, RoutedEventArgs args)
    {
        SetupPanel.Visibility = Visibility.Collapsed;
        MainView.IsEnabled = true;
        InstallCable.Focus();
    }

    async void InstallRelay(object sender, RoutedEventArgs args)
    {
        if (checking || active != null || local || SetupPanel.Visibility != Visibility.Visible) return;
        var package = sender == VoiceChoice ? RelaySetup.Voice : RelaySetup.Cable;
        string step = package == RelaySetup.Voice ? "已有任一版本的 VoiceMeeter 时，请取消安装并检查 Windows 输出设备。" :
            "在安装器中选择 Install Driver。若显示 Remove Driver，请取消并检查设备。";
        if (MessageBox.Show(this, $"打开 VB-Audio 的 {package.Name} 安装程序？\n\n{step}\n请确认管理员提示并阅读许可，安装后需手动重启电脑。\n\n{package.Name} 是捐赠软件，欢迎支持原作者。\n{package.Website}",
            "安装系统声音中转驱动", MessageBoxButton.OKCancel, MessageBoxImage.Information, MessageBoxResult.Cancel) != MessageBoxResult.OK) return;
        HideSetup(sender, args);
        IsEnabled = false;
        try
        {
            ShowStatus($"正在打开 {package.Name} 安装程序", "安装完成前请保持此窗口打开。");
            await package.Launch();
            Scan(Current);
            ShowStatus("安装程序已关闭", $"若已安装，请手动重启电脑，重新打开双响并选择 {package.Endpoint}。");
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
        { ShowStatus("已取消安装", "可切换至「本地音乐」直接播放。"); }
        catch (Exception ex) { ShowStatus("无法打开安装程序", ex.Message); }
        finally { IsEnabled = true; }
    }
    void OpenBluetooth(object s, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo("ms-settings:bluetooth") { UseShellExecute = true }); }
        catch { ShowStatus("打开 Windows 设置", "请在「蓝牙和设备」中连接音箱。"); }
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
        if (triple)
        {
            a.Mode.SelectedIndex = (int)(s == Both ? Channel.Stereo : Channel.SoftLeft);
            b.Mode.SelectedIndex = (int)(s == Both ? Channel.Stereo : Channel.SoftRight);
            c.Mode.SelectedIndex = (int)(s == Both ? Channel.Stereo : s == Stereo ? Channel.Center : Channel.Bass);
            changing = false; Change(); return;
        }
        a.Mode.SelectedIndex = s == Both ? 0 : s == Stereo ? 6 : bassDb < -2 ? 4 : 5;
        b.Mode.SelectedIndex = s == Both ? 0 : s == Stereo ? 7 : bassDb < -2 ? 5 : 4;
        changing = false; Change();
    }
    void ToggleAuto(object s, RoutedEventArgs e) { auto = !auto; Change(); }
    void ToggleSongs(object s, RoutedEventArgs e) { normalize = !normalize; Change(); }
    void Reset(object s, RoutedEventArgs e)
    {
        changing = true;
        a.Apply(new Mix()); b.Apply(new Mix()); c.Apply(new Mix(Volume: 18));
        auto = true; normalize = false; GroupVolume.Value = triple ? 35 : 55;
        changing = false; Change();
    }
    void SwapDevices(object s, RoutedEventArgs e)
    {
        changing = true;
        var left = s == SwapBC ? b : a;
        var right = s == SwapBC ? c : b;
        var first = left.Settings(); var second = right.Settings();
        (left.Endpoint.SelectedItem, right.Endpoint.SelectedItem) = (right.Endpoint.SelectedItem, left.Endpoint.SelectedItem);
        left.Apply(second with { Mode = first.Mode }); right.Apply(first with { Mode = second.Mode });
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
        if (Valid && (oldA != a.Selected!.Id || oldB != b.Selected!.Id || (triple && oldC != c.Selected!.Id)))
        {
            changing = true;
            if (oldA == b.Selected!.Id && oldB == a.Selected!.Id && (!triple || oldC == c.Selected!.Id))
            {
                if (triple)
                {
                    OffsetC.Value -= Offset.Value;
                    measuredC -= measuredDb; bassC -= bassDb;
                    fineC -= fineB;
                }
                Offset.Value = -Offset.Value;
                fineB = -fineB;
                measuredDb = -measuredDb; bassDb = -bassDb;
            }
            else if (triple && oldA == a.Selected!.Id && oldB == c.Selected!.Id && oldC == b.Selected.Id)
            {
                (Offset.Value, OffsetC.Value) = (OffsetC.Value, Offset.Value);
                (measuredDb, measuredC) = (measuredC, measuredDb);
                (bassDb, bassC) = (bassC, bassDb);
                (fineB, fineC) = (fineC, fineB);
            }
            else
            {
                if (oldA != a.Selected!.Id || oldB != b.Selected!.Id) { Offset.Value = 0; measuredDb = bassDb = null; fineB = null; }
                if (oldA != a.Selected.Id || oldC != c.Selected?.Id) { OffsetC.Value = 0; measuredC = bassC = null; fineC = null; }
            }
            oldA = a.Selected?.Id; oldB = b.Selected?.Id; oldC = c.Selected?.Id;
            UpdateBridge(Relay?.Id);
            changing = false;
        }
        int delay = (int)Offset.Value;
        static string Relative(double value) => value == 0 ? "与 A 同步" : $"比 A {(value < 0 ? "早" : "晚")} {Math.Abs(value)} ms";
        OffsetLabel.Text = triple ? Relative(delay) : delay == 0 ? "无额外延迟" : $"{(delay < 0 ? "A" : "B")} 晚 {Math.Abs(delay)} ms";
        OffsetCLabel.Text = Relative(OffsetC.Value);
        int x = a.Mode.SelectedIndex, y = b.Mode.SelectedIndex;
        Select(Both, x == 0 && y == 0 && (!triple || c.Settings().Mode == Channel.Stereo));
        Select(Stereo, x == 6 && y == 7 && (!triple || c.Settings().Mode == Channel.Center));
        Select(Low, IsLow);
        Select(Songs, normalize); Songs.Content = normalize ? "歌曲均衡 · 开" : "歌曲均衡 · 关";
        GroupLabel.Text = $"{GroupVolume.Value:0}%";
        AutoLevel.Content = auto ? "自动平衡 · 开" : "自动平衡 · 关";
        AutoLevel.Foreground = Paint(auto ? "#12684D" : "#566376");
        AutoLevel.Background = Paint(auto ? "#DDF3EA" : "#FFFFFF");
        Select(FileTab, local, true); Select(SystemTab, !local, true);
        InstallCable.Visibility = local ? Visibility.Collapsed : Visibility.Visible;
        Select(InstallCable, Relay?.Virtual != true, true);
        Bridge.Width = triple ? 440 : 288;
        Bridge.Margin = new Thickness(0, 0, 152, 0);
        Bridge.Visibility = local || Bridge.Items.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        Browse.Visibility = local ? Visibility.Visible : Visibility.Collapsed;
        Hint.Text = local ? "直接把音乐送到所选音箱，保留 Windows 默认输出。" :
            !devices.Any(d => d.Virtual) && Relay == null ? "中转驱动可选 VB-CABLE 或 VoiceMeeter，任选其一即可。本地音乐无需安装。" :
            Relay == null ? "请把虚拟设备留作中转，输出位置选择实际音箱。" :
            Relay.Virtual ? "开始时临时把 Windows 输出切到上方设备，停止后还原。请让播放器跟随系统默认。" :
            "临时切换 Windows 默认输出，停止后还原。中转设备也会发声，请选闲置输出。";
        if (active != null)
        {
            var mix = OutputMix();
            active.A = mix.A; active.B = mix.B;
            if (mix.C != null) active.C = mix.C;
            active.Auto = auto;
            active.Normalize = normalize;
            active.Group = (float)(GroupVolume.Value / 55);
            return;
        }
        bool valid = Valid;
        Swap.IsEnabled = SwapBC.IsEnabled = valid;
        Start.IsEnabled = valid && (local ? file != "" : Relay != null);
        Test.IsEnabled = Align.IsEnabled = valid;
        if (!valid) ShowStatus(triple ? "请选择三台不同的音箱" : "请选择两台不同的音箱", "连接蓝牙后，点右上角「刷新设备」。");
        else if (!local && Relay == null) ShowStatus("需要一个中转输出", "点右上角「安装中转驱动」，或手动选择闲置输出。");
        else if (local && file == "") ShowStatus("选择一首音乐", "支持 MP3、WAV、FLAC 等系统可解码的格式。");
        else if (triple) ShowStatus("三台音箱已就绪", IsLow ? "A 放左侧，B 放右侧，C 补强低音。可互换设备或单独指定声道。" :
            c.Settings().Mode == Channel.Center ? "A 放左侧，B 放右侧，C 放中间补充人声。建议先自动校准。" : "可独立设置每台音箱的声道、音量和音色。建议先自动校准。");
        else ShowStatus("两台音箱已就绪", IsLow ? $"{(x == 4 ? "A" : "B")} 补强 175 Hz 以下的鼓点，主箱也保留部分低频。" :
            x == 6 && y == 7 ? "A 放左侧，B 放右侧。人声偏向一边时请先自动校准。" : "自动校准可测量音量差和时差。");
    }
    (Mix A, Mix B, Mix? C) OutputMix()
    {
        var delays = Engine.Delays((int)Offset.Value, triple ? (int)OffsetC.Value : 0);
        return BassManagement.Route(a.Settings(delays.A), b.Settings(delays.B), triple ? c.Settings(delays.C) : null,
            auto, measuredDb, measuredC, bassDb, bassC, fineB, fineC);
    }
    void SyncClick(object sender, RoutedEventArgs args)
    {
        if (active is not { Mode: Source.System } engine) return;
        engine.RequestSync();
        ShowStatus("正在重新同步", "保留音量和校准设置，无需暂停播放器。");
    }

    void Busy(bool busy)
    {
        foreach (var control in new Control[] { a.Endpoint, b.Endpoint, c.Endpoint, Swap, SwapBC, Two, Three, Refresh, Bridge, InstallCable, Browse, FileTab, SystemTab, Test, Align })
            control.IsEnabled = !busy;
        bool canSync = busy && active?.Mode == Source.System;
        Test.Visibility = canSync ? Visibility.Collapsed : Visibility.Visible;
        SyncNow.Visibility = canSync ? Visibility.Visible : Visibility.Collapsed;
        Start.Content = busy ? "■   停止" : "▶   开始双响";
        Start.Background = Paint(busy ? "#B93943" : "#2455E6");
        Start.IsEnabled = true;
        if (busy) meter.Start();
        else { meter.Stop(); a.Level(0); b.Level(0); c.Level(0); }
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
    async void Play(Source mode, string input)
    {
        if (active != null || !Valid || a.Selected == null || b.Selected == null) return;
        if (mode == Source.System && (input == a.Selected.Id || input == b.Selected.Id || input == c.Selected?.Id))
        {
            ShowStatus("中转设备与音箱重复", "请重新选择一个独立的中转输出。");
            return;
        }
        var engine = new Engine(a.Selected.Id, b.Selected.Id, mode, input, triple ? c.Selected!.Id : null) { MeasuredDb = measuredDb, MeasuredC = measuredC };
        string? message = null, error = null;
        bool switched = false;
        try
        {
            lastSync = 0; active = engine; Busy(true); Change();
            if (mode is Source.Calibrate or Source.MicCheck) SetMicState(mode);
            if (mode == Source.System)
            {
                engine.Reference = Route.Begin(Relay!); switched = true;
                ShowStatus("正在转播系统声音", "用音乐软件正常播放即可。若电平不动，请检查播放器的输出设备。");
            }
            if (mode == Source.File) ShowStatus("正在播放", Path.GetFileName(input));
            if (mode == Source.Click) ShowStatus("正在播放节拍 · 10 秒", triple ? "先听 A、B、C 各一声，再一起响。以 A 为基准微调 B、C。" : "哪台先响就让它晚一点。向左调 A，向右调 B，双击归零。");
            if (mode == Source.Calibrate) ShowStatus("正在测量时差、音量和低音", "请保持安静，默认测两轮，必要时自动补到四轮。");
            using var watcher = mode == Source.System ? new MediaWatcher(engine.CheckTrack) : null;
            if (watcher != null) _ = watcher.StartAsync();
            await engine.Run();
            if (!engine.Stopping && engine.Result is Measurement result)
            {
                Offset.Value = -Math.Round(result.DifferenceMs);
                bassDb = result.BassDifferenceDb;
                fineB = result.BassFrames;
                if (engine.ResultC is Measurement third)
                {
                    OffsetC.Value = -Math.Round(third.DifferenceMs);
                    bassC = third.BassDifferenceDb;
                    fineC = third.BassFrames;
                }
                if (!triple && IsLow && bassDb != null) Preset(Low, new RoutedEventArgs());
                bool stable = double.IsFinite(result.DifferenceDb) && (!triple || (engine.ResultC != null && double.IsFinite(engine.ResultC.DifferenceDb)));
                if (stable)
                {
                    measuredDb = result.DifferenceDb; auto = true;
                    double common = Math.Min(a.Volume.Value, b.Volume.Value);
                    if (triple)
                    {
                        measuredC = engine.ResultC!.DifferenceDb;
                        common = Math.Min(common, c.Volume.Value);
                        c.Volume.Value = common;
                    }
                    a.Volume.Value = b.Volume.Value = common;
                }
                message = stable ? "时差和音量已校准" : "时差已校准，音量测量不稳定，沿用原设置";
            }
            else if (mode == Source.File && !engine.Stopping) message = "播放完毕";
        }
        catch (Exception ex) { error = ex.GetBaseException().Message; }
        finally
        {
            bool restored = !switched || Route.Restore();
            active = null; Busy(false); Change();
            if (!restored) ShowStatus("请手动恢复 Windows 音频输出", "原设备可能已断开，在 Windows 声音设置中选择可用的扬声器。");
            else if (error != null) ShowStatus(mode == Source.Calibrate ? "校准未完成，已保留原设置" :
                mode == Source.MicCheck ? "检测输入失败" : "未能播放，请检查设备或刷新", error);
            else if (message != null) ShowStatus(message, mode == Source.Calibrate ? triple ?
                $"B {OffsetLabel.Text}   ·   C {OffsetCLabel.Text}" + (bassDb.HasValue && bassC.HasValue ?
                    $"   ·   低音较强 {((bassC > 0 && bassC >= bassDb) ? "C" : bassDb > 0 ? "B" : "A")}" : "") : OffsetLabel.Text +
                (engine.Result?.BassDifferenceDb is double bass && Math.Abs(bass) > 2 ? $"   ·   {(bass > 0 ? "B" : "A")} 的低音更强，建议用它补低音。" : "") : "可以再次播放或选择其他音乐。");
            if (mode is Source.Calibrate or Source.MicCheck)
                FinishMic(engine, message, error);
            if (closing) Close();
        }
    }
}

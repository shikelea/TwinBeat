// SPDX-License-Identifier: AGPL-3.0-only
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using NAudio.CoreAudioApi;

namespace TwinBeat;

record MicPreference(string Id);

public partial class MainWindow
{
    bool refreshingMics, dismissMic, calibrateNext;
    string? desiredMic;
    Device? SelectedMic => MicChoice.SelectedItem as Device;

    void Calibrate(object sender, RoutedEventArgs args)
    {
        if (active != null || !Valid) return;
        MainView.IsEnabled = false;
        MicPanel.Visibility = Visibility.Visible;
        MicIntro.Text = "请暂停音乐，把麦克风放在听音位置。各音箱轮流发声。\n" +
            (triple ? "默认两轮约 11 秒，必要时自动补到四轮，约 17 秒。"
                    : "默认两轮约 8 秒，必要时自动补到四轮，约 12 秒。");
        if (!checking) desiredMic ??= Storage.Load<MicPreference>("microphone.json")?.Id;
        RefreshMics(sender, args);
        ShowCorrections();
        MicChoice.Focus();
    }

    void RefreshMics(object sender, RoutedEventArgs args)
    {
        if (active != null) return;
        refreshingMics = true;
        try
        {
            Device[] inputs = checking ? [new("array", "阵列麦克风", false, false), new("usb", "USB 麦克风", false, false)]
                : Device.List(DataFlow.Capture).Where(d => !d.Virtual).OrderBy(d => d.Bluetooth).ToArray();
            MicChoice.ItemsSource = inputs;
            MicChoice.SelectedItem = Device.Microphone(inputs, desiredMic);
        }
        catch (Exception)
        {
            MicChoice.ItemsSource = Array.Empty<Device>();
        }
        finally { refreshingMics = false; }
        MicChanged(MicChoice, null);
    }

    void MicChanged(object sender, SelectionChangedEventArgs? args)
    {
        if (refreshingMics) return;
        var mic = SelectedMic;
        MicChoice.ToolTip = mic?.Name;
        SetMicState(null);
        if (mic == null)
        {
            MicStatus.Text = "请选择可用的麦克风";
            MicHint.Text = desiredMic != null ? "上次选择的麦克风未连接。请接好后刷新，或手动选择其他输入。"
                : "未找到推荐输入。请连接内置或 USB 麦克风，点「刷新」后选择。";
            return;
        }
        MicHint.Text = mic.Bluetooth ? "蓝牙麦克风可能让音箱切换至通话模式。建议使用内置或 USB 麦克风。"
            : "可以先点「检测输入」并轻声说话。如果电平不动，请检查麦克风权限或换一个输入。";
        MicStatus.Text = "上方是当前设置，校准成功后自动更新。";
        if (args == null) return;
        desiredMic = mic.Id;
        if (!checking)
        {
            try { Storage.Save("microphone.json", new MicPreference(mic.Id)); }
            catch (Exception) { MicStatus.Text = "本次可用，但未能保存麦克风选择。"; }
        }
    }

    void ShowCorrections()
    {
        MicRowC.Height = new GridLength(triple ? 32 : 0);
        var delay = Engine.Delays((int)Offset.Value, triple ? (int)OffsetC.Value : 0);
        bool measured = measuredDb.HasValue && (!triple || measuredC.HasValue);
        var gains = Engine.Trims(measuredDb ?? 0, triple ? measuredC ?? 0 : 0, 6);
        string Gain(float value) => !auto ? "关闭" : !measured ? "未测" : $"{20 * Math.Log10(value):0.0} dB";
        static string Bass(double? db) => db.HasValue ? $"{db:+0.0;-0.0;0.0} dB" : "未测";
        NameA.Text = $"A   {a.Selected?.Name}"; NameB.Text = $"B   {b.Selected?.Name}"; NameC.Text = $"C   {c.Selected?.Name}";
        NameA.ToolTip = NameA.Text; NameB.ToolTip = NameB.Text; NameC.ToolTip = NameC.Text;
        DelayA.Text = $"{delay.A} ms"; DelayB.Text = $"{delay.B} ms"; DelayC.Text = $"{delay.C} ms";
        GainA.Text = Gain(gains.A); GainB.Text = Gain(gains.B); GainC.Text = Gain(gains.C);
        SubA.Text = bassDb.HasValue || bassC.HasValue ? "基准" : "未测";
        SubB.Text = Bass(bassDb); SubC.Text = Bass(bassC);
        var mix = OutputMix();
        static string? Detail(Mix? m) => m?.Mode == Channel.Bass
            ? $"低音额外衰减 {(-20 * Math.Log10(m.BassTrim)):0.0} dB，低频时差微调 {m.FineFrames / 48d:+0.00;-0.00;0} ms" : null;
        SubA.ToolTip = Detail(mix.A); SubB.ToolTip = Detail(mix.B); SubC.ToolTip = Detail(mix.C);
    }

    void SetMicState(Source? mode)
    {
        bool checkingInput = mode == Source.MicCheck, measuring = mode == Source.Calibrate;
        MicChoice.IsEnabled = RefreshMic.IsEnabled = mode == null;
        ListenMic.IsEnabled = !measuring && SelectedMic != null;
        ListenMic.Content = checkingInput ? "停止检测" : "检测输入";
        RunMic.IsEnabled = SelectedMic != null;
        RunMic.Content = measuring ? "停止校准" : triple ? "开始三箱校准" : "开始双箱校准";
        RunMic.Background = Speaker.Paint(measuring ? "#B93943" : "#2455E6");
        InputScale.ScaleX = 0;
        InputLabel.Text = mode == null ? "未启用" : "准备中";
        if (checkingInput) MicStatus.Text = "正在检测输入，15 秒后自动停止。";
        if (measuring)
        {
            MicHint.Text = "请保持安静。若测试音缺失、时差或音量不稳定，会自动补测两轮，最后测一次低音。";
            MicStatus.Text = ProgressText(1);
        }
    }

    static string ProgressText(int stage) => stage switch
    {
        0 => "正在测量低音，即将完成",
        3 or 4 => $"自动补测 · 第 {stage} / 4 轮",
        _ => $"测量时差和音量 · 第 {stage} / 2 轮"
    };

    void UpdateMeter(float peak)
    {
        int db = Engine.InputDb(peak);
        InputScale.ScaleX = (db + 72) / 72d;
        InputLabel.Text = db <= -72 ? "无信号" : $"{db} dBFS";
        MeterFill.Background = db >= -2 ? System.Windows.Media.Brushes.OrangeRed : System.Windows.Media.Brushes.SeaGreen;
    }

    void TestMic(object sender, RoutedEventArgs args)
    {
        if (active?.Mode == Source.MicCheck) { Stop(); return; }
        if (!checking && active == null && SelectedMic != null) Play(Source.MicCheck, SelectedMic.Id);
    }

    void RunCalibration(object sender, RoutedEventArgs args)
    {
        if (checking || SelectedMic == null) return;
        if (active?.Mode == Source.Calibrate) { Stop(); return; }
        if (GroupVolume.Value == 0 || a.Volume.Value == 0 || b.Volume.Value == 0 || (triple && c.Volume.Value == 0))
        {
            MicStatus.Text = "音量为零，请先调高总音量和各单箱音量。";
            return;
        }
        if (active?.Mode == Source.MicCheck) { calibrateNext = true; Stop(); return; }
        Play(Source.Calibrate, SelectedMic.Id);
    }

    void FinishMic(Engine engine, string? message, string? error)
    {
        SetMicState(null);
        ShowCorrections();
        bool next = calibrateNext && !closing && !dismissMic && error == null;
        calibrateNext = false;
        if (dismissMic) { HideMic(); return; }
        if (next && SelectedMic != null) { Play(Source.Calibrate, SelectedMic.Id); return; }
        if (error != null)
        {
            MicStatus.Text = engine.Mode != Source.Calibrate ? "无法检测输入。"
                : engine.Rounds == 4 ? "补测未通过，已保留上次设置。" : "校准未完成，已保留上次设置。";
            MicHint.Text = error;
            return;
        }
        MicStatus.Text = message != null ? $"{engine.Rounds} 轮完成 · {message}" : (engine.Mode == Source.MicCheck ? "检测已停止，麦克风已释放。" : "已取消校准，原设置不变。");
        MicHint.Text = message != null ? "补偿已应用。延迟是各台额外等待的时间，平衡仅衰减偏响的音箱。低音以 A 为基准。"
            : "检测输入时可以轻声说话，校准时请保持安静。";
    }

    void CloseCalibration(object sender, RoutedEventArgs args)
    {
        if (active != null) { dismissMic = true; calibrateNext = false; Stop(); return; }
        HideMic();
    }

    void HideMic()
    {
        dismissMic = false;
        MicPanel.Visibility = Visibility.Collapsed;
        MainView.IsEnabled = true;
        Align.Focus();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && SettingsPanel.Visibility == Visibility.Visible)
        {
            HideSettings(this, e); e.Handled = true; return;
        }
        if (e.Key == Key.Escape && SetupPanel.Visibility == Visibility.Visible)
        {
            HideSetup(this, e); e.Handled = true; return;
        }
        if (e.Key == Key.Escape && MicPanel.Visibility == Visibility.Visible && !MicChoice.IsDropDownOpen)
        {
            CloseCalibration(this, e); e.Handled = true; return;
        }
        base.OnPreviewKeyDown(e);
    }
}

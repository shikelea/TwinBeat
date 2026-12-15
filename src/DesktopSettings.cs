// SPDX-License-Identifier: AGPL-3.0-only
using System;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace TwinBeat;

record DesktopSettings(bool CloseToTray = false);

static class LoginStartup
{
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Name = "TwinBeat";
    internal const string Argument = "--startup";

    internal static string Command(string path)
    {
        if (Path.GetFileName(path).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("请从 TwinBeat.exe 打开双响后再设置自启动。");
        string command = $"\"{path}\" {Argument}";
        if (command.Length > 260) throw new InvalidOperationException("程序路径过长，请移至较短的路径。");
        return command;
    }

    static string Current => Command(Environment.ProcessPath ?? throw new InvalidOperationException("未找到程序路径。"));

    public static bool Enabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(Run);
        return string.Equals(key?.GetValue(Name) as string, Current, StringComparison.OrdinalIgnoreCase);
    }

    public static void Set(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(Run);
        if (enabled) key.SetValue(Name, Current, RegistryValueKind.String);
        else if (string.Equals(key.GetValue(Name) as string, Current, StringComparison.OrdinalIgnoreCase))
            key.DeleteValue(Name, false);
    }
}

public partial class MainWindow
{
    const string DesktopFile = "desktop.json";
    bool closeToTray;
    internal Func<bool>? SendToTray { get; set; }

    void SettingsMessage(string message)
    {
        SettingsError.Text = message;
        SettingsError.Visibility = message == "" ? Visibility.Collapsed : Visibility.Visible;
    }

    void OpenSettings(object sender, RoutedEventArgs args)
    {
        MainView.IsEnabled = false;
        SettingsPanel.Visibility = Visibility.Visible;
        SettingsMessage("");
        TraySwitch.IsChecked = closeToTray;
        if (!checking)
        {
            try { LoginSwitch.IsChecked = LoginStartup.Enabled(); LoginSwitch.IsEnabled = true; }
            catch (Exception ex) { LoginSwitch.IsEnabled = false; SettingsMessage("无法读取自启动设置。" + ex.Message); }
        }
        SettingsDone.Focus();
    }

    void ToggleLogin(object sender, RoutedEventArgs args)
    {
        if (checking) return;
        bool enabled = LoginSwitch.IsChecked == true;
        try
        {
            LoginStartup.Set(enabled);
            SettingsMessage("");
        }
        catch (Exception ex)
        {
            LoginSwitch.IsChecked = !enabled;
            SettingsMessage("自启动设置未保存。" + ex.Message);
        }
    }

    void ToggleTray(object sender, RoutedEventArgs args)
    {
        bool enabled = TraySwitch.IsChecked == true;
        try
        {
            if (!checking) Storage.Save(DesktopFile, new DesktopSettings(enabled));
            closeToTray = enabled;
            SettingsMessage("");
        }
        catch (Exception ex)
        {
            TraySwitch.IsChecked = closeToTray;
            SettingsMessage("托盘设置未保存。" + ex.Message);
        }
    }

    void HideSettings(object sender, RoutedEventArgs args)
    {
        SettingsPanel.Visibility = Visibility.Collapsed;
        MainView.IsEnabled = true;
        SettingsButton.Focus();
    }

    internal void Quit(object? sender, EventArgs args)
    {
        closing = true;
        Close();
    }

    internal void EndSession()
    {
        closing = true;
        Stop();
        SaveSettings();
    }

    void HandleClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!closing && closeToTray && SendToTray != null)
        {
            e.Cancel = true;
            if (!SendToTray()) return;
            if (SettingsPanel.Visibility == Visibility.Visible) HideSettings(this, new RoutedEventArgs());
            if (MicPanel.Visibility == Visibility.Visible) CloseCalibration(this, new RoutedEventArgs());
            if (active?.Mode == Source.Click) Stop();
            Hide();
            return;
        }
        if (active != null) { closing = true; e.Cancel = true; Stop(); return; }
        SaveSettings();
    }
}

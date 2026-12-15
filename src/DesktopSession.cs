// SPDX-License-Identifier: AGPL-3.0-only
using System;
using System.Drawing;
using System.Windows;
using Forms = System.Windows.Forms;

namespace TwinBeat;

// Defer device discovery until first open so Bluetooth has time to connect at login.
sealed class DesktopSession(Application app) : IDisposable
{
    MainWindow? window;
    Forms.NotifyIcon? tray;
    Forms.ContextMenuStrip? menu;
    Icon? icon;
    bool exiting;

    public void Open(bool resume = false)
    {
        if (exiting) return;
        if (window == null)
        {
            Route.Restore();
            window = new MainWindow { SendToTray = ShowTray };
            if (resume) window.Loaded += (_, _) => window.ResumeSystem();
            window.Closed += (_, _) => exiting = true;
        }
        if (!window.IsVisible) window.Show();
        if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
        window.Activate();
        if (tray != null) tray.Visible = false;
    }

    public bool ShowTray()
    {
        try
        {
            if (tray == null)
            {
                // Keep WPF in charge of dispatching audio completion callbacks.
                Forms.WindowsFormsSynchronizationContext.AutoInstall = false;
                icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? (Icon)SystemIcons.Application.Clone();
                menu = new Forms.ContextMenuStrip();
                menu.Items.Add("打开双响", null, (_, _) => Open());
                menu.Items.Add("退出双响", null, (_, _) =>
                {
                    exiting = true;
                    if (window == null) app.Shutdown();
                    else window.Quit(this, EventArgs.Empty);
                });
                tray = new Forms.NotifyIcon { Icon = icon, Text = "双响 · TwinBeat", ContextMenuStrip = menu };
                tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) Open(); };
            }
            tray.Visible = true;
            return true;
        }
        catch (Exception ex)
        {
            DisposeTray();
            MessageBox.Show("无法创建托盘图标，请检查 Windows 任务栏。\n" + ex.Message, "双响");
            return false;
        }
    }

    public void EndSession() => window?.EndSession();

    public void Dispose()
    {
        DisposeTray();
        if (window != null) Route.Restore();
    }

    void DisposeTray()
    {
        tray?.Dispose();
        menu?.Dispose();
        icon?.Dispose();
        tray = null;
        menu = null;
        icon = null;
    }
}

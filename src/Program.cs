// SPDX-License-Identifier: AGPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;

namespace TwinBeat;

static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Contains("--verify-cable") || args.Contains("--verify-voicemeeter"))
        {
            var folder = Directory.CreateTempSubdirectory("TwinBeat-check-");
            try
            {
                var package = args.Contains("--verify-voicemeeter") ? RelaySetup.Voice : RelaySetup.Cable;
                var setup = package.Prepare(folder);
                return File.Exists(setup) && (package == RelaySetup.Voice || File.Exists(Path.Combine(folder.FullName, "readme.txt"))) ? 0 : 1;
            }
            catch (Exception) { return 1; }
            finally { folder.Delete(true); }
        }
        if (args.Contains("--verify") || args.Contains("--silent-test"))
        {
            try { File.WriteAllText("checks.txt", Checks.Run(args.Contains("--silent-test"))); return 0; }
            catch (Exception e) { File.WriteAllText("checks.txt", e.ToString()); return 1; }
        }
        var app = new Application();
        if (args.Contains("--preview"))
        {
            try
            {
                var window = new MainWindow(preview: true);
                static void Render(MainWindow window, string path, int width, int height)
                {
                    var view = (FrameworkElement)window.Content;
                    var rect = new Rect(0, 0, width, height);
                    view.Measure(rect.Size);
                    view.Arrange(rect);
                    view.UpdateLayout();
                    var png = new System.Windows.Media.Imaging.RenderTargetBitmap(width, height, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                    var visual = new System.Windows.Media.DrawingVisual();
                    using (var dc = visual.RenderOpen())
                    {
                        dc.DrawRectangle(window.Background, null, rect);
                        dc.DrawRectangle(new System.Windows.Media.VisualBrush(view) { Stretch = System.Windows.Media.Stretch.None, ViewboxUnits = System.Windows.Media.BrushMappingMode.Absolute, Viewbox = rect }, null, rect);
                    }
                    png.Render(visual);
                    var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
                    encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(png));
                    using var output = File.Create(path);
                    encoder.Save(output);
                }
                Render(window, "preview.png", 770, 710);
                var trio = new MainWindow(preview: true);
                trio.PreviewTrio();
                Render(trio, "preview3.png", 1044, 770);
                trio.PreviewMic();
                Render(trio, "preview-mic.png", 1044, 770);
                var setup = new MainWindow(preview: true);
                setup.PreviewSetup();
                Render(setup, "preview-setup.png", 770, 710);
                window.PreviewSettings();
                Render(window, "preview-settings.png", 770, 710);
                window.CheckControls();
                return 0;
            }
            catch (Exception ex) { File.WriteAllText("preview-error.txt", ex.ToString()); return 1; }
        }
        bool login = args.Contains(LoginStartup.Argument);
        using var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\TwinBeat.Audio.Show");
        using var mutex = new Mutex(true, @"Local\TwinBeat.Audio.Router", out bool first);
        if (!first)
        {
            if (!login) show.Set();
            return 0;
        }
        using var session = new DesktopSession(app);
        var listener = ThreadPool.RegisterWaitForSingleObject(show, (_, _) =>
            app.Dispatcher.InvokeAsync(() => session.Open()), null, Timeout.Infinite, false);
        app.SessionEnding += (_, _) => session.EndSession();
        try
        {
            if (!login || !session.ShowTray()) session.Open(!login && args.Contains("--resume-system"));
            return app.Run();
        }
        catch (Exception e) { MessageBox.Show(e.GetBaseException().Message, "双响"); return 1; }
        finally { listener.Unregister(null); }
    }
}

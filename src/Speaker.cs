// SPDX-License-Identifier: AGPL-3.0-only
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace TwinBeat;

class Speaker
{
    public readonly ComboBox Endpoint = new(), Mode = new();
    public readonly Slider Volume, Bass, Treble;
    readonly Rectangle[] bars = new Rectangle[15];
    readonly Brush tint;
    public static SolidColorBrush Paint(string value)
    {
        var b = (SolidColorBrush)new BrushConverter().ConvertFromString(value)!;
        b.Freeze(); return b;
    }
    public Device? Selected => Endpoint.SelectedItem as Device;
    public Mix Settings(int delay = 0) => new((Channel)Math.Max(Mode.SelectedIndex, 0), (int)Volume.Value, (int)Bass.Value, (int)Treble.Value, delay);
    public void Apply(Mix m)
    {
        Mode.SelectedIndex = Math.Clamp((int)m.Mode, 0, (int)Channel.Center);
        Volume.Value = m.Volume; Bass.Value = m.Bass; Treble.Value = m.High;
    }

    public Speaker(Border card, string key, string color, string pale, Action change)
    {
        var body = new StackPanel();
        card.Child = body;
        tint = Paint(color);
        Grid header = new() { Height = 52 };
        Grid cone = new() { Width = 50, Height = 50, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var (size, fill) in new[] { (50, pale), (39, color), (31, "#192331"), (20, "#38475D"), (13, pale) })
            cone.Children.Add(new Ellipse { Width = size, Height = size, Fill = Paint(fill) });
        header.Children.Add(cone);
        var title = new StackPanel { Margin = new Thickness(59, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        title.Children.Add(new TextBlock { Text = "音箱 " + key, FontWeight = FontWeights.Bold, FontSize = 17 });
        var meter = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        for (int i = 0; i < bars.Length; i++)
        {
            bars[i] = new Rectangle { Width = 4, Height = 6, RadiusX = 1.5, RadiusY = 1.5, Fill = tint, Opacity = .22, Margin = new Thickness(0, 0, 2, 0) };
            meter.Children.Add(bars[i]);
        }
        title.Children.Add(meter); header.Children.Add(title);
        Mode.ItemsSource = new[] { "立体声", "仅左声道", "仅右声道", "合并单声道", "低音补强", "主箱保低频", "自然左声道", "自然右声道", "中置补声" };
        Mode.Width = 127; Mode.HorizontalAlignment = HorizontalAlignment.Right;
        Mode.Background = Paint(pale);
        Mode.SelectedIndex = 0;
        Mode.SelectionChanged += (_, _) => change();
        header.Children.Add(Mode); body.Children.Add(header);
        Endpoint.Margin = new Thickness(0, 12, 0, 8);
        Endpoint.SelectionChanged += (_, _) => { Endpoint.ToolTip = Selected?.Name; change(); };
        body.Children.Add(Endpoint);
        Slider Row(string name, bool volume)
        {
            var row = new Grid { Height = 39 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
            row.ColumnDefinitions.Add(new ColumnDefinition());
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(66) });
            row.Children.Add(new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center, Foreground = Paint("#566376") });
            var label = new TextBlock { FontFamily = new FontFamily("Segoe UI Semibold"), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            Grid.SetColumn(label, 2); row.Children.Add(label);
            if (!volume)
            {
                var mark = new Rectangle { Fill = Paint("#CBD3DF"), Height = 14, Width = 2 };
                Grid.SetColumn(mark, 1); row.Children.Add(mark);
            }
            var slider = new Slider { Minimum = volume ? 0 : -12, Maximum = volume ? 100 : 12, Foreground = tint, TickFrequency = 1, LargeChange = volume ? 5 : 1, ToolTip = "双击恢复默认值" };
            System.Windows.Automation.AutomationProperties.SetName(slider, key + name);
            Grid.SetColumn(slider, 1); row.Children.Add(slider);
            body.Children.Add(row);
            void Update() => label.Text = volume ? $"{slider.Value:0}%" : $"{slider.Value:+0;-0;0} dB";
            slider.Value = volume ? 55 : 0; Update();
            slider.ValueChanged += (_, _) => { Update(); change(); };
            slider.MouseDoubleClick += (_, _) => slider.Value = volume ? 55 : 0;
            return slider;
        }
        Volume = Row("音量", true); Bass = Row("低音", false); Treble = Row("高音", false);
    }
    public void Level(float peak)
    {
        int count = peak < .0005 ? 0 : (int)Math.Clamp(15 + 5 * Math.Log10(peak), 1, 15);
        for (int i = 0; i < bars.Length; i++) bars[i].Opacity = i < count ? 1 : .22;
    }
}

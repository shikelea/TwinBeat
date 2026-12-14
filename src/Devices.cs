// SPDX-License-Identifier: AGPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.Json;
using NAudio.CoreAudioApi;

namespace TwinBeat;

record Device(string Id, string Name, bool Bluetooth, bool Virtual)
{
    public static (Device? A, Device? B) ResolvePair(Device[] available, string? savedA, string? savedB)
    {
        var a = available.FirstOrDefault(d => d.Id == savedA);
        var b = available.FirstOrDefault(d => d.Id == savedB && d != a);
        // Leave a disconnected device's slot empty. Don't silently route its audio elsewhere.
        if (savedA == null) a = available.FirstOrDefault(d => d.Bluetooth && d != b);
        if (savedB == null) b = available.FirstOrDefault(d => d.Bluetooth && d != a);
        return (a, b);
    }
    // Never switch to a different microphone when a saved device is absent.
    public static Device? Microphone(Device[] devices, string? saved)
    {
        if (saved != null) return devices.FirstOrDefault(d => d.Id == saved && !d.Virtual);
        var eligible = devices.Where(d => !d.Bluetooth && !d.Virtual);
        return eligible.FirstOrDefault(d => d.Name.Contains("阵列") || d.Name.Contains("Array", StringComparison.OrdinalIgnoreCase))
            ?? eligible.FirstOrDefault();
    }
    public static int InitialVolume(float hardwareVolume) => hardwareVolume >= .8f ? 18 : 35;
    public static Device? Third(Device[] devices, Device? a, Device? b, string? saved) =>
        devices.FirstOrDefault(d => d != a && d != b && (saved == null ? d.Bluetooth : d.Id == saved));
    public bool IsCable => Virtual && Name.Contains("CABLE Input", StringComparison.OrdinalIgnoreCase);
    public bool IsVoiceMeeter => Virtual && Name.Contains("VoiceMeeter", StringComparison.OrdinalIgnoreCase);
    public static Device? Relay(Device[] options, string? saved) => options.FirstOrDefault(d => d.Id == saved)
        ?? options.FirstOrDefault(d => d.IsCable)
        ?? options.FirstOrDefault(d => d.IsVoiceMeeter && d.Name.Contains("VoiceMeeter Input", StringComparison.OrdinalIgnoreCase))
        ?? options.FirstOrDefault(d => d.Virtual);
    public override string ToString() => Name;
    public static Device[] List(DataFlow flow = DataFlow.Render)
    {
        using var e = new MMDeviceEnumerator();
        var devices = new List<Device>();
        foreach (var d in e.EnumerateAudioEndPoints(flow, DeviceState.Active))
            using (d)
            {
                try
                {
                    string path = d.Properties[PropertyKeys.PKEY_Device_ControllerDeviceId]?.Value?.ToString() ?? "";
                    string name = d.FriendlyName;
                    bool bt = path.Contains("BTH", StringComparison.OrdinalIgnoreCase);
                    if (bt && !string.IsNullOrWhiteSpace(d.DeviceFriendlyName)) name = d.DeviceFriendlyName;
                    devices.Add(new Device(d.ID, name, bt, name.Contains("VoiceMeeter", StringComparison.OrdinalIgnoreCase)
                        || name.Contains("CABLE Input", StringComparison.OrdinalIgnoreCase)
                        || (flow == DataFlow.Capture && (name.Contains("CABLE Output", StringComparison.OrdinalIgnoreCase)
                            || name.Contains("Steam Streaming Microphone", StringComparison.OrdinalIgnoreCase)))));
                }
                catch (COMException) { } // disconnected while enumerating
            }
        return devices.OrderByDescending(d => d.Bluetooth).ToArray();
    }
    public static string Default(Role role = Role.Multimedia)
    {
        using var e = new MMDeviceEnumerator();
        if (!e.HasDefaultAudioEndpoint(DataFlow.Render, role)) return "";
        using var d = e.GetDefaultAudioEndpoint(DataFlow.Render, role);
        return d.ID;
    }
}

static class Storage
{
    public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TwinBeat");
    public static T? Load<T>(string file) where T : class
    {
        try { return JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(Folder, file))); }
        catch { return null; }
    }
    public static void Save(string file, object data)
    {
        Directory.CreateDirectory(Folder);
        string path = Path.Combine(Folder, file);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(data));
        File.Move(path + ".tmp", path, true);
    }
}

// Isolate Windows' optional default-endpoint switch. No change to communications.
[ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("F8679F50-850A-41CF-9C72-430F290290C8")]
interface IPolicyConfig
{
    void GetMixFormat(); void GetDeviceFormat(); void ResetDeviceFormat();
    void SetDeviceFormat(); void GetProcessingPeriod(); void SetProcessingPeriod();
    void GetShareMode(); void SetShareMode(); void GetPropertyValue(); void SetPropertyValue();
    [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, Role role);
}

record Route(string Bridge, string ConsoleId, string MusicId, float? OldLevel = null, float? AppliedLevel = null)
{
    public static (float Applied, float Reference) Levels(float original, float bridge, bool muted)
        => (muted ? 0 : Math.Min(original, bridge), Math.Max(.05f, original));

    public static float ControlGain(float value, float reference, bool muted)
    {
        if (muted || value <= 0) return 0;
        // Preserve the starting loudness, cap the extra headroom at +6 dB.
        float start = Math.Clamp(reference, .05f, 1);
        return value <= start ? value / start : 1 + (value - start) / Math.Max(.25f, 1 - start);
    }
    const string FileName = "restore.json";
    static void Set(string id, Role role)
    {
        var type = Type.GetTypeFromCLSID(new Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9"), true)!;
        var policy = (IPolicyConfig)Activator.CreateInstance(type)!;
        try { Marshal.ThrowExceptionForHR(policy.SetDefaultEndpoint(id, role)); }
        finally { Marshal.ReleaseComObject(policy); }
    }
    public static float? Begin(Device device)
    {
        string bridge = device.Id;
        if (!Restore()) throw new InvalidOperationException("请先在 Windows 声音设置中选回原来的扬声器。");
        var route = new Route(bridge, Device.Default(Role.Console), Device.Default());
        using var e = new MMDeviceEnumerator();
        using var target = e.GetDevice(bridge);
        var volume = target.AudioEndpointVolume;
        float reference = volume.MasterVolumeLevelScalar;
        if (route.ConsoleId == bridge && route.MusicId == bridge)
            return device.Virtual ? volume.MasterVolumeLevelScalar : null;
        if (route.ConsoleId == "" || route.MusicId == "") throw new InvalidOperationException("请先选择 Windows 默认扬声器。");
        if (device.Virtual && route.MusicId != bridge)
        {
            using var original = e.GetDevice(route.MusicId);
            float old = volume.MasterVolumeLevelScalar;
            var levels = Levels(original.AudioEndpointVolume.MasterVolumeLevelScalar, old, original.AudioEndpointVolume.Mute);
            reference = levels.Reference;
            route = route with { OldLevel = old, AppliedLevel = levels.Applied };
        }
        Storage.Save(FileName, route);
        try
        {
            if (route.AppliedLevel is float start && start < route.OldLevel) volume.MasterVolumeLevelScalar = start;
            if (route.ConsoleId != bridge) Set(bridge, Role.Console);
            if (route.MusicId != bridge) Set(bridge, Role.Multimedia);
            return device.Virtual ? reference : null;
        }
        catch { Restore(); throw new InvalidOperationException("无法自动切换，请手动把 Windows 默认输出设为中转设备再试。"); }
    }
    public static bool Restore()
    {
        var r = Storage.Load<Route>(FileName);
        if (r is null) return true;
        try
        {
            bool console = Device.Default(Role.Console) == r.Bridge, music = Device.Default() == r.Bridge;
            if (console && r.ConsoleId != r.Bridge) Set(r.ConsoleId, Role.Console);
            if (music && r.MusicId != r.Bridge) Set(r.MusicId, Role.Multimedia);
            if (r.OldLevel is float old && r.AppliedLevel is float start && old > start
                && Device.Default() != r.Bridge && Device.Default(Role.Console) != r.Bridge)
            {
                using var e = new MMDeviceEnumerator();
                // A missing bridge must not block the next start after the default was restored.
                if (Device.List().Any(d => d.Id == r.Bridge))
                {
                    using var target = e.GetDevice(r.Bridge);
                    var v = target.AudioEndpointVolume;
                    if (Math.Abs(v.MasterVolumeLevelScalar - start) < .002) v.MasterVolumeLevelScalar = old;
                }
            }
            File.Delete(Path.Combine(Storage.Folder, FileName));
            return true;
        }
        catch { return false; }
    }
}

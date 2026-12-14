// SPDX-License-Identifier: AGPL-3.0-only
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace TwinBeat;

sealed record RelaySetup(string Name, string Archive, int Size, string Digest, string Installer, string Endpoint, string Website)
{
    public static readonly RelaySetup Cable = new("VB-CABLE", "VBCABLE_Driver_Pack46.zip", 1_324_680,
        "BC44E8974191A5A2427D6C979E2DAB08DBB09925F3F435DFA2F0BA3E45B6EB90", "VBCABLE_Setup_x64.exe",
        "CABLE Input", "www.vb-cable.com");
    public static readonly RelaySetup Voice = new("VoiceMeeter Standard", "VoicemeeterSetup_v1130.zip", 22_631_779,
        "75E797B24DD851F487C733F83CDAB49F26AAA3D828DA054B7AB31B56A1165ACF", "voicemeetersetup.exe",
        "VoiceMeeter Input", "www.voicemeeter.com");

    public string Package => Path.Combine(AppContext.BaseDirectory, "drivers", Archive);
    public bool Valid(byte[] bytes) => bytes.Length == Size && Convert.ToHexString(SHA256.HashData(bytes)) == Digest;

    // Keep the validated bytes in memory. Never launch a loose executable from the release folder.
    public string Prepare(DirectoryInfo folder)
    {
        using var input = File.OpenRead(Package);
        if (input.Length != Size) throw new InvalidDataException("驱动包大小异常，请重新下载完整发行包。");
        byte[] bytes = new byte[input.Length];
        input.ReadExactly(bytes);
        if (!Valid(bytes)) throw new InvalidDataException("驱动包校验失败，请重新下载完整发行包。");
        using var archive = new ZipArchive(new MemoryStream(bytes));
        archive.ExtractToDirectory(folder.FullName);
        return Path.Combine(folder.FullName, Installer);
    }

    public async Task Launch()
    {
        var folder = Directory.CreateTempSubdirectory("TwinBeat-");
        try
        {
            var setup = await Task.Run(() => Prepare(folder));
            using var process = Process.Start(new ProcessStartInfo(setup)
            {
                WorkingDirectory = folder.FullName, UseShellExecute = true, Verb = "runas"
            }) ?? throw new InvalidOperationException($"无法启动 {Name} 安装程序。");
            await process.WaitForExitAsync();
        }
        finally
        {
            try { folder.Delete(true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}

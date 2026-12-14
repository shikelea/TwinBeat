// SPDX-License-Identifier: AGPL-3.0-only
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace TwinBeat;

static class CableSetup
{
    public static string Package => Path.Combine(AppContext.BaseDirectory, "drivers", "VBCABLE_Driver_Pack46.zip");
    const string Digest = "BC44E8974191A5A2427D6C979E2DAB08DBB09925F3F435DFA2F0BA3E45B6EB90";
    public static bool Valid(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)) == Digest;

    // Keep the validated bytes in memory. Never launch a loose executable from the release folder.
    public static string Prepare(string package, DirectoryInfo folder)
    {
        using var input = File.OpenRead(package);
        if (input.Length != 1_324_680) throw new InvalidDataException("驱动包大小异常，请重新下载完整发行包。");
        byte[] bytes = new byte[input.Length];
        input.ReadExactly(bytes);
        if (!Valid(bytes)) throw new InvalidDataException("驱动包校验失败，请重新下载完整发行包。");
        using var archive = new ZipArchive(new MemoryStream(bytes));
        archive.ExtractToDirectory(folder.FullName);
        return Path.Combine(folder.FullName, "VBCABLE_Setup_x64.exe");
    }

    public static async Task Launch()
    {
        var folder = Directory.CreateTempSubdirectory("TwinBeat-");
        try
        {
            var setup = Prepare(Package, folder);
            using var process = Process.Start(new ProcessStartInfo(setup)
            {
                WorkingDirectory = folder.FullName, UseShellExecute = true, Verb = "runas"
            }) ?? throw new InvalidOperationException("无法启动 VB-CABLE 安装程序。");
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

# TwinBeat · 双响

Copyright © 2026 shikelea and TwinBeat contributors.

TwinBeat is distributed under the GNU Affero General Public License, version 3 only (AGPL-3.0-only), without warranty. See LICENSE for the full terms.

For published builds, the [release page](https://github.com/shikelea/TwinBeat/releases) includes the corresponding source and build scripts.

## Third-party components

| Component | License and notices |
| --- | --- |
| [NAudio.Core and NAudio.Wasapi 2.2.1](https://github.com/naudio/NAudio/tree/v2.2.1) | MIT, see licenses/NAudio.txt |
| Windows media session notifications via [Windows SDK for .NET](https://www.nuget.org/packages/Microsoft.Windows.SDK.NET.Ref/10.0.26100.57) | [Windows SDK terms](https://aka.ms/WinSDKLicenseURL). [C#/WinRT](https://github.com/microsoft/CsWinRT) runtime under MIT, see licenses/CsWinRT.txt |
| [.NET runtime](https://github.com/dotnet/runtime), [WPF](https://github.com/dotnet/wpf) and [Windows Forms](https://github.com/dotnet/winforms) (notification area icon and menu) | MIT and third-party notices, included in the binary distribution under licenses/ |

## Optional system audio packages

The Windows distribution includes the unmodified [VB-CABLE standard package](https://www.vb-cable.com/) by VB-Audio (Vincent Burel), separately in **drivers/VBCABLE_Driver_Pack46.zip**. The driver remains under its own license in the original archive’s readme.txt. VB-CABLE is a donationware, all participations are welcome. Review [donations, professional licensing and redistribution terms](https://vb-audio.com/Services/licensing.htm) before deployment. The driver is optional and installed separately by the user.

[Official archive](https://download.vb-audio.com/Download_CABLE/VBCABLE_Driver_Pack46.zip) · SHA-256 BC44E8974191A5A2427D6C979E2DAB08DBB09925F3F435DFA2F0BA3E45B6EB90

The Windows download also includes the unmodified [Voicemeeter Standard](https://www.voicemeeter.com/) 1.1.3.0 ZIP from VB-Audio (Vincent Burel) in **drivers/VoicemeeterSetup_v1130.zip**. Voicemeeter is a donationware, all participations are welcome. Please [support VB-Audio or purchase a license](https://vb-audio.com/Services/licensing.htm). Review the vendor’s professional licensing and distribution rules before organizational deployment.

[Original Voicemeeter archive](https://download.vb-audio.com/Download_CABLE/VoicemeeterSetup_v1130.zip) · SHA-256 75E797B24DD851F487C733F83CDAB49F26AAA3D828DA054B7AB31B56A1165ACF

These optional packages remain under their own licenses. TwinBeat is an independent project. Windows is not included.

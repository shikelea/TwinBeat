# SPDX-License-Identifier: AGPL-3.0-only
[CmdletBinding()]
param([switch]$Hardware, [string]$Source)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $project = 'src/TwinBeat.csproj'
    $props = ([xml](Get-Content -Raw $project)).Project.PropertyGroup
    $runtime = $props.RuntimeFrameworkVersion.InnerText
    $name = "TwinBeat-v$($props.Version)-win-x64"
    $out = Join-Path $PWD 'artifacts'
    $stage = Join-Path $out ([guid]::NewGuid().ToString('N'))
    $package = Join-Path $stage $name
    $licenses = Join-Path $package 'licenses'
    New-Item -ItemType Directory -Path $licenses -Force | Out-Null
    $flags = @('-r','win-x64','-p:SelfContained=true','-p:PublishSingleFile=true','-p:EnableSingleFileAnalyzer=false')
    $feed = @()
    if ($Source) { $feed = @('--source', $Source) }
    dotnet restore $project --locked-mode @flags @feed
    if ($LASTEXITCODE) { throw 'Restore failed' }
    dotnet publish $project -c Release --no-restore @flags -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:UseSharedCompilation=false -o $package
    if ($LASTEXITCODE) { throw 'Publish failed' }
    $exe = Join-Path $package 'TwinBeat.exe'
    # Preserve both original vendor archives. CI only verifies and extracts them.
    $drivers = New-Item -ItemType Directory -Path (Join-Path $package 'drivers')
    foreach ($driver in @('VBCABLE_Driver_Pack46.zip','VoicemeeterSetup_v1130.zip')) {
        $cached = Join-Path $out $driver
        if (!(Test-Path -LiteralPath $cached)) {
            $cached = Join-Path $stage $driver
            Invoke-WebRequest -Uri "https://download.vb-audio.com/Download_CABLE/$driver" -OutFile $cached -MaximumRetryCount 3 -RetryIntervalSec 5 -TimeoutSec 180
        }
        Copy-Item -LiteralPath $cached -Destination $drivers.FullName
    }
    $tests = @('--verify-cable','--verify-voicemeeter','--verify','--preview')
    if ($Hardware) { $tests += '--silent-test' }
    foreach ($test in $tests) {
        $process = Start-Process -FilePath $exe -ArgumentList $test -WindowStyle Hidden -WorkingDirectory $stage -Wait -PassThru
        if ($test -in @('--verify-cable','--verify-voicemeeter')) {
            if ($process.ExitCode -ne 0) { throw "$test failed. Check the upstream archive and pinned SHA-256." }
            Write-Host "PASS $test original archive and installer extraction"
            continue
        }
        $report = if ($test -eq '--preview') { 'preview-error.txt' } else { 'checks.txt' }
        if (Test-Path (Join-Path $stage $report)) { Get-Content (Join-Path $stage $report) }
        if ($process.ExitCode -ne 0) { throw "$test failed with exit code $($process.ExitCode)" }
    }
    Copy-Item (Join-Path $stage 'preview.png') $out
    Copy-Item (Join-Path $stage 'preview3.png') $out
    Copy-Item (Join-Path $stage 'preview-mic.png') $out
    Copy-Item (Join-Path $stage 'preview-setup.png') $out
    Copy-Item (Join-Path $stage 'preview-settings.png') $out
    Copy-Item (Join-Path $stage 'checks.txt') $out
    $cache = (Get-Content -Raw src/obj/project.assets.json | ConvertFrom-Json).project.restore.packagesPath
    $core = Join-Path $cache "microsoft.netcore.app.runtime.win-x64/$runtime"
    $desktop = Join-Path $cache "microsoft.windowsdesktop.app.runtime.win-x64/$runtime"
    Copy-Item "$core/LICENSE.TXT" "$licenses/DotNet.txt"
    Copy-Item "$core/THIRD-PARTY-NOTICES.TXT" $licenses
    Copy-Item "$desktop/LICENSE" "$licenses/WindowsDesktop.txt"
    Copy-Item licenses/NAudio.txt,licenses/CsWinRT.txt $licenses
    Copy-Item LICENSE,NOTICE.md,docs/guide.md,docs/guide.en.md $package
    $zip = Join-Path $out "$name.zip"
    Compress-Archive -LiteralPath $package -DestinationPath $zip -Force
    $hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $name.zip" | Set-Content -Encoding ascii -LiteralPath "$zip.sha256"
    Write-Host "Built $zip ($hash)"
} finally { Pop-Location }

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
    $tests = @('--verify','--preview')
    if ($Hardware) { $tests += '--silent-test' }
    foreach ($test in $tests) {
        $process = Start-Process -FilePath $exe -ArgumentList $test -WindowStyle Hidden -WorkingDirectory $stage -Wait -PassThru
        $report = if ($test -eq '--preview') { 'preview-error.txt' } else { 'checks.txt' }
        if (Test-Path (Join-Path $stage $report)) { Get-Content (Join-Path $stage $report) }
        if ($process.ExitCode -ne 0) { throw "$test failed with exit code $($process.ExitCode)" }
    }
    Copy-Item (Join-Path $stage 'preview.png') $out
    Copy-Item (Join-Path $stage 'checks.txt') $out
    $cache = (Get-Content -Raw src/obj/project.assets.json | ConvertFrom-Json).project.restore.packagesPath
    $core = Join-Path $cache "microsoft.netcore.app.runtime.win-x64/$runtime"
    $desktop = Join-Path $cache "microsoft.windowsdesktop.app.runtime.win-x64/$runtime"
    Copy-Item "$core/LICENSE.TXT" "$licenses/DotNet.txt"
    Copy-Item "$core/THIRD-PARTY-NOTICES.TXT" $licenses
    Copy-Item "$desktop/LICENSE" "$licenses/WindowsDesktop.txt"
    Copy-Item licenses/NAudio.txt $licenses
    Copy-Item LICENSE,NOTICE.md,docs/guide.md,docs/guide.en.md $package
    $zip = Join-Path $out "$name.zip"
    Compress-Archive -LiteralPath $package -DestinationPath $zip -Force
    $hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $name.zip" | Set-Content -Encoding ascii -LiteralPath "$zip.sha256"
    Write-Host "Built $zip ($hash)"
} finally { Pop-Location }

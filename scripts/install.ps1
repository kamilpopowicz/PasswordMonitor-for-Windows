<#
.SYNOPSIS
  Quick per-user installer for PasswordMonitor for Windows (no admin rights required).
.DESCRIPTION
  Downloads the latest PasswordMonitorForWindows-x64.zip and .sha256 from GitHub Releases,
  verifies SHA-256 integrity, installs to %LOCALAPPDATA%\Programs\PasswordMonitor,
  creates a Start Menu shortcut, and launches the app.
#>
[CmdletBinding()]
param(
    [switch]$IncludePrerelease
)

$ErrorActionPreference = "Stop"
$Repo = "kamilpopowicz/PasswordMonitor-for-Windows"
$AssetName = "PasswordMonitorForWindows-x64.zip"
$HashAssetName = "$AssetName.sha256"
$InstallDir = Join-Path $env:LOCALAPPDATA "Programs\PasswordMonitor"
$ExePath = Join-Path $InstallDir "PasswordMonitor.Windows.App.exe"

Write-Host "Checking latest PasswordMonitor for Windows release..." -ForegroundColor Cyan
$headers = @{ "User-Agent" = "PasswordMonitor-Windows-Installer" }

$release = $null
if (-not $IncludePrerelease) {
    try {
        $release = Invoke-RestMethod -Uri "https://api.github.com/repos/$Repo/releases/latest" -Headers $headers
    } catch {
        # Fallback to latest non-draft pre-release while 0.9.x RC is active.
        $release = $null
    }
}

if ($null -eq $release) {
    $allReleases = Invoke-RestMethod -Uri "https://api.github.com/repos/$Repo/releases?per_page=10" -Headers $headers
    $release = $allReleases | Where-Object { -not $_.draft } | Select-Object -First 1
}

if ($null -eq $release) {
    throw "No published GitHub Release was found for $Repo."
}

$zipAsset = $release.assets | Where-Object { $_.name -eq $AssetName } | Select-Object -First 1
$hashAsset = $release.assets | Where-Object { $_.name -eq $HashAssetName } | Select-Object -First 1
if ($null -eq $zipAsset -or $null -eq $hashAsset) {
    throw "Release $($release.tag_name) is missing required assets ($AssetName / $HashAssetName)."
}

$tmpDir = Join-Path ([System.IO.Path]::GetTempPath()) ("PasswordMonitorInstall_" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Force -Path $tmpDir | Out-Null

try {
    $zipPath = Join-Path $tmpDir $AssetName
    $hashPath = Join-Path $tmpDir $HashAssetName

    Write-Host "Downloading $($release.tag_name) ($AssetName)..." -ForegroundColor Cyan
    Invoke-WebRequest -Uri $zipAsset.browser_download_url -OutFile $zipPath -Headers $headers
    Invoke-WebRequest -Uri $hashAsset.browser_download_url -OutFile $hashPath -Headers $headers

    $expectedHash = ((Get-Content $hashPath -Raw).Trim() -split '\s+')[0].ToLowerInvariant()
    $actualHash = (Get-FileHash $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($expectedHash -ne $actualHash) {
        throw "SHA-256 verification failed! Expected: $expectedHash, Actual: $actualHash"
    }
    Write-Host "SHA-256 verified OK." -ForegroundColor Green

    # Stop any running instance cleanly before replacing files.
    Get-Process -Name "PasswordMonitor.Windows.App" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 400

    $extractDir = Join-Path $tmpDir "extract"
    Expand-Archive -Path $zipPath -DestinationPath $extractDir -Force

    if (Test-Path $InstallDir) {
        Remove-Item -Path $InstallDir -Recurse -Force
    }
    New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
    Copy-Item -Path (Join-Path $extractDir "*") -Destination $InstallDir -Recurse -Force

    if (-not (Test-Path $ExePath)) {
        throw "Installed executable not found at $ExePath."
    }

    # Create per-user Start Menu shortcut.
    $startMenuDir = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"
    $shortcutPath = Join-Path $startMenuDir "PasswordMonitor.lnk"
    $wsh = New-Object -ComObject WScript.Shell
    $shortcut = $wsh.CreateShortcut($shortcutPath)
    $shortcut.TargetPath = $ExePath
    $shortcut.WorkingDirectory = $InstallDir
    $shortcut.Description = "PasswordMonitor for Windows"
    $shortcut.Save()

    Write-Host "Installed PasswordMonitor $($release.tag_name) to $InstallDir" -ForegroundColor Green
    Write-Host "Launching PasswordMonitor..." -ForegroundColor Cyan
    Start-Process -FilePath $ExePath -WorkingDirectory $InstallDir
} finally {
    if (Test-Path $tmpDir) {
        Remove-Item -Path $tmpDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

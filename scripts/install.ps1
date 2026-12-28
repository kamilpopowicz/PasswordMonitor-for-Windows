<#
.SYNOPSIS
  Quick per-user installer for PasswordMonitor for Windows (no admin rights required).
.DESCRIPTION
  Downloads the latest PasswordMonitorForWindows-x64.zip and .sha256 from GitHub Releases,
  verifies SHA-256 integrity, installs to %LOCALAPPDATA%\Programs\PasswordMonitor,
  registers a per-user Add/Remove Programs (Installed Apps) entry + Start Menu shortcut,
  and launches the app.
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
$UninstallScriptPath = Join-Path $InstallDir "uninstall.ps1"
$ArpRegPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\PasswordMonitor"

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

$displayVersion = ($release.tag_name -replace '^v', '')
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

    # Write per-user uninstaller script invoked by Windows Installed Apps / Add or Remove Programs.
    $uninstallScript = @'
$ErrorActionPreference = "SilentlyContinue"
Get-Process -Name "PasswordMonitor.Windows.App" | Stop-Process -Force
Start-Sleep -Milliseconds 400

Remove-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run" -Name "PasswordMonitorForWindows" -Force
Remove-Item -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\PasswordMonitor" -Recurse -Force

$shortcut = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\PasswordMonitor.lnk"
if (Test-Path $shortcut) { Remove-Item -Path $shortcut -Force }

$dataDir = Join-Path $env:LOCALAPPDATA "PasswordMonitor"
if (Test-Path $dataDir) { Remove-Item -Path $dataDir -Recurse -Force }

$installDir = Join-Path $env:LOCALAPPDATA "Programs\PasswordMonitor"
if (Test-Path $installDir) {
    Start-Process -FilePath "cmd.exe" -ArgumentList "/c ping -n 3 127.0.0.1 >nul & rmdir /s /q `"$installDir`"" -WindowStyle Hidden
}
'@
    Set-Content -Path $UninstallScriptPath -Value $uninstallScript -Encoding UTF8

    # Register per-user Add/Remove Programs (Windows Installed Apps) entry (no admin required).
    $sizeBytes = (Get-ChildItem -Path $InstallDir -Recurse -File | Measure-Object -Property Length -Sum).Sum
    $sizeKb = [int][Math]::Ceiling(($sizeBytes) / 1024.0)
    $uninstallCmd = "powershell.exe -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$UninstallScriptPath`""

    New-Item -Path $ArpRegPath -Force | Out-Null
    Set-ItemProperty -Path $ArpRegPath -Name "DisplayName" -Value "PasswordMonitor for Windows" -Type String
    Set-ItemProperty -Path $ArpRegPath -Name "DisplayVersion" -Value $displayVersion -Type String
    Set-ItemProperty -Path $ArpRegPath -Name "Publisher" -Value "Kamil Popowicz" -Type String
    Set-ItemProperty -Path $ArpRegPath -Name "InstallLocation" -Value $InstallDir -Type String
    Set-ItemProperty -Path $ArpRegPath -Name "DisplayIcon" -Value "$ExePath,0" -Type String
    Set-ItemProperty -Path $ArpRegPath -Name "URLInfoAbout" -Value "https://github.com/$Repo" -Type String
    Set-ItemProperty -Path $ArpRegPath -Name "UninstallString" -Value $uninstallCmd -Type String
    Set-ItemProperty -Path $ArpRegPath -Name "NoModify" -Value 1 -Type DWord
    Set-ItemProperty -Path $ArpRegPath -Name "NoRepair" -Value 1 -Type DWord
    Set-ItemProperty -Path $ArpRegPath -Name "EstimatedSize" -Value $sizeKb -Type DWord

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
    Write-Host "Registered in Windows Installed Apps (per-user, no admin required)." -ForegroundColor Green
    Write-Host "Launching PasswordMonitor..." -ForegroundColor Cyan
    Start-Process -FilePath $ExePath -WorkingDirectory $InstallDir
} finally {
    if (Test-Path $tmpDir) {
        Remove-Item -Path $tmpDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

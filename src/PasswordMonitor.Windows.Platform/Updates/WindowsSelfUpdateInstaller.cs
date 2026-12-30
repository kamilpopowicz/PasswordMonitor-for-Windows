using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.Versioning;
using System.Text;
using System.Text.Json;
using PasswordMonitor.Windows.Core.Diagnostics;
using PasswordMonitor.Windows.Core.Maintenance;
using PasswordMonitor.Windows.Core.Updates;
using PasswordMonitor.Windows.Platform.Security;

namespace PasswordMonitor.Windows.Platform.Updates;

public sealed record SelfUpdateInstallResult(
    bool Succeeded,
    string? DiagnosticCode,
    string? FailureReason);

/// <summary>
/// Persists per-user update check cooldown state and applies cryptographically verified
/// unpackaged self-updates in %LOCALAPPDATA%\Programs\PasswordMonitor without admin rights.
/// </summary>
[SupportedOSPlatform("windows10.0.19041.0")]
public sealed class WindowsSelfUpdateInstaller
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _stateFilePath;

    public WindowsSelfUpdateInstaller(string? appDataRoot = null)
    {
        string root = string.IsNullOrWhiteSpace(appDataRoot)
            ? UserAclHelper.GetPerUserAppDataRoot()
            : appDataRoot;
        _stateFilePath = Path.Combine(root, "State", "update-state.json");
    }

    public UpdatePersistedState LoadState()
    {
        try
        {
            if (!File.Exists(_stateFilePath))
            {
                return new UpdatePersistedState();
            }

            string json = File.ReadAllText(_stateFilePath);
            return JsonSerializer.Deserialize<UpdatePersistedState>(json) ?? new UpdatePersistedState();
        }
        catch (IOException)
        {
            return new UpdatePersistedState();
        }
        catch (JsonException)
        {
            return new UpdatePersistedState();
        }
    }

    public void SaveState(UpdatePersistedState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        try
        {
            string? dir = Path.GetDirectoryName(_stateFilePath);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                UserAclHelper.EnsureOwnerOnlyDirectory(dir);
            }

            string json = JsonSerializer.Serialize(state, JsonOptions);
            File.WriteAllText(_stateFilePath, json, Encoding.UTF8);
        }
        catch (IOException)
        {
            // Non-fatal state persistence error.
        }
    }

    public async Task<SelfUpdateInstallResult> DownloadVerifyAndStageUpdateAsync(
        GitHubReleaseUpdateClient client,
        UpdateCheckOutcome outcome,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(outcome);

        if (!outcome.Succeeded || !outcome.UpdateAvailable || outcome.VerifiedEnvelope is null || outcome.PayloadDownloadUri is null)
        {
            return new SelfUpdateInstallResult(false, DiagnosticCode.UpdateInstallFailed, "No verified update candidate is available.");
        }

        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string programsRoot = Path.Combine(localAppData, "Programs");
        string installDir = Path.Combine(programsRoot, "PasswordMonitor");
        if (!UninstallPathGuard.IsSafeUninstallInstallDirectory(installDir, programsRoot))
        {
            return new SelfUpdateInstallResult(false, DiagnosticCode.UpdateInstallFailed, "Install directory failed path safety validation.");
        }

        string stagingRoot = Path.Combine(Path.GetTempPath(), $"PasswordMonitorUpdate_{Guid.NewGuid():N}");
        string zipPath = Path.Combine(stagingRoot, outcome.VerifiedEnvelope.Manifest.AssetName);
        string extractedDir = Path.Combine(stagingRoot, "extracted");

        try
        {
            System.IO.Directory.CreateDirectory(stagingRoot);
            UpdateDownloadResult download = await client
                .DownloadAndVerifyPayloadAsync(
                    outcome.PayloadDownloadUri,
                    outcome.VerifiedEnvelope.Manifest.AssetSha256,
                    zipPath,
                    cancellationToken)
                .ConfigureAwait(false);

            if (!download.Succeeded)
            {
                return new SelfUpdateInstallResult(false, download.DiagnosticCode, download.FailureReason);
            }

            ZipFile.ExtractToDirectory(zipPath, extractedDir, overwriteFiles: true);
            string stagedExe = Path.Combine(extractedDir, "PasswordMonitor.Windows.App.exe");
            if (!File.Exists(stagedExe))
            {
                return new SelfUpdateInstallResult(false, DiagnosticCode.UpdateInstallFailed, "Extracted archive does not contain PasswordMonitor.Windows.App.exe.");
            }

            string applyScriptPath = Path.Combine(stagingRoot, "apply-update.ps1");
            int currentPid = Environment.ProcessId;
            string newVersion = outcome.VerifiedEnvelope.Manifest.Version;
            string script = BuildApplyScript(currentPid, extractedDir, installDir, stagingRoot, newVersion);
            await File.WriteAllTextAsync(applyScriptPath, script, Encoding.UTF8, cancellationToken).ConfigureAwait(false);

            var startInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{applyScriptPath}\"",
                CreateNoWindow = true,
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden
            };

            _ = Process.Start(startInfo);
            return new SelfUpdateInstallResult(true, null, null);
        }
        catch (InvalidDataException)
        {
            return new SelfUpdateInstallResult(false, DiagnosticCode.UpdateInstallFailed, "Downloaded update ZIP archive is corrupted.");
        }
        catch (IOException)
        {
            return new SelfUpdateInstallResult(false, DiagnosticCode.UpdateInstallFailed, "Filesystem error while staging update.");
        }
    }

    private static string BuildApplyScript(int currentPid, string extractedDir, string installDir, string stagingRoot, string newVersion)
    {
        static string EscapePs(string s) => s.Replace("'", "''", StringComparison.Ordinal);

        return $$"""
$ErrorActionPreference = "SilentlyContinue"
Wait-Process -Id {{currentPid}} -Timeout 15
Start-Sleep -Milliseconds 400

$extracted = '{{EscapePs(extractedDir)}}'
$install = '{{EscapePs(installDir)}}'
$staging = '{{EscapePs(stagingRoot)}}'
$newVer = '{{EscapePs(newVersion)}}'

if (-not (Test-Path $install)) {
    New-Item -ItemType Directory -Force -Path $install | Out-Null
}

Get-ChildItem -Path $install -Force | Where-Object { $_.Name -ne 'uninstall.ps1' } | Remove-Item -Recurse -Force
Copy-Item -Path (Join-Path $extracted '*') -Destination $install -Recurse -Force

$arpPath = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\PasswordMonitor'
if (Test-Path $arpPath) {
    Set-ItemProperty -Path $arpPath -Name 'DisplayVersion' -Value $newVer -Type String
}

$exe = Join-Path $install 'PasswordMonitor.Windows.App.exe'
if (Test-Path $exe) {
    Start-Process -FilePath $exe -WorkingDirectory $install
}

Start-Sleep -Seconds 2
Remove-Item -Path $staging -Recurse -Force
""";
    }
}

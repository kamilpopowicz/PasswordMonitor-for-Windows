namespace PasswordMonitor.Windows.Core.Maintenance;

/// <summary>
/// Pure path validation guards for safe per-user cleanup and self-uninstall.
/// Never allows deleting paths outside PasswordMonitor's dedicated per-user directories.
/// </summary>
public static class UninstallPathGuard
{
    private static readonly char[] UnsafeShellChars = ['"', '&', '|', '<', '>', '%', '!', '^', '\r', '\n'];

    public static bool IsSafeAppOwnedSubpath(string rootPath, string candidatePath)
    {
        if (string.IsNullOrWhiteSpace(rootPath) || string.IsNullOrWhiteSpace(candidatePath))
        {
            return false;
        }

        string normalizedRoot = Path.GetFullPath(rootPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        string normalizedCandidate = Path.GetFullPath(candidatePath);
        return normalizedCandidate.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Returns true only when <paramref name="candidateDir"/> resolves strictly to
    /// <c>&lt;expectedProgramsRoot&gt;\PasswordMonitor</c> and contains no unsafe shell metacharacters.
    /// Prevents accidental deletion when launched from Desktop, Downloads, or an arbitrary directory.
    /// </summary>
    public static bool IsSafeUninstallInstallDirectory(string? candidateDir, string expectedProgramsRoot)
    {
        if (string.IsNullOrWhiteSpace(candidateDir) || string.IsNullOrWhiteSpace(expectedProgramsRoot))
        {
            return false;
        }

        string expectedInstallDir = Path.GetFullPath(Path.Combine(expectedProgramsRoot, "PasswordMonitor"))
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string normalizedCandidate = Path.GetFullPath(candidateDir)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        if (!string.Equals(normalizedCandidate, expectedInstallDir, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return !HasUnsafeShellCharacters(normalizedCandidate);
    }

    public static bool HasUnsafeShellCharacters(string value)
        => !string.IsNullOrEmpty(value) && value.IndexOfAny(UnsafeShellChars) >= 0;
}

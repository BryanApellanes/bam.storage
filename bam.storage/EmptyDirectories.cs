namespace Bam.Storage;

/// <summary>
/// Removes directories a delete left empty. Content-addressed stores name their directories after a value's hash, so
/// an empty directory left behind still records the deleted value (bam.storage#12 review).
/// </summary>
public static class EmptyDirectories
{
    // Paths compare the way the platform's file system does: case-insensitively on Windows and macOS, exactly elsewhere.
    private static readonly StringComparison PathComparison =
        OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>
    /// Removes <paramref name="directory"/> if it's empty, then each parent that becomes empty, stopping at the first
    /// one that isn't and never removing <paramref name="rootPath"/> or anything above it. A directory something is
    /// written into meanwhile stays, and so do its parents.
    /// </summary>
    /// <param name="directory">The directory to start from.</param>
    /// <param name="rootPath">The root to stop at; nothing is removed when it's null or empty.</param>
    public static void Prune(string? directory, string? rootPath)
    {
        if (string.IsNullOrEmpty(rootPath))
        {
            return;
        }

        string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(rootPath));
        string? current = directory is null ? null : Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        while (current is not null
               && current.Length > root.Length
               && current.StartsWith(root + Path.DirectorySeparatorChar, PathComparison))
        {
            try
            {
                if (Directory.EnumerateFileSystemEntries(current).Any())
                {
                    return;
                }

                Directory.Delete(current, false);
            }
            catch (DirectoryNotFoundException)
            {
                // Already gone: keep going up.
            }
            catch (IOException)
            {
                // Something was written into it meanwhile: it stays, and so do its parents.
                return;
            }

            current = Path.GetDirectoryName(current);
        }
    }
}

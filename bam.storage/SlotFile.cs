namespace Bam.Storage;

/// <summary>
/// Removes the file behind a file-system storage slot.
/// </summary>
internal static class SlotFile
{
    /// <summary>
    /// Deletes the slot's file, then every segment directory the delete left empty, up to but not including the
    /// storage root. For the plain stores those directory names spell the value's hash, so leaving them would leave a
    /// record of the deleted value (bam.storage#12 review). A directory a concurrent save is filling isn't empty and
    /// stays; <see cref="FsStorageSlot.SetData"/> recreates a directory removed between its create and its write.
    /// </summary>
    /// <param name="slot">The slot whose file to delete.</param>
    /// <param name="rootPath">The storage root; it and the directories above it are never removed.</param>
    /// <returns>True when a file was removed; false when there was none.</returns>
    /// <exception cref="IOException">On Windows, another process or thread has the file open, such as a concurrent
    /// load; the caller can retry.</exception>
    public static bool Delete(IStorageSlot slot, string? rootPath)
    {
        string? path = slot.FullName;
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            return false;
        }

        File.Delete(path);
        PruneEmptyDirectories(Path.GetDirectoryName(path), rootPath);
        return true;
    }

    private static void PruneEmptyDirectories(string? directory, string? rootPath)
    {
        if (string.IsNullOrEmpty(rootPath))
        {
            return;
        }

        string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(rootPath));
        string? current = directory is null ? null : Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        while (current is not null
               && current.Length > root.Length
               && current.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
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

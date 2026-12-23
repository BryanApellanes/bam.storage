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
    /// <returns>True when a file was removed; false when there was none. Two concurrent deletes of the same file can
    /// both report true.</returns>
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
        EmptyDirectories.Prune(Path.GetDirectoryName(path), rootPath);
        return true;
    }
}

namespace Bam.Storage;

/// <summary>
/// Removes the file behind a file-system storage slot.
/// </summary>
internal static class SlotFile
{
    /// <summary>
    /// Deletes the slot's file. Its segment directories are left in place, so a concurrent save into the same
    /// directory can't lose its parent.
    /// </summary>
    /// <param name="slot">The slot whose file to delete.</param>
    /// <returns>True when a file was removed; false when there was none.</returns>
    public static bool Delete(IStorageSlot slot)
    {
        string? path = slot.FullName;
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            return false;
        }

        File.Delete(path);
        return true;
    }
}

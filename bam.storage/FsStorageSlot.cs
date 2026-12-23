namespace Bam.Storage;

/// <summary>
/// A file-system-based storage slot that reads and writes raw data as files on disk.
/// Creates the parent directory structure automatically when writing data.
/// </summary>
public class FsStorageSlot : StorageSlot
{
    /// <summary>
    /// Initializes a new instance of <see cref="FsStorageSlot"/> with the default relative path "dat".
    /// </summary>
    public FsStorageSlot(): this(SegmentedPath.DataFileName)
    {
    }

    /// <summary>
    /// Initializes a new instance of <see cref="FsStorageSlot"/> with the specified relative path
    /// and the working directory as the storage holder.
    /// </summary>
    /// <param name="relativePath">The relative path (name) of this slot.</param>
    /// <exception cref="ArgumentException">The path is rooted, empty, contains an unsafe segment, or resolves outside the holder.</exception>
    public FsStorageSlot(string relativePath) : base(relativePath)
    {
    }

    /// <summary>
    /// Initializes a new instance of <see cref="FsStorageSlot"/> with the specified storage holder and relative path.
    /// </summary>
    /// <param name="storageHolder">The storage holder that contains this slot.</param>
    /// <param name="relativePath">The relative path (name) of this slot within the holder.</param>
    /// <exception cref="ArgumentException">The path is rooted, empty, contains an unsafe segment, or resolves outside the holder.</exception>
    public FsStorageSlot(IStorageHolder storageHolder, string relativePath) : base(storageHolder, relativePath)
    {
    }

    /// <summary>
    /// Writes the specified raw data to this slot's file path, creating the directory structure if it does not exist.
    /// </summary>
    /// <param name="rawData">The raw data to write to disk.</param>
    public override void SetData(IRawData rawData)
    {
        string filePath = FullName!;
        FileInfo fileInfo = new FileInfo(filePath);
        if (!fileInfo.Exists)
        {
            fileInfo.Directory!.Create();
        }

        // A delete can prune the directory between the create and the write (bam.storage#12): make it again, a few
        // times at most, so the save still fails loudly if something keeps removing it.
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                File.WriteAllBytes(filePath, rawData.Value);
                break;
            }
            catch (DirectoryNotFoundException) when (attempt < 3)
            {
                fileInfo.Directory!.Create();
            }
        }
        this.RawData = rawData;
    }
}
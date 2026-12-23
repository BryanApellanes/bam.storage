namespace Bam.Storage;

/// <summary>
/// When implemented in a derived class, provides storage for data
/// addressable by the hash of the data in hex format.
/// </summary>
public interface IRawStorage
{
    /// <summary>
    /// Save the specified data.
    /// </summary>
    /// <param name="rawData">The raw data to save.</param>
    /// <returns>The storage slot where the data was saved.</returns>
    IStorageSlot Save(IRawData rawData);

    /// <summary>
    /// Load the data identified by the specified hash in hex format.
    /// </summary>
    /// <param name="hashHexString">The hex-encoded hash string identifying the data.</param>
    /// <returns>The raw data identified by the specified hash.</returns>
    IRawData LoadHashHexString(string hashHexString);

    /// <summary>
    /// Delete the data identified by the specified hash in hex format. Values are content addressed, so the same
    /// value saved for different owners is one stored copy: a caller deletes only once nothing refers to it.
    /// </summary>
    /// <param name="hashHexString">The hex-encoded hash string identifying the data.</param>
    /// <returns>True when stored data was removed; false when there was none.</returns>
    /// <exception cref="ArgumentException">The hash is null, empty or whitespace, in every implementation.</exception>
    /// <exception cref="IOException">The file is open elsewhere (on Windows, a concurrent load); the caller can retry.</exception>
    /// <exception cref="UnauthorizedAccessException">The value is gone but a directory couldn't be cleaned up; a retry
    /// finishes it.</exception>
    bool DeleteHashHexString(string hashHexString);
}
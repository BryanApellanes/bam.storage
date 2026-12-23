namespace Bam.Storage;

/// <summary>
/// Checks a raw value's hash before it's turned into a path, so every <see cref="IRawStorage"/> refuses the same input
/// (bam.storage#12 review).
/// </summary>
public static class RawHash
{
    /// <summary>
    /// Throws when the hash is null, empty or whitespace.
    /// </summary>
    /// <param name="hashHexString">The hex-encoded hash.</param>
    /// <exception cref="ArgumentException">The hash is null, empty or whitespace.</exception>
    public static void ThrowIfBlank(string? hashHexString)
    {
        if (string.IsNullOrWhiteSpace(hashHexString))
        {
            throw new ArgumentException("A raw value's hash can't be null, empty or whitespace.", nameof(hashHexString));
        }
    }
}

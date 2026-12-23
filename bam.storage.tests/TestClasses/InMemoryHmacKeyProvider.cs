using System.Security.Cryptography;
using Bam.Encryption;

namespace Bam.Application.TestClasses;

/// <summary>
/// HMAC keys held in memory, so a unit test never reads or writes the profile vault.
/// </summary>
internal sealed class InMemoryHmacKeyProvider : IHmacKeyProvider
{
    private readonly Dictionary<string, byte[]> _namedKeys = new Dictionary<string, byte[]>();

    public byte[] GetNewHmacKey()
    {
        return RandomNumberGenerator.GetBytes(32);
    }

    public byte[] GetNamedHmacKey(string name)
    {
        if (!_namedKeys.TryGetValue(name, out byte[]? key))
        {
            key = GetNewHmacKey();
            _namedKeys[name] = key;
        }
        return key;
    }
}

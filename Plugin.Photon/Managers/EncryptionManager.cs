using Plugin.Photon.Encryptions;
using Serilog;

namespace Plugin.Photon.Managers;

public static class EncryptionManager
{
    public static readonly Dictionary<int, DiffieHellmanCryptoProvider> EncryptionByChallenge = [];

    public static readonly List<(int challenge, DiffieHellmanCryptoProvider exchanger)> EncryptionByChallenge_Backup = [];

    public static byte[] ExchangeKeys(int challenge, byte[] key)
    {
        if (EncryptionByChallenge.Remove(challenge, out var diffieHellmanCryptoProvider))
        {
            EncryptionByChallenge_Backup.Add((challenge, diffieHellmanCryptoProvider));
        }
        DiffieHellmanCryptoProvider ServerEncryption = new();
        ServerEncryption.DeriveSharedKeyAsServer(key);
        EncryptionByChallenge.Add(challenge, ServerEncryption);
        return ServerEncryption.PublicKeyAsServer;
    }

    public static byte[] TryDecrypt(int challenge, byte[] input)
    {
        if (EncryptionByChallenge.TryGetValue(challenge, out var diffieHellmanCryptoProvider))
        {
            try
            {
                return diffieHellmanCryptoProvider.Decrypt(input);
            }
            catch { }
        }

        foreach (var kv in EncryptionByChallenge_Backup)
        {
            if (kv.challenge == challenge)
            {
                try
                {
                    return kv.exchanger.Decrypt(input);
                }
                catch { }
            }
        }
        Log.Error("After checking all decryption trying we still cannot decrypt the given input!");
        return [];
    }
}

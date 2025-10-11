using Plugin.Photon.Encryptions;

namespace Plugin.Photon.Managers;

public static class EncryptionManager
{
    public static readonly Dictionary<int, DiffieHellmanCryptoProvider> EncryptionByChallenge = [];

    public static byte[] ExchangeKeys(int challenge, byte[] key)
    {
        EncryptionByChallenge.Remove(challenge);
        DiffieHellmanCryptoProvider ServerEncryption = new();
        ServerEncryption.DeriveSharedKeyAsServer(key);
        EncryptionByChallenge.Add(challenge, ServerEncryption);
        return ServerEncryption.PublicKeyAsServer;
    }
}

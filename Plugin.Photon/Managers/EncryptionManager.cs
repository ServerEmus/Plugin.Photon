using Plugin.Photon.Datas;
using Plugin.Photon.Encryptions;

namespace Plugin.Photon.Managers;

public static class EncryptionManager
{
    public static readonly Dictionary<int /* challenge */, DiffieHellmanCryptoProvider> EncryptionByChallenge = [];

    public static byte[] ExchangeKeys(ClientPeer peer, byte[] key)
    {
        //Log.Information("Client Key: " + Convert.ToHexString(key));
        EncryptionByChallenge.Remove(peer.Challenge);
        DiffieHellmanCryptoProvider ServerEncryption = new();
        ServerEncryption.DeriveSharedKeyAsServer(key);
        EncryptionByChallenge.Add(peer.Challenge, ServerEncryption);
        var server_key = ServerEncryption.PublicKeyAsServer;
        //Log.Information("Server: " + ServerEncryption.ToString());
        return server_key;
    }
}

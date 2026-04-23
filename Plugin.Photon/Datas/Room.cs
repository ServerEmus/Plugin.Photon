using Plugin.Photon.Enums;
using Plugin.Photon.Extensions;
using Plugin.Photon.PhotonRelated.StructWrapping;
using Serilog;
using System.Collections;

namespace Plugin.Photon.Datas;

public class Room
{
    public string ConnectedAppId = string.Empty;
    public string Name = string.Empty;
    public bool RemovedFromList;
    public int MaxPlayers;
    public int EmptyRoomTimeToLive;
    public int PlayerTimeToLive;
    public string[] ExpectedUsers = [];
    public bool IsOpen;
    public bool IsVisible;
    public bool AutoCleanUp;
    public int MasterClientId;
    public object[] PropertiesListedInLobby = [];
    public Hashtable CustomProperties = [];
    public int PlayerCount;
    public Dictionary<int, Hashtable> ActorsProperties = [];
    public List<ClientData> Clients = [];
    public Dictionary<byte, List<ClientData>> Groups = [];
    public List<EventData> CachedEvents = [];

    public RoomOption RoomOption;

    public void ReadFromProperties(Hashtable? hashtable)
    {
        if (hashtable == null || hashtable.Count == 0 || CustomProperties.Equals(hashtable))
            return;

        if (hashtable.TryGetValue(GamePropertyKey.Removed, RemovedFromList, out RemovedFromList) && RemovedFromList)
            return;

        hashtable.TryGetValue(GamePropertyKey.MaxPlayersInt, MaxPlayers, out MaxPlayers);

        if (hashtable.TryGetValue(GamePropertyKey.MaxPlayers, out object maxPlayers))
        {
            MaxPlayers = Convert.ToInt32(maxPlayers);
        }

        hashtable.TryGetValue(GamePropertyKey.IsOpen, IsOpen, out IsOpen);
        hashtable.TryGetValue(GamePropertyKey.IsVisible, IsVisible, out IsVisible);
        hashtable.TryGetValue(GamePropertyKey.PlayerCount, PlayerCount, out PlayerCount);
        hashtable.TryGetValue(GamePropertyKey.CleanupCacheOnLeave, AutoCleanUp, out AutoCleanUp);
        hashtable.TryGetValue(GamePropertyKey.MasterClientId, MasterClientId, out MasterClientId);
        hashtable.TryGetValue(GamePropertyKey.PropsListedInLobby, PropertiesListedInLobby, out PropertiesListedInLobby);
        hashtable.TryGetValue(GamePropertyKey.ExpectedUsers, ExpectedUsers, out ExpectedUsers);
        hashtable.TryGetValue(GamePropertyKey.EmptyRoomTtl, EmptyRoomTimeToLive, out EmptyRoomTimeToLive);
        hashtable.TryGetValue(GamePropertyKey.PlayerTtl, PlayerTimeToLive, out PlayerTimeToLive);

        CustomProperties.Merge(hashtable);
        CustomProperties.StripKeysWithNullValues();
    }

    public Hashtable WriteAllProperties(bool includeCustom = false)
    {
        Hashtable hashtable = [];
        hashtable[GamePropertyKey.Removed] = RemovedFromList;

        if (RemovedFromList)
            return hashtable;

        hashtable[GamePropertyKey.MaxPlayersInt] = MaxPlayers;
        hashtable[GamePropertyKey.MaxPlayers] = (byte)MaxPlayers;
        hashtable[GamePropertyKey.IsOpen] = IsOpen;
        hashtable[GamePropertyKey.IsVisible] = IsVisible;
        hashtable[GamePropertyKey.PlayerCount] = PlayerCount;
        hashtable[GamePropertyKey.CleanupCacheOnLeave] = AutoCleanUp;
        hashtable[GamePropertyKey.MasterClientId] = MasterClientId;
        hashtable[GamePropertyKey.PropsListedInLobby] = PropertiesListedInLobby;
        hashtable[GamePropertyKey.ExpectedUsers] = ExpectedUsers;
        hashtable[GamePropertyKey.EmptyRoomTtl] = EmptyRoomTimeToLive;
        hashtable[GamePropertyKey.PlayerTtl] = PlayerTimeToLive;

        if (includeCustom)
        {
            hashtable.Merge(CustomProperties);
        }

        return hashtable;
    }

    public Hashtable WriteActorProperties(int? except = null)
    {
        Hashtable hashtable = [];
        foreach (var item in ActorsProperties)
        {
            if (except != null && item.Key == except)
                continue;
            hashtable.Add(item.Key, item.Value);
        }
        return hashtable;
    }

    public void ChangeGroup(ClientData peer, byte[]? removeFromGroups, byte[]? addtoGroups)
    {
        if (removeFromGroups != null)
        {
            if (removeFromGroups.Length == 0)
            {
                for (int i = 0; i < Groups.Count; i++)
                {
                    var group = Groups.ElementAt(i);
                    group.Value.Remove(peer);
                }
            }
            else
            {
                foreach (var item in removeFromGroups)
                {
                    if (Groups.TryGetValue(item, out var clientDatas))
                        clientDatas.Remove(peer);
                }
            }
        }

        if (addtoGroups != null)
        {
            if (addtoGroups.Length == 0)
            {
                foreach (var item in Groups.Keys)
                {
                    if (Groups.TryGetValue(item, out var clientDatas))
                        clientDatas.Add(peer);
                }
            }
            else
            {
                foreach (var item in addtoGroups)
                {
                    if (Groups.TryGetValue(item, out var clientDatas))
                        clientDatas.Add(peer);
                }
            }
        }
    }

    public List<ClientData> GetPeersFromReceiveGroup(ReceiverGroup receiveGroup, ClientData peer)
    {
        return receiveGroup switch
        {
            ReceiverGroup.Others => [.. Clients.Where(x => x != peer)],
            ReceiverGroup.All => Clients,
            ReceiverGroup.MasterClient => [.. Clients.Where(x => x.RoomActorId == MasterClientId)],
            _ => [],
        };
    }

    public List<ClientData> GetPeersFromInterestGroup(byte interestGroup)
    {
        if (Groups.TryGetValue(interestGroup, out var clientPeers) && clientPeers != null)
            return clientPeers;
        return [];
    }

    public List<ClientData> GetPeersFromActorList(int[] actorList)
    {
        List<ClientData> peers = [];
        foreach (var item in actorList)
        {
            var client = Clients.FirstOrDefault(x => x.RoomActorId == item);
            if (client != null)
                peers.Add(client);
            else
                Log.Warning("Tried to get actorId: {id} while not yet exists!", item);
        }
        return peers;
    }
}

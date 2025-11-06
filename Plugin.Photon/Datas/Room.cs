using Plugin.Photon.Enums;
using Plugin.Photon.Extensions;
using Plugin.Photon.PhotonRelated.StructWrapping;
using System.Collections;
using System.Text.RegularExpressions;

namespace Plugin.Photon.Datas;

public class Room
{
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

    public Hashtable WriteAllProperties()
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

        hashtable[GamePropertyKey.PlayerTtl] = PlayerTimeToLive;

        return hashtable;
    }

    public Hashtable WriteActorProperties()
    {
        Hashtable hashtable = [];
        foreach (var item in ActorsProperties)
        {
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
                    Groups[item].Remove(peer);
                }
            }
        }

        if (addtoGroups != null)
        {
            if (addtoGroups.Length == 0)
            {
                foreach (var item in Groups.Keys)
                {
                    Groups[item].Add(peer);
                }
            }
            else
            {
                foreach (var item in addtoGroups)
                {
                    Groups[item].Add(peer);
                }
            }
        }
    }
}

using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Old;
using Plugin.Photon.Servers;
using Serilog;
using System.Collections;

namespace Plugin.Photon.Managers;

public static class GameManager
{
    static readonly List<GameData> Games = [];

    public static void Create(string id)
    {
        Games.Add(new GameData()
        { 
            Id = id,
            CreatedAt = DateTime.Now,
        });
    }

    public static int GetGameCount() => Games.Count;

    public static bool IsGameExist(string id) => Games.Any(x => x.Id == id);

    public static void ChangeGame(ClientPeer peer, string id, ParameterDictionary props)
    {
        var game = GetGame(id);

        game.ReadFromProps(props);

        game.ExpectedUserIds.Add(peer.UserId ?? peer.Challenge.ToString());
    }

    public static string GetGameIdWithSameGameProps(string id, ParameterDictionary props)
    {
        if (!props.TryGetValue((byte)ParameterCodesEnum.GameProperties_JoinGameRequest, out object? GameProperties_JoinGameRequest))
            return id;
        Hashtable gameProp = (Hashtable)GameProperties_JoinGameRequest!;
        if (!gameProp.ContainsKey(GameParameters.LobbyProperties))
            return id;
        Dictionary<string, object> Properties = [];
        foreach (var item in (string[])gameProp[GameParameters.LobbyProperties]!)
        {
            if (gameProp.ContainsKey(item))
                Properties.Add(item, gameProp[item]!);
        }
        // Log proprs
        foreach (var item in Games)
        {
            if (item.Properties.Count == 0)
                continue;
            var ret = Properties.All(x => Properties.TryGetValue(x.Key, out var v) && v == x.Value);
            Log.Information("Properties ret {ret}", ret);
            if (ret)
                return item.Id;
        }
        return id;
    }

    public static void JoinGamePeer(string id, ClientPeer peer, ParameterDictionary props)
    {
        var game = GetGame(id);
        game.Peers.Add(peer);
        PushEvent(id, new()
        {
            Code = 255,
            Parameters =
            {
                { 249, props[(byte)ParameterCodesEnum.ActorProperties_Common] }, // Actor Properties
                { 252, game.GetPeers() }, // ActorList
                { 254, game.GetPeerNumber(peer) }, // Sender.
            }
        });
    }
    public static void PushEvent(string id, EventData eventData)
    {
        var game = GetGame(id);
        game.Peers.ForEach( peer => PushEventToPeer(id, eventData, peer) );
    }

    public static List<ClientPeer> GetPeersFromReceiveGroup(string id, byte receiveGroup, ClientPeer peer)
    {
        GameData game = GetGame(id);
        return receiveGroup switch
        {
            0 => [.. game.Peers.Where(x => x != peer)],
            1 => game.Peers,
            2 => [game.Peers.First()],// this should be good until host leaves.
            _ => [],
        };
    }

    public static List<ClientPeer> GetPeersFromInterestGroup(string id, byte interestGroup)
    {
        GameData game = GetGame(id);
        if (game.Groups.TryGetValue(interestGroup, out var clientPeers) && clientPeers != null)
            return clientPeers;
        return [];
    }

    public static List<ClientPeer> GetPeersFromActorList(string id, int[] actorList)
    {
        GameData game = GetGame(id);
        List<ClientPeer> peers = [];
        foreach (var item in actorList)
        {
            peers.Add(game.Peers.ElementAt(1 + item));
        }
        return peers;
    }

    public static void PushEventToPeers(string id, EventData eventData, List<ClientPeer> peer)
    {
        foreach (var item in peer)
        {
            PushEventToPeer(id, eventData, item);
        }
    }

    public static void PushEventToPeer(string id, EventData eventData, ClientPeer peer, bool IsReliable = true)
    {
        if (!IsGameExist(id))
            return;
        var con = peer.Connections.Find(x => x.Server.GetType() == typeof(GameServer));
        if (con == null)
        {
            Log.Warning("Peer {Peer} no longer connected to GameServer!", peer);
            return;
        }
        Header header = new()
        {
            CrcOrEncrypted = 0,
            PeerId = 0,
            Commands = [],
            ServerTime = Environment.TickCount,
            Challenge = peer.Challenge,
        };
        header.Commands.Add(new()
        {
            commandType = CommandType.Reliable,
            ReliableSequenceNumber = con.LastReliableSequence + 2,
            Size = 12,
            ChannelID = 0,
            CommandFlags = 1,
            messageAndCallback = new()
            {
                peer = peer,
                eventData = eventData,
                MessageType = RtsMessageType.Event,
            },
            ReservedByte = 4,
        });
        PacketManager.Send(peer, con, header);
    }

    public static void LeaveGamePeer(ClientPeer peer)
    {
        foreach (var item in Games.Where(x => x.Peers.Contains(peer)).ToList())
        {
            item.Peers.Remove(peer);
        }
    }

    public static Hashtable GetHashtableFromGame(string id)
    {
        return GetGame(id).ToFullHashTable();
    }


    public static GameData GetGame(string id)
    {
        int idx = Games.FindIndex(x => x.Id == id);
        if (idx == -1)
        {
            GameData game = new()
            {
                Id = id,
                CreatedAt = DateTime.Now,
            };
            Games.Add(game);
            return game;
        }
        
        return Games[idx];
    }

    public static GameData? GetGame(ClientPeer peer)
    {
        int idx = Games.FindIndex(x => x.Peers.Contains(peer));
        if (idx == -1)
            return null;
        return Games[idx];
    }
}

using Plugin.Photon.Datas;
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

    public static void CreateGameWithParams(ClientPeer peer, string id, Dictionary<byte, object?> props)
    {
        var game = GetGame(id);
        if (props.TryGetValue((byte)ParameterCodesEnum.ActorProperties_Common, out object? ActorProperties_Common))
        {
            Hashtable table = (Hashtable)ActorProperties_Common!;
            if (table.ContainsKey((byte)255))
            {
                game.ActorsProperties.Add(new()
                {
                    PlayerName = (string)table[(byte)255]!
                });
            }
        }
        if (props.TryGetValue((byte)ParameterCodesEnum.GameProperties_JoinGameRequest, out object? GameProperties_JoinGameRequest))
        {
            Hashtable table = (Hashtable)GameProperties_JoinGameRequest!;
            if (table.ContainsKey(GameParameters.MaxPlayers))
            {
                game.MaxPlayer = (byte)table[GameParameters.MaxPlayers]!;
            }
            if (table.ContainsKey(GameParameters.ExpectedMaxPlayers))
            {
                game.ExpectedMaxPlayer = (byte)(int)table[GameParameters.ExpectedMaxPlayers]!;
            }
            if (table.ContainsKey(GameParameters.LobbyProperties))
            {
                game.GameProperties.AddRange((string[])table[GameParameters.LobbyProperties]!);
            }
            if (table.ContainsKey(GameParameters.IsVisible))
            {
                game.IsVisible = (bool)table[GameParameters.IsVisible]!;
            }
            if (table.ContainsKey(GameParameters.IsOpen))
            {
                game.IsOpen = (bool)table[GameParameters.IsOpen]!;
            }
        }
        if (props.TryGetValue((byte)ParameterCodesEnum.RoomFlags_JoinGameRequest, out object? RoomFlags_JoinGameRequest))
        {
            game.RoomFlags = (byte)(int)RoomFlags_JoinGameRequest!;
        }
        game.ExpectedUserIds.Add(peer.UserId ?? peer.Challenge.ToString());
        game.Peers.Add(peer);
    }

    public static void ChangeGame(ClientPeer peer, string id, Dictionary<byte, object?> props)
    {
        var game = GetGame(id);

        if (props.TryGetValue((byte)ParameterCodesEnum.ActorProperties_Common, out object? ActorProperties_Common))
        {
            Hashtable table = (Hashtable)ActorProperties_Common!;
            if (table.ContainsKey((byte)255))
            {
                game.ActorsProperties.Add(new()
                {
                  PlayerName = (string)table[(byte)255]!
                });
            }
        }
        if (props.TryGetValue((byte)ParameterCodesEnum.GameProperties_JoinGameRequest, out object? GameProperties_JoinGameRequest))
        {
            Hashtable table = (Hashtable)GameProperties_JoinGameRequest!;
            if (table.ContainsKey(GameParameters.MaxPlayers))
            {
                game.MaxPlayer = (byte)table[GameParameters.MaxPlayers]!;
            }
            if (table.ContainsKey(GameParameters.ExpectedMaxPlayers))
            {
                game.ExpectedMaxPlayer = (byte)(int)table[GameParameters.ExpectedMaxPlayers]!;
            }
            if (table.ContainsKey(GameParameters.LobbyProperties))
            {
                game.GameProperties.AddRange((string[])table[GameParameters.LobbyProperties]!);
            }
            if (table.ContainsKey(GameParameters.IsVisible))
            {
                game.IsVisible = (bool)table[GameParameters.IsVisible]!;
            }
            if (table.ContainsKey(GameParameters.IsOpen))
            {
                game.IsOpen = (bool)table[GameParameters.IsOpen]!;
            }
        }

        if (props.TryGetValue((byte)ParameterCodesEnum.RoomFlags_JoinGameRequest, out object? RoomFlags_JoinGameRequest))
        {
            game.RoomFlags = (byte)(int)RoomFlags_JoinGameRequest!;
        }

        if (props.TryGetValue(255, out object? max))
        {
            game.MaxPlayer = (byte)max!;
        }

        game.ExpectedUserIds.Add(peer.UserId ?? peer.Challenge.ToString());
    }

    public static void JoinGamePeer(string id, ClientPeer peer)
    {
        var game = GetGame(id);
        game.Peers.Add(peer);
        PushEvent(id, new()
        {
            Code = 255,
            Parameters =
            {
                { 249, game.GetActorProperties() }, // Actor Properties
                { 252, game.GetPeers() }, // Client numbes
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

    public static void PushEventToPeers(string id, EventData eventData, List<ClientPeer> peer)
    {
        foreach (var item in peer)
        {
            PushEventToPeer(id, eventData, item);
        }
    }

    public static void PushEventToPeer(string id, EventData eventData, ClientPeer peer)
    {
        GetGame(id);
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
            commandType = CommandType.SendReliable,
            ReliableSequenceNumber = peer.LastReliableSequence[peer.GetLastConnection()!.Server.Id] + 1,
            Size = 12,
            ChannelID = 0,
            CommandFlags = 1,
            messageAndCallback = new()
            {
                eventData = eventData,
                MessageType = RtsMessageType.Event,
            },
            ReservedByte = 4,
        });
        PacketManager.Send(peer, peer.GetLastConnection(), header);
    }

    public static void LeaveGamePeer(string id, ClientPeer peer)
    {
        GetGame(id).Peers.Remove(peer);
    }

    public static Hashtable GetHashtableFromGame(string id)
    {
        return GetGame(id).ToFullHashTable();
    }


    public static GameData GetGame(string id)
    {
        int idx = Games.FindIndex(x => x.Id == id);
        if (idx == -1)
            return new()
            {
                Id = id,
                CreatedAt = DateTime.Now,
            };
        return Games[idx];
    }

    public static GameData? GetGame(ClientPeer peer)
    {
        int idx = Games.FindIndex(x => x.ExpectedUserIds.Contains(peer.UserId ?? peer.Challenge.ToString()));
        if (idx == -1)
            return null;
        return Games[idx];
    }
}

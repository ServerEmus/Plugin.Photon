using Plugin.Photon.Enums;
using Plugin.Photon.Managers;
using Plugin.Photon.Serializables;
using Serilog;
using ServerShared.CommonModels;
using ServerShared.IO;
using System.Collections.Concurrent;

namespace Plugin.Photon.UdpRelated;

internal static class UdpSender
{
    public static void SendMessage(PhotonUdpSession session, ref CommandPacket originalCommand, Message message, byte[] data)
    {
        if (message.IsEncrypted)
        {
            if (!EncryptionManager.EncryptionByChallenge.TryGetValue(session.Client.Challenge, out var cryptoProvider))
            {
                Log.Error("This should not throw (Read IsEncrypted)!");
                return;
            }
            data = cryptoProvider.Encrypt(data);
        }

        MemoryStream ms = new();
        using BinaryWriterBig writerBig = new(ms);
        message.Serialize(writerBig);
        writerBig.Write(data);

        byte[] payload = ms.ToArray();

        if (originalCommand.Type != CommandType.Reliable)
            Log.Information("Packet was {CommandType}", originalCommand.Type);

        CommandPacket newCommand = new()
        {
            Type = CommandType.Reliable,
            ReliableSequenceNumber = originalCommand.ReliableSequenceNumber,
            Size = 12 + payload.Length,
            ChannelID = originalCommand.ChannelID,
            Flags = 1,
            ReservedByte = 0,
            Payload = payload,
        };
        SendCommand(session.Client.Challenge, newCommand);
    }

    private const int limit = 1152;

    public static void SendMessage(int challenge, Message message, byte[] data, bool sentUnreliable = false)
    {
        if (message.IsEncrypted)
        {
            if (!EncryptionManager.EncryptionByChallenge.TryGetValue(challenge, out var cryptoProvider))
            {
                Log.Error("This should not throw (Read IsEncrypted)!");
                return;
            }
            data = cryptoProvider.Encrypt(data);
        }

        if (data.Length > limit)
        {
            Log.Warning("PACKET LENGTH EXCEEDS REGULAR PACKET LIMIT!! {mylen} > {limit}!", data.Length, limit);
        }

        MemoryStream ms = new();
        using BinaryWriterBig writerBig = new(ms);
        message.Serialize(writerBig);
        writerBig.Write(data);

        byte[] payload = ms.ToArray();

        if (!UdpSessionManager.TryGetSession(challenge, out var session))
            return;

        if (!session.Channels.TryGetValue(0, out var channel))
        {
            session.Channels[0] = channel = new()
            { 
                ChannelId = 0,
            };
        }

        CommandPacket newCommand = new()
        {
            Type = CommandType.Reliable,
            ReliableSequenceNumber = channel.LastReliableSequnceNumber,
            Size = payload.Length + 12,
            ChannelID = 0,
            ReservedByte = 0,
            Payload = payload,
            Flags = 1,
        };
        
        if (sentUnreliable)
        {
            newCommand.Type = CommandType.Unreliable;
            newCommand.Size = payload.Length + 16;
            newCommand.UnreliableSequenceNumber = ++channel.LastUnreliableSequnceNumber;
            newCommand.Flags = 0;
        }
        else
        {
            newCommand.ReliableSequenceNumber = ++channel.LastReliableSequnceNumber;
        }

        if (PhotonPlugin.Cfg.Debugs.ShowCommand)
            Log.Debug("Sending message: {Message}", message.Type);

        SendCommand(challenge, newCommand);
    }

    public static ConcurrentDictionary<int, Queue<CommandPacket>> CommandQueue = new();

    public static void SendCommand(int challenge, CommandPacket newCommand)
    {
        if (!CommandQueue.TryGetValue(challenge, out var queue))
        {
            queue = CommandQueue[challenge] = new();
        }
        queue.Enqueue(newCommand);
    }


    // Make this into a Coroutine.
    public static void SendQueue()
    {
        foreach (var session in CommandQueue.Keys)
        {
            SendQueue(session);
        }
    }

    public static void SendQueue(int challenge)
    {
        // skip this session for now.

        if (!CommandQueue.TryGetValue(challenge, out Queue<CommandPacket>? value))
            return;

        if (value.Count == 0)
            return;

        Header header = new()
        {
            CrcOrEncrypted = 0,
            PeerId = 0,
            ServerTime = Environment.TickCount,
            Challenge = challenge,
        };
        using MemoryStream ms = new();
        using BinaryWriterBig writerBig = new(ms);

        // We write header first so we can get back and rewrite it easily
        header.Serialize(writerBig);

        // TryDequeue and ser the command.
        while (value.TryDequeue(out var command))
        {
            if (PhotonPlugin.Cfg.Debugs.ShowCommand)
                Log.Debug("Sending Command: {Command}", command);

            command.Serialize(writerBig);
            header.CommandCount++;
        }

        // rewrite our header based on the command count.
        writerBig.BaseStream.Position = 0;
        header.Serialize(writerBig);

        if (!UdpSessionManager.TryGetSession(challenge, out var session))
            return;

        if (PhotonPlugin.Cfg.Debugs.ShowHeader)
            Log.Debug("Sending header: {header}", header);

        session.Session.Send(ms.ToArray());
    }
}

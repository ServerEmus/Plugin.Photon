using Plugin.Photon.Enums;
using Plugin.Photon.Managers;
using Plugin.Photon.Serializables;
using Serilog;
using ServerShared.IO;
using System.Collections.Concurrent;

namespace Plugin.Photon.UdpRelated;

internal static class UdpSender
{
    public static void SendMessage(ref PhotonUdpSession session, ref CommandPacket originalCommand, Message message, byte[] data)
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
        SendCommand(ref session, newCommand);
    }

    public static ConcurrentDictionary<PhotonUdpSession, Queue<CommandPacket>> CommandQueue = new();

    public static void SendCommand(ref PhotonUdpSession session, CommandPacket newCommand)
    {
        if (!CommandQueue.TryGetValue(session, out var queue))
        {
            queue = CommandQueue[session] = new();
        }
        queue.Enqueue(newCommand);
    }


    public static void SendQueue()
    {
        foreach (var session in CommandQueue.Keys)
        {
            SendQueue(session);
        }
    }

    public static void SendQueue(PhotonUdpSession session)
    {
        // skip this session for now.
        if (CommandQueue[session].Count == 0)
            return;

        Header header = new()
        {
            CrcOrEncrypted = 0,
            PeerId = 0,
            ServerTime = Environment.TickCount,
            Challenge = session.Client.Challenge,
        };
        using MemoryStream ms = new();
        using BinaryWriterBig writerBig = new(ms);

        // We write header first so we can get back and rewrite it easily
        header.Serialize(writerBig);

        // TryDequeue and ser the command.
        while (CommandQueue[session].TryDequeue(out var command))
        {
            command.Serialize(writerBig);
            header.CommandCount++;
        }

        // rewrite our header based on the command count.
        writerBig.BaseStream.Position = 0;
        header.Serialize(writerBig);

        session.Session.Send(ms.ToArray());
    }
}

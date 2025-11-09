using Plugin.Photon.Enums;
using Plugin.Photon.Managers;
using Plugin.Photon.Serializables;
using Serilog;
using ServerShared.IO;
using System.Security.Cryptography;

namespace Plugin.Photon.UdpRelated;

internal static class UdpPacketProcessor
{
    public static void ProcessPacket(ref PhotonUdpSession session, ArraySegment<byte> data)
    {
        if (data.Count < Header.Size)
            return;

        using BinaryReaderBig reader = new(new MemoryStream(data.Array!));
        Header header = new();
        header.Deserialize(reader);
        session.Client.Challenge = header.Challenge;

        if (PhotonPlugin.Cfg.Debugs.ShowNew)
            Log.Debug("New Packet in {ConnectionType}", session.Connection);

        PrcoessHeader(ref session, reader, ref header);

    }

    public static void PrcoessHeader(ref PhotonUdpSession session, BinaryReaderBig reader, ref Header header)
    {
        List<CommandPacket> Commands = [];
        for (int i = 0; i < header.CommandCount; i++)
        {
            CommandPacket command = new();
            command.Deserialize(reader);

            if (!session.Channels.TryGetValue(command.ChannelID, out var channel))
                session.Channels[command.ChannelID] = channel = new()
                { 
                    ChannelId = command.ChannelID,
                };

            if (channel.LastReliableSequnceNumber < command.ReliableSequenceNumber)
                channel.LastReliableSequnceNumber = command.ReliableSequenceNumber;

            if (channel.LastUnreliableSequnceNumber < command.UnreliableSequenceNumber)
                channel.LastUnreliableSequnceNumber = command.UnreliableSequenceNumber;

            // Preprocess fragment here instead when we go thu them all.
            PrcoessFragments(ref session, ref command);

            Commands.Add(command);
        }

        foreach (CommandPacket commandPacket in Commands)
        {
            ProcessCommand(ref session, commandPacket, ref header);
        }
    }

    public static void PrcoessFragments(ref PhotonUdpSession session, ref CommandPacket command)
    {
        if (command.Type is not (CommandType.Fragment or CommandType.FragmentUnsequenced))
            return;

        int id = command.StartSequenceNumber + command.FragmentCount - 1;
        if (!session.FragmentPackets.ContainsKey(id))
            session.FragmentPackets.Add(id, []);
        session.FragmentPackets[id].Add(command);
        if (command.ReliableSequenceNumber != id)
            return;
        List<CommandPacket> packets = session.FragmentPackets[id];
        packets = [.. packets.OrderBy(x => x.FragmentOffset)];
        CommandPacket firstPacket = packets[0];
        CommandPacket tempNewPacket = new()
        {
            Size = firstPacket.TotalLength,
            ChannelID = firstPacket.ChannelID,
            Type = CommandType.Reliable,
            ReservedByte = firstPacket.ReservedByte,
            Flags = firstPacket.Flags,
            ReliableSequenceNumber = command.ReliableSequenceNumber,
            Payload = [],
        };
        List<byte> Bytes = new(firstPacket.TotalLength);
        foreach (var item in packets)
        {
            Bytes.AddRange(item.Payload!);
        }
        tempNewPacket.Payload = [.. Bytes];
        command = tempNewPacket;
    }

    public static void ProcessCommand(ref PhotonUdpSession session, CommandPacket command, ref Header oldHeader)
    {
        if (PhotonPlugin.Cfg.Debugs.ShowCommand)
            Log.Debug("Processing Command: {Command}", command);

        if (command.IsFlaggedReliable)
        {
            UdpSender.SendCommand(session.Client.Challenge, new()
            {
                Type = command.IsFlaggedUnsequenced ? CommandType.AckUnsequenced : CommandType.Ack,
                AckReceivedReliableSequenceNumber = command.ReliableSequenceNumber,
                AckReceivedSentTime = oldHeader.ServerTime,
                Size = 20,
                ReliableSequenceNumber = command.ReliableSequenceNumber,
                ReservedByte = 0,
                ChannelID = command.ChannelID,
                Flags = 0,
            });
        }

        switch (command.Type)
        {
            case CommandType.Ping:
                {
                    UdpSender.SendCommand(session.Client.Challenge, new()
                    {
                        Type = CommandType.Ping,
                        Size = 12,
                        ReliableSequenceNumber = command.ReliableSequenceNumber,
                        ReservedByte = 0,
                        ChannelID = command.ChannelID,
                        Flags = 1,
                    });
                }
                return;
            case CommandType.Connect:
                {
                    var peerID = (short)RandomNumberGenerator.GetInt32(short.MaxValue);
                    session.Client.PeerId = peerID;
                    UdpSender.SendCommand(session.Client.Challenge, new()
                    {
                        peerID = peerID,
                        Type = CommandType.VerifyConnect,
                        ReliableSequenceNumber = command.ReliableSequenceNumber,
                        Size = 44,
                        ChannelID = command.ChannelID,
                        ReservedByte = 4,
                        Flags = 1,
                    });
                }
                return;
            case CommandType.Disconnect:
                {
                    RoomManager.LeaveRoom(session.Client);
                   //UdpSessionManager.Sessions.Remove(session);
                }
                return;
        }

        if (command.Payload == null)
            return;

        UdpCommandProcessor.ProcessCommandPayload(ref session, ref command);
    }
}

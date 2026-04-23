using Plugin.Photon.Diagnostics;
using Plugin.Photon.Enums;
using Plugin.Photon.Managers;
using Plugin.Photon.Serializables;
using Serilog;
using ServerShared.IO;
using System.Security.Cryptography;

namespace Plugin.Photon.UdpRelated;

internal static class UdpPacketProcessor
{
    public static void ProcessPacket(ref PhotonUdpSession session, ReadOnlySpan<byte> data)
    {
        if (data.Length < Header.Size)
            return;

        using BinaryReaderBig reader = new(new MemoryStream(data.ToArray()));
        Header header = new();
        header.Deserialize(reader);
        session.Client.Challenge = header.Challenge;
        if (PhotonPlugin.Cfg.Tracing.Enabled && PhotonPlugin.Cfg.Tracing.TraceNetwork) PhotonTrace.TracePacket("udp-header", session.Client, $"cmds={header.CommandCount}; time={header.ServerTime}; challenge={header.Challenge}");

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

        if (PhotonPlugin.Cfg.Debugs.ShowCommand)
            Log.Debug("Processing Fragment: {Command}", command);

        int id = command.StartSequenceNumber;
        if (!session.Channels[command.ChannelID].FragmentPackets.ContainsKey(id))
            session.Channels[command.ChannelID].FragmentPackets.Add(id, []);
        int offset = command.FragmentOffset;

        if (session.Channels[command.ChannelID].FragmentPackets[id].Any(x => x.FragmentOffset == offset))
            return;

        session.Channels[command.ChannelID].FragmentPackets[id].Add(command);

        if (session.Channels[command.ChannelID].FragmentPackets[id].Count != command.FragmentCount)
            return;

        Log.Debug("Creating packet from fragment. {channel} {id} {c1} {c2}", command.ChannelID, id, session.Channels[command.ChannelID].FragmentPackets[id].Count, command.FragmentCount);
        List<CommandPacket> packets = session.Channels[command.ChannelID].FragmentPackets[id];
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
        MemoryStream ms = new(firstPacket.TotalLength);
        int alreadyExisted = -1;
        foreach (var item in packets)
        {
            if (item.FragmentNumber <= alreadyExisted)
                continue;
            ms.Write(item.Payload!);
            alreadyExisted = item.FragmentNumber;
        }
        var bytes = ms.ToArray();
        if (bytes.Length != firstPacket.TotalLength)
            Log.Error("Frag reconstruction error!");

        tempNewPacket.Payload = bytes;
        session.Channels[command.ChannelID].FragmentPackets.Remove(id);
        command = tempNewPacket;
    }

    public static void ProcessCommand(ref PhotonUdpSession session, CommandPacket command, ref Header oldHeader)
    {
        if (PhotonPlugin.Cfg.Debugs.ShowCommand)
            Log.Debug("Processing Command: {Command}", command);
        if (PhotonPlugin.Cfg.Tracing.Enabled && PhotonPlugin.Cfg.Tracing.TraceNetwork) PhotonTrace.TracePacket("udp-command", session.Client, $"type={command.Type}; channel={command.ChannelID}; reliable={command.ReliableSequenceNumber}; unreliable={command.UnreliableSequenceNumber}; flags={command.Flags}; payload={(command.Payload == null ? 0 : command.Payload.Length)}");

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
            case CommandType.Fragment or CommandType.FragmentUnsequenced:
                return;
        }

        if (command.Payload == null)
            return;

        UdpCommandProcessor.ProcessCommandPayload(ref session, ref command);
    }
}

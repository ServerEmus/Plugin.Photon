using Plugin.Photon.Enums;
using Plugin.Photon.Protocols;
using Plugin.Photon.Serializables;
using Serilog;
using ServerShared.IO;
using System.Security.Cryptography;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Plugin.Photon.UdpRelated;

internal static class UdpPacketProcessor
{
    public static void ProcessPacket(ref UdpSession session, byte[] data)
    {
        using BinaryReaderBig reader = new(new MemoryStream(data));
        Header header = new();
        header.Deserialize(reader);
        if (session.Client.Challenge != header.Challenge)
            Log.Debug("Challenge changed form {ClientOld} to {HeaderNew}", session.Client.Challenge, header.Challenge);
        session.Client.Challenge = header.Challenge;

        Log.Debug("Header: {header}", header);
        PrcoessHeader(ref session, reader, ref header);

    }

    public static void PrcoessHeader(ref UdpSession session, BinaryReaderBig reader, ref Header header)
    {
        List<CommandPacket> Commands = [];
        for (int i = 0; i < header.CommandCount; i++)
        {
            CommandPacket command = new();
            command.Deserialize(reader);

            if (session.LastReliableSequnceNumber < command.ReliableSequenceNumber)
                session.LastReliableSequnceNumber = command.ReliableSequenceNumber;

            if (session.LastUnreliableSequnceNumber < command.UnreliableSequenceNumber)
                session.LastUnreliableSequnceNumber = command.UnreliableSequenceNumber;

            // Preprocess fragment here instead when we go thu them all.
            PrcoessFragments(ref session, ref command);

            Log.Debug("Command: {command}", command);
            Commands.Add(command);
        }

        // TODO: Make commands processing.
        foreach (CommandPacket commandPacket in Commands)
        {
            ProcessCommand(ref session, commandPacket, ref header);
        }
    }

    public static void PrcoessFragments(ref UdpSession session, ref CommandPacket command)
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

    public static void ProcessCommand(ref UdpSession session, CommandPacket command, ref Header oldHeader)
    {
        switch (command.Type)
        {
            case CommandType.Ack:
                {
                    if (!command.IsFlaggedReliable)
                        return;
                    SendQueue(ref session, new()
                    {
                        Type = command.IsFlaggedUnsequenced ? CommandType.AckUnsequenced : CommandType.Ack,
                        AckReceivedReliableSequenceNumber = command.ReliableSequenceNumber,
                        AckReceivedSentTime = oldHeader.ServerTime,
                        Size = 20,
                        ReliableSequenceNumber = command.ReliableSequenceNumber,
                        ReservedByte = 0,
                        ChannelID = command.ChannelID,
                        Flags = 0,
                    }, ref oldHeader);
                }
                return;
            case CommandType.Ping:
                {
                    SendQueue(ref session, new()
                    {
                        Type = CommandType.Ping,
                        Size = 12,
                        ReliableSequenceNumber = command.ReliableSequenceNumber,
                        ReservedByte = 0,
                        ChannelID = command.ChannelID,
                        Flags = 1,
                    }, ref oldHeader);
                }
                return;
            case CommandType.Connect:
                {
                    var peerID = (short)RandomNumberGenerator.GetInt32(short.MaxValue);
                    session.Client.PeerId = peerID;
                    SendQueue(ref session, new()
                    {
                        peerID = peerID,
                        Type = CommandType.VerifyConnect,
                        ReliableSequenceNumber = command.ReliableSequenceNumber,
                        Size = 44,
                        ChannelID = command.ChannelID,
                        ReservedByte = 0,
                        Flags = 1,
                    }, ref oldHeader);
                }
                return;
        }

        if (command.Payload == null)
            return;
    }

    public static void SendQueue(ref UdpSession session, CommandPacket newCommand, ref Header oldHeader)
    {

    }
}

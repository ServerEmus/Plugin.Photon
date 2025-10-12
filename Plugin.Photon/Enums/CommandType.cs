namespace Plugin.Photon.Enums;

public enum CommandType : byte
{
    None = 0,
    Ack = 1,
    Connect = 2,
    VerifyConnect = 3, // 
    Disconnect = 4, // Disconnect happened by the client (or server?)
    Ping = 5, // Send ping to server and back.
    Reliable = 6, // Reliable, need Ack!
    Unreliable = 7, // Unreliable, no need Ack!
    Fragment = 8, // Fragment, have to reconstruct the packet.
    UnreliableUnsequenced = 11, // Unreliable, no need Ack! Also not in order.
    ServerTime = 12, // Recv/Send Server time
    UnreliableProcessed = 13, // Not saw yet.
    ReliableUnsequenced = 14, // Reliable, need Ack! Also not in order.
    FragmentUnsequenced = 15, // Fragment, have to reconstruct the packet.
    AckUnsequenced = 16,
    Ack2 = 17, // Not really used.
    Ack2Unsequenced = 18, // Not really used.
    Ack2Null = 19, // Not really used.
}
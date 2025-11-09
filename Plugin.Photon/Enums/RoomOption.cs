namespace Plugin.Photon.Enums;

[Flags]
public enum RoomOption : int
{
    None = 0,
    CheckUserOnJoin = 0x01,           // toggles a check of the UserId when joining (enabling returning to a game)
    DeleteCacheOnLeave = 0x02,        // deletes cache on leave
    SuppressRoomEvents = 0x04,        // suppresses all room events
    PublishUserId = 0x08,             // signals that we should publish userId
    DeleteNullProps = 0x10,           // signals that we should remove property if its value was set to null. see RoomOption to Delete Null Properties
    BroadcastPropsChangeToAll = 0x20, // signals that we should send PropertyChanged event to all room players including initiator
    SuppressPlayerInfo = 0x40,        // disables events join and leave from the server as well as property broadcasts in a room (to minimize traffic)
}

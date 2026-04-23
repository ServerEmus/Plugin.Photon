using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using System.Collections;

namespace Plugin.Photon.OperationParameters;

public class GameResponseParameters
{
    // Only on Game Server
    public int? LocalActorNumber;
    public int[]? ActorList; // actors in the room.
    public string? PluginName;
    public string? PluginVersion;
    public Hashtable? PlayerProperties;
    public Hashtable? GameProperties;
    public RoomOption RoomOption;
    public bool RoomOptionSet;

    // Only on Master Server
    public string? GameServerAddress;
    public string? RoomName;

    public ParameterDictionary GetParameter()
    {
        ParameterDictionary parameters = [];

        if (LocalActorNumber.HasValue)
            parameters.Add(ParameterCode.ActorNr, LocalActorNumber.Value);

        if (ActorList != null)
            parameters.Add(ParameterCode.ActorList, ActorList);

        if (!string.IsNullOrEmpty(PluginName))
            parameters.Add(ParameterCode.PluginName, PluginName);

        if (!string.IsNullOrEmpty(PluginVersion))
            parameters.Add(ParameterCode.PluginVersion, PluginVersion);

        if (PlayerProperties != null)
            parameters.Add(ParameterCode.PlayerProperties, PlayerProperties);

        if (GameProperties != null)
            parameters.Add(ParameterCode.GameProperties, GameProperties);

        if (RoomOptionSet)
            parameters.Add(ParameterCode.RoomOptionFlags, (int)RoomOption);

        if (!string.IsNullOrEmpty(GameServerAddress))
            parameters.Add(ParameterCode.Address, GameServerAddress);

        if (!string.IsNullOrEmpty(RoomName))
            parameters.Add(ParameterCode.RoomName, RoomName);

        return parameters;
    }
}

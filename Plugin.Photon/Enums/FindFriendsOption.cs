namespace Plugin.Photon.Enums;

[Flags]
public enum FindFriendsOption
{
    /// <summary>
    /// No flag has been set.
    /// </summary>
    None = 0,
    /// <summary>
    /// Include a friend's room only if it is created and confirmed by the game server.
    /// </summary>
    CreatedOnGameServer = 1,
    /// <summary>
    /// Include a friend's room only if it is visible (using Room.IsVisible).
    /// </summary>
    Visible = 2,
    /// <summary>
    /// Include a friend's room only if it is open (using Room.IsOpen).
    /// </summary>
    Open = 4,
}

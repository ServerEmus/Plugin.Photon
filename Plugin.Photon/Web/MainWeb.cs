namespace Plugin.Photon.Web;

public static class MainWeb
{
    [WS("/Master/?libversion{!args}", WebSocketMethodListen.All)]
    public static void Master(WebSocketSender sender)
    {
        string libversion = sender.Parameters["libversion"];
        string peerid = sender.Parameters["peerid"];
        string app = sender.Parameters["app"];
        string ProtocolName = sender.Headers["sec-websocket-protocol"];

        // byte sending here are mostly Message, encrypted ususally.
    }

    [WS("/game/?libversion{!args}", WebSocketMethodListen.All)]
    public static void Game(WebSocketSender sender)
    {
        string libversion = sender.Parameters["libversion"];
        string peerid = sender.Parameters["peerid"];
        string app = sender.Parameters["app"];
        string ProtocolName = sender.Headers["sec-websocket-protocol"];

        // byte sending here are mostly Message, encrypted ususally.
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Plugin.Photon.Web;

public static class MainWeb
{
    [WS("/?libversion{!args}", WebSocketMethodListen.All)]
    public static void LoginWithCustomID(WebSocketSender sender)
    {

    }
}

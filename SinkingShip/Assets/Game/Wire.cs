using UnityEngine;

/// The line to the other player. It goes only to the PC that serves the game (tools/battle/battle_server.py), over the home Wi-Fi.
/// Only a capital letter and numbers are ever sent. The PC throws everything else away.
public static class Wire
{
    const int Port = 8125; public const int Off = 0, Calling = 1, Up = 2, Lost = 3;
    static Beat beat;
    /// Tells the PC every two seconds that this player is still here, also while the sea starts again.
    class Beat : MonoBehaviour { float wait; void Update() { Pump(); if ((wait -= Time.unscaledDeltaTime) > 0) return; wait = 2; if (State == Up) Send("H"); } void OnDestroy() { Close(); } }
    static void Alive() { if (beat) return; var g = new GameObject("Wire"); Object.DontDestroyOnLoad(g); beat = g.AddComponent<Beat>(); }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void WireOpen(int port);
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern int WireState();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void WireSend(string t);
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern string WireNext();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void WireClose();
    public static int State { get { return WireState(); } }
    public static void Open() { Alive(); WireOpen(Port); }
    public static void Send(string t) { WireSend(t); }
    public static string Next() { return WireNext(); }
    public static void Close() { WireClose(); }
    static void Pump() { }
#else
    // The same for Unity on the PC (so the battle can be tested there) and for the Android app
    /// The app does not know where the PC is, so it asks round the home Wi-Fi first: "SHIP?", and battle_server.py answers "SHIP!".
    public static bool Seek = Application.platform == RuntimePlatform.Android;
    static async System.Threading.Tasks.Task<string> Find()
    {
        using (var u = new System.Net.Sockets.UdpClient(0))
        {
            u.EnableBroadcast = true; var ask = System.Text.Encoding.ASCII.GetBytes("SHIP?"); var heard = u.ReceiveAsync();
            for (int i = 0; i < 4; i++)
            {
                await u.SendAsync(ask, ask.Length, new System.Net.IPEndPoint(System.Net.IPAddress.Broadcast, Port)); var late = System.Threading.Tasks.Task.Delay(800);
                while (await System.Threading.Tasks.Task.WhenAny(heard, late) == heard) { var r = await heard; if (System.Text.Encoding.ASCII.GetString(r.Buffer) == "SHIP!") return r.RemoteEndPoint.Address.ToString(); heard = u.ReceiveAsync(); }
            }
        }
        throw new System.TimeoutException();
    }
    class Line { public System.Net.WebSockets.ClientWebSocket s = new System.Net.WebSockets.ClientWebSocket(); public System.Collections.Concurrent.ConcurrentQueue<string> got = new System.Collections.Concurrent.ConcurrentQueue<string>(), go = new System.Collections.Concurrent.ConcurrentQueue<string>(); public volatile int state = Calling; public System.Threading.Tasks.Task sending; } static Line line;
    public static int State { get { return line == null ? Off : line.state; } }
    public static void Open() { Close(); Alive(); line = new Line(); Listen(line); }
    static async void Listen(Line l)
    {
        try
        {
            string pc = Seek ? await Find() : "127.0.0.1"; await l.s.ConnectAsync(new System.Uri("ws://" + pc + ":" + Port), System.Threading.CancellationToken.None); l.state = Up; var b = new byte[1024];
            while (true) { var r = await l.s.ReceiveAsync(new System.ArraySegment<byte>(b), System.Threading.CancellationToken.None); if (r.MessageType == System.Net.WebSockets.WebSocketMessageType.Close) break; l.got.Enqueue(System.Text.Encoding.ASCII.GetString(b, 0, r.Count)); }
        }
        catch (System.Exception) { } l.state = Lost; l.s.Dispose();
    }
    static void Pump() { var l = line; string t; if (l == null || l.state != Up || l.sending != null && !l.sending.IsCompleted || !l.go.TryDequeue(out t)) return; l.sending = Push(l, t); }
    static async System.Threading.Tasks.Task Push(Line l, string t) { try { do await l.s.SendAsync(new System.ArraySegment<byte>(System.Text.Encoding.ASCII.GetBytes(t)), System.Net.WebSockets.WebSocketMessageType.Text, true, System.Threading.CancellationToken.None); while (l.go.TryDequeue(out t)); } catch (System.Exception) { l.state = Lost; } }
    public static void Send(string t) { if (line != null && line.state == Up) line.go.Enqueue(t); }
    public static string Next() { string t; return line != null && line.got.TryDequeue(out t) ? t : ""; }
    public static void Close() { if (line != null) { line.s.Abort(); line = null; } }
#endif
}

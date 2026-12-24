#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Padel
{
    /// <summary>The meeting point on the internet: two free, public message brokers that need no account (MQTT over a secure web socket, the same
    /// two that the browser version uses). They get a random-looking name made from the code and an encrypted text, and keep nothing:
    /// no note is marked for keeping. Two of them, so that the game also starts while one is out of order.</summary>
    public class Board : IBoard
    {
        public static readonly string[] Places = { "wss://broker.emqx.io:8084/mqtt", "wss://broker.hivemq.com:8884/mqtt" };
        readonly ConcurrentQueue<string> notes = new ConcurrentQueue<string>(); readonly CancellationTokenSource stop = new CancellationTokenSource(); readonly List<Line> lines = new List<Line>(); bool closed;
        public static Board New() => new Board();
        public void Listen(string topic) { foreach (var p in Places) { var l = new Line(this, p, topic); lines.Add(l); Task.Run(l.Run); } }
        public void Post(string topic, string text) { foreach (var l in lines) l.Post(text); }
        public bool Read(out string text) => notes.TryDequeue(out text);
        public void Close() { if (closed) return; closed = true; stop.Cancel(); }

        /// <summary>One broker: calls again when the line breaks. A note written before the line is up is sent as soon as it is.</summary>
        class Line
        {
            readonly Board board; readonly string url, topic; readonly SemaphoreSlim door = new SemaphoreSlim(1, 1); volatile ClientWebSocket ws; volatile bool up; volatile string last; int wait = 1000;
            public Line(Board b, string u, string t) { board = b; url = u; topic = t; }
            public async Task Run()
            {
                var stop = board.stop.Token; while (!stop.IsCancellationRequested)
                {
                    try
                    {
                        using (var s = new ClientWebSocket())
                        {
                            s.Options.AddSubProtocol("mqtt"); using (var limit = CancellationTokenSource.CreateLinkedTokenSource(stop)) { limit.CancelAfter(15000); await s.ConnectAsync(new Uri(url), limit.Token).ConfigureAwait(false); } ws = s;
                            var hello = new List<byte>(); Text(hello, "MQTT"); hello.AddRange(new byte[] { 4, 2, 0, 60 }); Text(hello, "p" + Guid.NewGuid().ToString("N").Substring(0, 16)); await Say(0x10, hello).ConfigureAwait(false); await Hear(s, stop).ConfigureAwait(false);
                        }
                    }
                    catch { }
                    up = false; ws = null; try { await Task.Delay(wait, stop).ConfigureAwait(false); } catch { return; } wait = Math.Min(wait * 2, 30000);
                }
            }
            async Task Hear(ClientWebSocket s, CancellationToken stop)
            {
                var part = new byte[4096]; var all = new List<byte>(); var next = s.ReceiveAsync(new ArraySegment<byte>(part), stop); while (true)
                {
                    if (await Task.WhenAny(next, Task.Delay(30000, stop)).ConfigureAwait(false) != next) { stop.ThrowIfCancellationRequested(); await Say(0xC0, new List<byte>()).ConfigureAwait(false); continue; }      // still there?
                    var r = await next.ConfigureAwait(false); if (r.MessageType == WebSocketMessageType.Close) return; for (int i = 0; i < r.Count; i++) all.Add(part[i]); if (all.Count > 60000) return; while (Whole(all, out int kind, out var body)) await Take(kind, body).ConfigureAwait(false); next = s.ReceiveAsync(new ArraySegment<byte>(part), stop);
                }
            }
            async Task Take(int kind, byte[] b)
            {
                if (kind == 2 && b.Length >= 2) { if (b[1] != 0) throw new InvalidOperationException("refused"); var w = new List<byte> { 0, 1 }; Text(w, topic); w.Add(0); await Say(0x82, w).ConfigureAwait(false); }
                else if (kind == 9) { up = true; wait = 1000; if (last != null) await Send(last).ConfigureAwait(false); }
                else if (kind == 3 && b.Length > 2) { int n = 2 + (b[0] << 8 | b[1]); if (n < b.Length && b.Length - n < 6000 && board.notes.Count < 50) board.notes.Enqueue(Encoding.ASCII.GetString(b, n, b.Length - n)); }
            }
            public void Post(string text) { last = text; if (up) Task.Run(async () => { try { await Send(text).ConfigureAwait(false); } catch { } }); }
            Task Send(string text) { var w = new List<byte>(); Text(w, topic); w.AddRange(Encoding.ASCII.GetBytes(text)); return Say(0x30, w); }
            async Task Say(int head, List<byte> body)
            {
                var b = new List<byte> { (byte)head }; int n = body.Count; do { int x = n & 127; n >>= 7; b.Add((byte)(n > 0 ? x | 128 : x)); } while (n > 0); b.AddRange(body);
                await door.WaitAsync().ConfigureAwait(false); try { var s = ws; if (s != null) await s.SendAsync(new ArraySegment<byte>(b.ToArray()), WebSocketMessageType.Binary, true, board.stop.Token).ConfigureAwait(false); } finally { door.Release(); }
            }
            static void Text(List<byte> to, string s) { var t = Encoding.UTF8.GetBytes(s); to.Add((byte)(t.Length >> 8)); to.Add((byte)t.Length); to.AddRange(t); }
            /// <summary>Takes one complete packet from the front, when there is one.</summary>
            static bool Whole(List<byte> all, out int kind, out byte[] body)
            {
                kind = 0; body = null; int n = 0, at = 1; for (int shift = 0; ; shift += 7, at++) { if (at >= all.Count) return false; if (shift > 21) throw new FormatException(); n |= (all[at] & 127) << shift; if (all[at] < 128) break; }
                at++; if (all.Count < at + n) return false; kind = all[0] >> 4; body = all.GetRange(at, n).ToArray(); all.RemoveRange(0, at + n); return true;
            }
        }
    }
}
#endif

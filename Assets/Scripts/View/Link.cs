using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Padel
{
    /// <summary>Where two computers that know the same code leave each other a short, encrypted note: their addresses. The match itself never passes here.</summary>
    public interface IBoard { void Listen(string topic); void Post(string topic, string text); bool Read(out string text); void Close(); }

    /// <summary>The data channel of a browser, which has no plain sockets. Offer and Answer begin a new channel, Remote names the other end, Local is the own description once it is complete.</summary>
    public interface IPeer { void Offer(); void Answer(string far); void Remote(string far); string Local(); /// <summary>0 nothing, 1 on the way, 2 open, 3 gone.</summary>
        int State { get; } bool Send(byte[] b, int n); int Read(byte[] b); void Close(); }

    /// <summary>A direct connection between two computers or phones, normally in two homes. Each side asks a public server which address its router shows to the
    /// outside, tells the other side through the board, and then both send at the same moment, so that both routers let the answers in. All addresses
    /// (home network, router, Tailscale) are tried and the fastest one that works is used. Every packet carries a signature made from the code.
    /// A browser takes part as well: it opens a data channel to the other browser, or to the small answering end (Rtc) on the socket of the game.</summary>
    public class Link : IDisposable
    {
        public const int Version = 4, Port = 47800; public enum Stage { Starting, Waiting, Reaching, Open, OtherVersion, Failed }
        public const int Room = 4, Seat = 5, Play = 6; const int Ping = 1, Pong = 2, Leave = 3, Busy = 7, Mark = 0xA7;
        public Stage At { get; private set; } = Stage.Starting; public readonly bool Host; public readonly string Code; public bool Left { get; private set; } public bool Taken { get; private set; }
        /// <summary>Milliseconds there and back; seconds since the other side was heard; seconds in the present stage.</summary>
        public float Trip { get; private set; } public float Silence => At == Stage.Open ? (float)(now - heard) : 0; public float Since => (float)(now - stageAt);
        /// <summary>The router gives every partner another port, which usually prevents a direct connection.</summary>
        public bool Strict { get; private set; } public bool Online { get; private set; } public string Route => active == null ? "" : active.kind; public int Joined { get; private set; } /// <summary>The other side has written on the board.</summary>
        public bool Found { get; private set; } public bool Outside => outside != null;
        public Action<int, byte[], int, int> Got;
        /// <summary>Turns the code into the key, slowly; gives null until it is ready.</summary>
        public static Func<string, Func<byte[]>> Derive = words => { var t = Task.Run(() => { using (var k = new Rfc2898DeriveBytes(words, Encoding.ASCII.GetBytes(Salt), 50000)) return k.GetBytes(44); }); return () => t.IsCompleted ? t.Result : null; }; public const string Salt = "two sides of one net";
        /// <summary>For tests: a slower and worse line than the real one. Milliseconds, milliseconds, share.</summary>
        public static float Slow, Jitter, Loss; public static bool OnlyHere;

        class Way { public IPEndPoint to; public bool peer; public string kind; public double heard = -99, sent = -99; public float trip = 9999; public bool Works(double t) => t - heard < 1.6; }
        readonly List<Way> ways = new List<Way>(); Way active; readonly Socket v4, v6; readonly IBoard board; readonly byte[] box = new byte[2048], mail = new byte[2048], outBox = new byte[1500]; readonly uint me; uint other; byte[] cur; readonly Rtc rtc; readonly IPeer net;
        double now, stageAt, heard, askedAt = -99, postedAt = -99, tookAt = -99, firstPong = -1; int posts, replies; byte[] key; string topic; Func<byte[]> making; Task<IPEndPoint[]> names; HMACSHA256 sign; readonly Random dice = new Random();
        IPEndPoint outside; readonly Dictionary<string, IPEndPoint> seen = new Dictionary<string, IPEndPoint>(); readonly byte[][] askId = { new byte[12], new byte[12] }; readonly List<(double at, byte[] b, IPEndPoint to)> late = new List<(double, byte[], IPEndPoint)>(); EndPoint any4 = new IPEndPoint(IPAddress.Any, 0), any6 = new IPEndPoint(IPAddress.IPv6Any, 0);

        /// <summary>-padelCode 12345678: tests where the two sides cannot hand each other a file.</summary>
        public static string Fixed;
        public static string NewCode() { if (Fixed != null) return Fixed; var b = new byte[4]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(b); return (BitConverter.ToUInt32(b, 0) % 100000000).ToString("D8"); }
        public static string Clean(string s) { var b = new StringBuilder(); foreach (char c in s) if (c >= '0' && c <= '9' && b.Length < 8) b.Append(c); return b.ToString(); }
        public static string Pretty(string s) => s.Length > 4 ? s.Substring(0, 4) + " " + s.Substring(4) : s;

        public Link(bool host, string code, IBoard notes, IPeer browser = null)
        {
            Host = host; Code = Clean(code); board = notes; me = (uint)dice.Next(1, int.MaxValue); net = browser; making = Derive(Code); if (net != null) return; v4 = Open(AddressFamily.InterNetwork, host ? Port : 0); v6 = OnlyHere ? null : Open(AddressFamily.InterNetworkV6, 0); if (v4 == null) { At = Stage.Failed; return; } foreach (var a in askId) dice.NextBytes(a);
            rtc = new Rtc { Out = Out, Got = (b, at, n) => { Buffer.BlockCopy(b, at, mail, 0, Math.Min(n, mail.Length)); Packet(mail, n, null); } };
            names = OnlyHere ? null : Task.Run(() => { var l = new List<IPEndPoint>(); foreach (var (h, p) in new[] { ("stun.l.google.com", 19302), ("stun.cloudflare.com", 3478) }) try { foreach (var a in Dns.GetHostAddresses(h)) if (a.AddressFamily == AddressFamily.InterNetwork) { l.Add(new IPEndPoint(a, p)); break; } } catch { } return l.ToArray(); });
        }
        static Socket Open(AddressFamily f, int port)
        {
            var here = f == AddressFamily.InterNetworkV6 ? IPAddress.IPv6Any : OnlyHere ? IPAddress.Loopback : IPAddress.Any;
            for (int turn = 0; turn < 2; turn++)
            {
                Socket s = null; try
                {
                    s = new Socket(f, SocketType.Dgram, ProtocolType.Udp) { Blocking = false, ReceiveBufferSize = 1 << 17, SendBufferSize = 1 << 17 }; if (f == AddressFamily.InterNetwork) s.EnableBroadcast = true; try { s.IOControl(-1744830452, new byte[] { 0 }, null); } catch { }      // Windows only: a closed port at the other end must not disturb the socket
                    s.Bind(new IPEndPoint(here, turn == 0 ? port : 0)); return s;
                }
                catch { s?.Close(); if (port == 0) break; }
            }
            return null;
        }

        void Go(Stage s) { if (At == s) return; At = s; stageAt = now; }

        // ------------------------------------------------------------------ called every frame
        public void Poll(double time)
        {
            now = time; if (At == Stage.Failed || Left) return;
            if (key == null) { byte[] all; try { all = making(); } catch { Go(Stage.Failed); return; } if (all == null) return; topic = "c" + BitConverter.ToString(all, 0, 12).Replace("-", "").ToLowerInvariant(); key = new byte[32]; Buffer.BlockCopy(all, 12, key, 0, 32); sign = new HMACSHA256(key); board.Listen(topic); Go(Host ? Stage.Waiting : Stage.Reaching); if (!Host) { if (net != null) Offer(); else Around(); } }
            for (int i = 0; i < late.Count; i++) if (late[i].at <= now) { Out(late[i].b, late[i].b.Length, late[i].to); late.RemoveAt(i--); }
            if (net != null) Channel(); else { Take(v4, ref any4); if (v6 != null) Take(v6, ref any6); if (!Left) rtc.Poll(now); } if (Left) return; while (board.Read(out var note)) Note(note);
            bool lost = At == Stage.Open && Silence > 2.5f, seeking = At == Stage.Reaching || lost;
            // the own address, asked again now and then so that the router keeps the door open
            if (names != null && names.IsCompleted && now - askedAt > (outside == null ? 1 : seeking ? 6 : 15)) { askedAt = now; if (!names.IsFaulted) for (int i = 0; i < names.Result.Length; i++) Ask(names.Result[i], askId[i]); }
            if (!Host && seeking && Known && (net != null || outside != null || Since > 1.5f || OnlyHere) && now - postedAt > (posts < 6 ? 3 : posts < 20 ? 10 : 30)) { posts++; Tell(); }
            if (Host && At == Stage.Reaching && Since > 45 && now - heard > 10 && now - tookAt > 30) { ways.Clear(); other = 0; firstPong = -1; Go(Stage.Waiting); talkTo = 0; }      // whoever knocked has given up
            if (found.Count > 0) lock (found) { foreach (var f in found) rtc.Meet(f.u, f.p, new[] { f.e }); found.Clear(); } Knock(seeking); Choose();
        }

        /// <summary>Knocks at all addresses until one answers; afterwards only often enough to know that the line is alive.</summary>
        void Knock(bool seeking)
        {
            if (At == Stage.Waiting || At == Stage.OtherVersion) return;
            if (PeerOpen && At == Stage.Reaching && !ways.Exists(x => x.peer)) ways.Add(new Way { peer = true, kind = net != null ? "internet" : "internet, to a browser" });
            foreach (var w in ways) { if (w.peer && !PeerOpen) continue; double gap = seeking || At == Stage.Reaching ? (Since < 20 || lostLong ? .12 : .5) : w == active ? .25 : w.heard > 0 ? 1 : 4; if (now - w.sent < gap) continue; w.sent = now; var b = Head(Ping); Put(b, 2, Version); Put(b, 6, me); Put(b, 10, (uint)(now * 1000)); Post(Ping, b, 14, w.to); }
        }
        bool lostLong => At == Stage.Open && Silence < 20;

        void Choose()
        {
            if (At != Stage.Open && At != Stage.Reaching) return; Way best = null; foreach (var w in ways) if (w.Works(now) && w.trip < 9000 && (best == null || w.trip < best.trip)) best = w; if (best == null) return;
            if (At == Stage.Reaching) { if (firstPong < 0) firstPong = now; if (now - firstPong < .5) return; active = best; Trip = best.trip; heard = now; Joined++; posts = 0; Taken = false; Go(Stage.Open); return; }
            if (active == null || !active.Works(now) || best.trip < active.trip * .6f - 3) active = best; Trip = active.trip;
        }

        // ------------------------------------------------------------------ packets
        static void Put(byte[] b, int at, uint v) { b[at] = (byte)v; b[at + 1] = (byte)(v >> 8); b[at + 2] = (byte)(v >> 16); b[at + 3] = (byte)(v >> 24); }
        static uint Get(byte[] b, int at) => b[at] | (uint)b[at + 1] << 8 | (uint)b[at + 2] << 16 | (uint)b[at + 3] << 24;
        byte[] Head(int kind) { outBox[0] = Mark; outBox[1] = (byte)(kind | (Host ? 128 : 0)); return outBox; }
        void Post(int kind, byte[] b, int n, IPEndPoint to)
        {
            var h = sign.ComputeHash(b, 0, n); Buffer.BlockCopy(h, 0, b, n, 8); n += 8;
            if (Slow > 0 || Loss > 0) { if (dice.NextDouble() < Loss) return; var c = new byte[n]; Buffer.BlockCopy(b, 0, c, 0, n); late.Add((now + (Slow + Jitter * dice.NextDouble()) * .001, c, to)); return; } Out(b, n, to);
        }
        void Out(byte[] b, int n, IPEndPoint to) { if (to == null) { if (net != null) net.Send(b, n); else rtc.Send(b, n); return; } var s = to.AddressFamily == AddressFamily.InterNetworkV6 ? v6 : v4; if (s == null) return; try { s.SendTo(b, 0, n, SocketFlags.None, to); } catch { } }
        /// <summary>Sends a packet of the game. It may get lost; whoever needs certainty sends the present state again and again.</summary>
        public void Send(int kind, Wire w) { if (At != Stage.Open || active == null) return; var b = Head(kind); Buffer.BlockCopy(w.B, 0, b, 2, w.N); Post(kind, b, w.N + 2, active.to); }
        public void Bye() { if (sign == null || At != Stage.Open) return; float a = Slow, l = Loss; Slow = Loss = 0; for (int i = 0; i < 4; i++) foreach (var w in ways) if (w.heard > 0) Post(Leave, Head(Leave), 2, w.to); Slow = a; Loss = l; }

        void Take(Socket s, ref EndPoint from)
        {
            for (int guard = 0; guard < 400; guard++)
            {
                int n; try { if (s.Available <= 0) return; n = s.ReceiveFrom(box, 0, box.Length, SocketFlags.None, ref from); } catch (SocketException) { continue; } catch { return; }
                var src = (IPEndPoint)from; if (n >= 20 && box[0] == 1 && box[1] == 1) { Answer(n, src); continue; } if (n >= 20 && box[0] == 0 && box[1] == 1) { rtc.Stun(box, n, src); continue; } if (n >= 13 && box[0] >= 20 && box[0] < 64) { rtc.Dtls(box, n, src); if (Left) return; continue; }
                Packet(box, n, src); if (Left) return;
            }
        }
        /// <summary>A packet of the game, from an address or (null) from the channel of a browser.</summary>
        void Packet(byte[] b, int n, IPEndPoint src)
        {
            if (sign == null || n < 10 || n > b.Length || b[0] != Mark || (b[1] & 128) != 0 == Host) return; var h = sign.ComputeHash(b, 0, n - 8); int diff = 0; for (int i = 0; i < 8; i++) diff |= h[i] ^ b[n - 8 + i]; if (diff != 0) return; cur = b; Handle(b[1] & 127, n - 8, src);
        }
        void Handle(int kind, int n, IPEndPoint from)
        {
            var box = cur; if (At == Stage.OtherVersion) return; var w = Find(from);
            if (kind == Ping && n >= 14)
            {
                uint who = Get(box, 6), t = Get(box, 10); if (Get(box, 2) != Version) { Go(Stage.OtherVersion); return; }
                if (other != who) { if (other != 0 && Host && now - heard < 3 && At == Stage.Open) { var q = Head(Busy); Post(Busy, q, 2, from); return; } bool again = other != 0; other = who; if (again && Host) { active = null; firstPong = -1; ways.RemoveAll(x => x != w); Go(Stage.Reaching); } }
                if (At == Stage.Waiting) Go(Stage.Reaching); heard = now; if (w == null) { if (from != null) w = Add(from, Kind(from.Address)); else ways.Add(w = new Way { peer = true, kind = net != null ? "internet" : "internet, to a browser" }); } if (w == null) return; var b = Head(Pong); Put(b, 2, Version); Put(b, 6, me); Put(b, 10, t); Post(Pong, b, 14, from); return;
            }
            if (kind == Pong && n >= 14) { if (Get(box, 2) != Version) { Go(Stage.OtherVersion); return; } if (w == null) return; float ms = (uint)(now * 1000) - Get(box, 10); if (ms < 0 || ms > 5000) return; w.trip = w.trip > 9000 ? ms : w.trip + (ms - w.trip) * .2f; w.heard = heard = now; return; }
            if (kind == Busy && At != Stage.Open) { Taken = true; return; }
            if (At != Stage.Open) return; heard = now; if (kind == Leave) { Left = true; return; } if (kind >= Room && kind <= Play) Got?.Invoke(kind, box, 2, n - 2);
        }

        // ------------------------------------------------------------------ addresses
        static string Kind(IPAddress a) { if (a.AddressFamily == AddressFamily.InterNetworkV6) return "internet (IPv6)"; var b = a.GetAddressBytes(); return b[0] == 127 ? "this computer" : b[0] == 100 && b[1] >= 64 && b[1] < 128 ? "Tailscale" : b[0] == 10 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] >= 16 && b[1] < 32 || b[0] == 169 ? "home network" : "internet"; }
        Way Find(IPEndPoint e) { foreach (var w in ways) if (e == null ? w.peer : !w.peer && w.to.Port == e.Port && w.to.Address.Equals(e.Address)) return w; return null; }
        Way Add(IPEndPoint e, string kind) { var w = Find(e); if (w != null) return w; if (ways.Count >= 48 || e.Port == 0) return null; w = new Way { to = new IPEndPoint(e.Address, e.Port), kind = kind }; ways.Add(w); return w; }
        static List<(IPAddress a, IPAddress mask)> Own()
        {
            var l = new List<(IPAddress, IPAddress)>(); if (OnlyHere) { l.Add((IPAddress.Loopback, null)); return l; }
            try
            {
                foreach (var c in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (c.OperationalStatus != OperationalStatus.Up && c.OperationalStatus != OperationalStatus.Unknown || c.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var u in c.GetIPProperties().UnicastAddresses) { var b = u.Address.GetAddressBytes(); if (b.Length == 4 && b[0] != 127 && b[0] != 169) { IPAddress m = null; try { m = u.IPv4Mask; } catch { } l.Add((u.Address, m)); } else if (b.Length == 16 && (b[0] & 0xE0) == 0x20) l.Add((new IPAddress(b), null)); }
                }
            }
            catch { }
            try { using (var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp)) { s.Connect(new IPAddress(new byte[] { 1, 1, 1, 1 }), 53); var a = ((IPEndPoint)s.LocalEndPoint).Address; if (!l.Exists(x => x.Item1.Equals(a))) l.Add((a, null)); } } catch { }      // sends nothing, only asks the system which way it would go
            return l;
        }
        /// <summary>In the same home the game is found without the internet as well.</summary>
        void Around() { if (OnlyHere) { Add(new IPEndPoint(IPAddress.Loopback, Port), "this computer"); return; } Add(new IPEndPoint(IPAddress.Broadcast, Port), "home network"); foreach (var (a, m) in Own()) if (m != null) { var b = a.GetAddressBytes(); var k = m.GetAddressBytes(); if (k[0] != 255 || k[3] == 255) continue; for (int i = 0; i < 4; i++) b[i] |= (byte)~k[i]; Add(new IPEndPoint(new IPAddress(b), Port), "home network"); } }

        /// <summary>Writes the own addresses on the board.</summary>
        void Tell()
        {
            postedAt = now; if (net != null) { mine.Offer = offer; mine.Answer = answered; Write(mine); return; } var l = new List<IPEndPoint>(); int p4 = ((IPEndPoint)v4.LocalEndPoint).Port, p6 = v6 == null ? 0 : ((IPEndPoint)v6.LocalEndPoint).Port; if (outside != null) l.Add(outside); foreach (var e in seen.Values) if (!l.Exists(x => x.Equals(e))) l.Add(e); foreach (var (a, _) in Own()) l.Add(new IPEndPoint(a, a.AddressFamily == AddressFamily.InterNetwork ? p4 : p6));
            var w = new Words { At = new List<(string, int)>() }; foreach (var e in l) if (e.Port != 0 && w.At.Count < 12) w.At.Add((e.Address.ToString(), e.Port)); w.Ufrag = rtc.Ufrag; w.Pwd = rtc.Pwd; w.Print = rtc.Print; Write(w);
        }
        /// <summary>A note on the board: who writes, and how to reach that side. Numbers rise, because every note arrives twice.</summary>
        class Words { public bool Browser, Full; public uint Id, Offer, Answer; public int No; public string Ufrag = "", Pwd = ""; public byte[] Print; public List<(string at, int port)> At = new List<(string, int)>(); }
        void Write(Words w)
        {
            var b = new List<byte> { (byte)((Host ? 1 : 0) | (net != null ? 2 : 0) | (w.Full ? 4 : 0)), Version }; void U(uint v) { for (int i = 0; i < 4; i++) b.Add((byte)(v >> 8 * i)); } void S(byte[] t) { b.Add((byte)t.Length); b.AddRange(t); }
            U(me); U(w.Offer); U(w.Answer); U((uint)++written); S(Encoding.ASCII.GetBytes(w.Ufrag)); S(Encoding.ASCII.GetBytes(w.Pwd)); S(w.Print ?? new byte[0]); b.Add((byte)w.At.Count); foreach (var (at, port) in w.At) { S(IPAddress.TryParse(at, out var ip) ? ip.GetAddressBytes() : Encoding.ASCII.GetBytes(at)); b.Add((byte)port); b.Add((byte)(port >> 8)); } board.Post(topic, Seal(b.ToArray()));
        }
        static Words Read(byte[] b)
        {
            int at = 2; uint U() { uint v = 0; for (int i = 0; i < 4; i++) v |= (uint)b[at++] << 8 * i; return v; } byte[] S() { int n = at < b.Length ? b[at++] : 999; if (at + n + 2 > b.Length) throw new FormatException(); var r = new byte[n]; Buffer.BlockCopy(b, at, r, 0, n); at += n; return r; }
            try
            {
                if (b.Length < 24) return null; var w = new Words { Browser = (b[0] & 2) != 0, Full = (b[0] & 4) != 0, Id = U(), Offer = U(), Answer = U(), No = (int)U(), Ufrag = Plain(S()), Pwd = Plain(S()), Print = S() }; int n = b[at++]; for (int i = 0; i < n && i < 16; i++) { var a = S(); int port = b[at] | b[at + 1] << 8; at += 2; string name = a.Length == 4 || a.Length == 16 ? new IPAddress(a).ToString() : Plain(a); if (name.Length > 0) w.At.Add((name, port)); } return w;
            }
            catch { return null; }
        }
        /// <summary>Names from the board go into a description for the browser, so only harmless letters pass.</summary>
        static string Plain(byte[] b) { var s = new StringBuilder(); foreach (byte c in b) if (c >= '0' && c <= '9' || c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c == '+' || c == '/' || c == '-' || c == '.') s.Append((char)c); return s.ToString(); }
        int written, heardNo; uint talkTo; bool Known => net != null ? mine != null : rtc.Ready; bool PeerOpen => net != null ? net.State == 2 : rtc.Open; bool Alive => At == Stage.Open && Silence < 2.5f;

        void Note(string text)
        {
            var b = Unseal(text); if (b == null || b.Length < 3 || (b[0] & 1) == (Host ? 1 : 0)) return; Online = true; if (b[1] != Version) { Go(Stage.OtherVersion); return; } var w = Read(b); if (w == null) return;
            if (w.Full) { if (w.Answer == me && At != Stage.Open) Taken = true; return; } if (w.Id == talkTo && w.No <= heardNo) return;
            if (Host && Alive && w.Id != other) { if (now - tookAt > 1.5) { tookAt = now; Write(new Words { Full = true, Answer = w.Id }); } return; }
            bool fresh = talkTo != w.Id; talkTo = w.Id; heardNo = w.No; Found = true; if (Host && At == Stage.Waiting) Go(Stage.Reaching);
            if (net != null) { Meet(w, fresh); return; }
            var l = new List<IPEndPoint>(); foreach (var (at, port) in w.At) if (IPAddress.TryParse(at, out var ip) && (ip.AddressFamily != AddressFamily.InterNetworkV6 || v6 != null)) l.Add(new IPEndPoint(ip, port)); else if (at.EndsWith(".local", StringComparison.Ordinal) && !OnlyHere) { int p = port; string name = at, u = w.Ufrag, q = w.Pwd; Task.Run(() => { try { foreach (var a in Dns.GetHostAddresses(name)) if (a.AddressFamily == AddressFamily.InterNetwork) lock (found) found.Add((u, q, new IPEndPoint(a, p))); } catch { } }); }
            if (w.Browser) rtc.Meet(w.Ufrag, w.Pwd, l); else foreach (var e in l) Add(e, Kind(e.Address)); if (Host && rtc.Ready && now - tookAt > 1.5) { tookAt = now; replies++; Tell(); }
        }
        readonly List<(string u, string p, IPEndPoint e)> found = new List<(string, string, IPEndPoint)>();

        // ------------------------------------------------------------------ inside a browser
        uint offer, answered; Words mine; bool remote; double beganAt = -99;
        void Offer() { net.Offer(); offer = (uint)dice.Next(1, int.MaxValue); answered = 0; mine = null; remote = false; beganAt = now; }
        void Channel()
        {
            if (mine == null && beganAt > 0) { var s = net.Local(); if (!string.IsNullOrEmpty(s)) { mine = Describe(s); foreach (var (at, _) in mine.At) if (IPAddress.TryParse(at, out var ip) && Kind(ip).StartsWith("internet")) { outside = new IPEndPoint(ip, 0); Online = true; } Tell(); } }
            for (int n, guard = 0; guard < 400 && (n = net.Read(mail)) > 0; guard++) { Packet(mail, n, null); if (Left) return; }
            if (!Host && (At == Stage.Reaching || Silence > 6) && remote && now - beganAt > (net.State == 3 ? 2 : 12)) Offer();      // that did not work: once more from the beginning
        }
        /// <summary>The other side has described itself. Between a browser and the game itself the browser always offers; between two browsers the host does.</summary>
        void Meet(Words w, bool fresh)
        {
            bool old = remote && now - beganAt > 8 || net.State == 3; if (Alive && !fresh) return;
            if (!w.Browser) { if (w.Print.Length != 32) return; if (offer == 0 || Host && fresh || old) Offer(); if (!remote) { remote = true; net.Remote(Sdp(w, false)); } }
            else if (!Host) { if (w.Offer != 0 && w.Offer != answered) { net.Answer(Sdp(w, true)); answered = w.Offer; offer = 0; mine = null; remote = true; beganAt = now; } }
            else if (offer != 0 && w.Answer == offer) { if (!remote) { remote = true; net.Remote(Sdp(w, false)); } return; }
            else if (offer == 0 || fresh || old) Offer(); if (Host && mine != null && now - tookAt > 1.5) { tookAt = now; Tell(); }
        }
        static Words Describe(string sdp)
        {
            var w = new Words { Browser = true }; var here = new List<(string, int)>(); foreach (var raw in sdp.Split('\n'))
            {
                var s = raw.Trim(); if (s.StartsWith("a=ice-ufrag:")) w.Ufrag = s.Substring(12); else if (s.StartsWith("a=ice-pwd:")) w.Pwd = s.Substring(10); else if (s.StartsWith("a=fingerprint:sha-256 ", StringComparison.OrdinalIgnoreCase)) { var h = s.Substring(22).Split(':'); w.Print = new byte[h.Length]; for (int i = 0; i < h.Length; i++) w.Print[i] = Convert.ToByte(h[i], 16); }
                else if (s.StartsWith("a=candidate:")) { var p = s.Split(' '); if (p.Length < 8 || p[1] != "1" || p[2].ToLowerInvariant() != "udp" || !int.TryParse(p[5], out int port) || port < 10) continue; if (p[7] == "host") here.Add((p[4], port)); else w.At.Insert(0, (p[4], port)); }
            }
            foreach (var h in here) if (w.At.Count < 12) w.At.Add(h); return w;
        }
        /// <summary>The description of the other side in the words of a browser. MID is replaced by the name that the own side has given to the channel.</summary>
        static string Sdp(Words w, bool offers)
        {
            var s = new StringBuilder("v=0\r\no=- 1 1 IN IP4 127.0.0.1\r\ns=-\r\nt=0 0\r\na=group:BUNDLE MID\r\nm=application 9 UDP/DTLS/SCTP webrtc-datachannel\r\nc=IN IP4 0.0.0.0\r\na=mid:MID\r\n"); s.Append("a=ice-ufrag:").Append(w.Ufrag).Append("\r\na=ice-pwd:").Append(w.Pwd).Append("\r\na=fingerprint:sha-256 ").Append(BitConverter.ToString(w.Print).Replace('-', ':'));
            s.Append("\r\na=setup:").Append(offers ? "actpass" : w.Browser ? "active" : "passive").Append("\r\na=sctp-port:5000\r\na=max-message-size:65536\r\n"); int i = 0; foreach (var (at, port) in w.At) { i++; s.Append($"a=candidate:{i} 1 udp {2130706431 - i * 256} {at} {port} typ host\r\n"); } return s.ToString();
        }
        string Seal(byte[] b) { using (var a = new AesManaged()) { a.Key = key; a.GenerateIV(); using (var e = a.CreateEncryptor()) { var c = e.TransformFinalBlock(b, 0, b.Length); var all = new byte[16 + c.Length + 16]; Buffer.BlockCopy(a.IV, 0, all, 0, 16); Buffer.BlockCopy(c, 0, all, 16, c.Length); Buffer.BlockCopy(sign.ComputeHash(all, 0, 16 + c.Length), 0, all, 16 + c.Length, 16); return Convert.ToBase64String(all); } } }
        byte[] Unseal(string s)
        {
            try { var all = Convert.FromBase64String(s); if (all.Length < 48 || all.Length > 1400) return null; int n = all.Length - 16; var h = sign.ComputeHash(all, 0, n); int diff = 0; for (int i = 0; i < 16; i++) diff |= h[i] ^ all[n + i]; if (diff != 0) return null; using (var a = new AesManaged()) { a.Key = key; var iv = new byte[16]; Buffer.BlockCopy(all, 0, iv, 0, 16); a.IV = iv; using (var d = a.CreateDecryptor()) return d.TransformFinalBlock(all, 16, n - 16); } } catch { return null; }
        }

        // ------------------------------------------------------------------ the address that the router shows (STUN, RFC 8489)
        void Ask(IPEndPoint server, byte[] id) { var b = new byte[20]; b[1] = 1; b[4] = 0x21; b[5] = 0x12; b[6] = 0xA4; b[7] = 0x42; Buffer.BlockCopy(id, 0, b, 8, 12); Out(b, 20, server); }
        void Answer(int n, IPEndPoint from)
        {
            int which = -1; for (int k = 0; k < 2; k++) { bool same = true; for (int i = 0; i < 12; i++) same &= box[8 + i] == askId[k][i]; if (same) which = k; } if (which < 0) return;
            for (int at = 20; at + 4 <= n;) { int kind = box[at] << 8 | box[at + 1], len = box[at + 2] << 8 | box[at + 3]; if (at + 4 + len > n) return; if (kind == 0x20 && len >= 8 && box[at + 5] == 1) { int port = (box[at + 6] ^ 0x21) << 8 | (box[at + 7] ^ 0x12); var a = new byte[] { (byte)(box[at + 8] ^ 0x21), (byte)(box[at + 9] ^ 0x12), (byte)(box[at + 10] ^ 0xA4), (byte)(box[at + 11] ^ 0x42) }; var e = new IPEndPoint(new IPAddress(a), port); seen["" + which] = e; outside = e; Online = true; if (seen.Count == 2) { var it = seen.Values.GetEnumerator(); it.MoveNext(); var x = it.Current; it.MoveNext(); Strict = x.Port != it.Current.Port; } } at += 4 + len + 3 & ~3; }
        }

        public void Dispose() { board.Close(); try { v4?.Close(); } catch { } try { v6?.Close(); } catch { } net?.Close(); sign?.Dispose(); sign = null; key = null; Left = true; }
    }
}
